import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# CampCaveFloor (#50): the camp's ground inside the cave. A trodden patch of cave floor that sits
# on the bottom of the 640x360 view (scale 1, 32 px per unit), centred, in front of the pillar
# bases of the cave backdrop (#51). Its colours are the cave floor's own (deep-dusk, dusk, stone)
# so it reads as the same floor, worn lighter where people walk: soft patches around the fire and in
# front of the four sections, faintly joined. The edge dithers out to transparent, so the backdrop's floor
# shows through and there is no visible border. No outline (background-style layer). The scene's
# 2D lights (campfire, lanterns, crystals) add the warm and cold light; the art stays neutral.
W, H = 512, 144
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]

# Feet positions in sprite pixels (screen px minus the sprite's top-left at (64, 216)).
FIRE = (256, 73)
SECTIONS = [(112, 28), (400, 28), (176, 114), (336, 114)]   # Blacksmith, Storage, Kitchen, Barracks


def noise(x, y, seed):
    n = (x * 374761393 + y * 668265263 + seed * 2147483647) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    return (n & 0xFFFF) / 0xFFFF


def dither(t, x, y):
    """True with probability t, as an ordered (Bayer) pattern."""
    return t * 16 > BAYER[y % 4][x % 4] + 0.5


def ramp(colors, t, x, y):
    t = min(max(t, 0.0), 0.9999) * (len(colors) - 1)
    i = int(t)
    return colors[i + 1] if dither(t - i, x, y) else colors[i]


def seg_dist(px, py, a, b):
    ax, ay = a
    bx, by = b
    dx, dy = bx - ax, by - ay
    t = max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / float(dx * dx + dy * dy)))
    return math.hypot(px - (ax + t * dx), py - (ay + t * dy))


def coverage(x, y):
    """1 inside the patch, falling to 0 at its ragged edge: a wide half-ellipse resting on the
    bottom edge, its rim roughened by noise."""
    u = (x - W / 2) / (W / 2)
    v = (H - y) / (H * 0.98)
    r = math.sqrt(u * u + v * v) + (noise(x // 6, y // 4, 3) - 0.5) * 0.12
    return max(0.0, min(1.0, (1.0 - r) / 0.22))


s = Sprite(W, H)
c = s.canvas()
for y in range(H):
    for x in range(W):
        cov = coverage(x, y)
        if cov <= 0 or not dither(cov, x, y):
            continue
        # Worn ground: lighter where feet go, in soft patches around the fire and in front of each
        # section, faintly joined, so it reads as trodden floor rather than drawn lines.
        apron = max(max(0.0, 1.0 - math.hypot((x - sx) / 2.2, (y - sy - 6) / 1.0) / 22.0) for sx, sy in SECTIONS)
        hearth = max(0.0, 1.0 - math.hypot((x - FIRE[0]) / 2.0, (y - FIRE[1]) / 1.0) / 34.0)
        trail = max(0.0, 1.0 - min(seg_dist(x, y, FIRE, p) for p in SECTIONS) / 14.0) * 0.45
        wear = max(apron, hearth, trail) * (0.75 + noise(x // 3, y // 2, 31) * 0.5)
        # Ash ring around the fire.
        f = math.hypot((x - FIRE[0]) / 1.6, y - FIRE[1])
        ash = max(0.0, 1.0 - f / 14.0)
        base = 0.25 + noise(x // 2, y // 2, 11) * 0.35 + (y / H) * 0.2
        if ash > 0.15:
            col = ramp(["dusk", "stone", "pale-stone"], ash * 0.9 + noise(x, y, 5) * 0.2, x, y)
        elif wear > 0.25:
            col = ramp(["dusk", "stone", "pale-stone"], (wear - 0.25) * 0.9 + noise(x, y, 7) * 0.2, x, y)
        else:
            col = ramp(["deep-dusk", "dusk", "stone"], base, x, y)
        # A few pebbles and moss specks to break up the floor.
        n = noise(x, y, 23)
        if n < 0.006:
            col = "pale-stone"
        elif n > 0.994 and wear < 0.2:
            col = "moss"
        c.set(x, y, col)
s.still(c)
s.save("Assets/Art/Props/CampCaveFloor.aseprite", previews=False)
