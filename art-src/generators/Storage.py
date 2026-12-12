import pathlib, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite
import math

# Storage (round 3, redrawn from scratch; issue 53 adds the looping 4-frame idle: the rope coil on the
# post swings in the wind and the scale pans follow by a pixel, everything else stays still). World style: 8 colors plus the bark outline, light from
# the top-left. A stack of braced sand crates with a sage tarp tied over the top, a heap of tied
# cream sacks, two clay barrels with stone hoops, and a post whose crossarm holds a hanging balance
# scale, with a coil of rope on the post. Every object is drawn on its own layer and outlined in bark
# so the pile stays readable. Brief colors: sand, clay, bark.
W, H = 80, 56
s = Sprite(W, H)
c = None
OUT = "bark"
CREAM, SAND, CLAY, RUST = "cream", "sand", "clay", "rust"
CANVAS, CANVAS_D, IRON, IRON_D = "sage", "moss", "stone", "dusk"
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
G = H - 1


def ramp(colors, t, x, y):
    t = min(max(t, 0.0), 0.9999) * (len(colors) - 1)
    i = int(t)
    return colors[i + 1] if (t - i) * 16 > BAYER[y % 4][x % 4] + 0.5 else colors[i]


def put(layer):
    layer.outline(OUT)
    c.paste(layer)


def crate(x, y, w, h):
    L = s.canvas()
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            if xx in (x, x + w - 1) or yy in (y, y + h - 1):
                col = RUST                                # frame boards
                if xx == x or yy == y:
                    col = CLAY
            elif (yy - y) % 4 == 0:
                col = CLAY                                # plank seams
            elif xx == x + 1 or yy == y + 1:
                col = CREAM
            else:
                col = SAND
            L.set(xx, yy, col)
    L.line(x + 1, y + h - 2, x + w - 2, y + 1, RUST)      # diagonal brace
    L.set(x + 2, y + 2, RUST).set(x + w - 3, y + h - 3, RUST)   # nails
    put(L)


def barrel(x, y, w, h):
    L = s.canvas()
    cx = x + (w - 1) / 2
    for yy in range(y, y + h):
        bulge = 1 - ((yy - y - (h - 1) / 2) / (h / 2)) ** 2 * 0.22
        half = (w / 2) * bulge
        for xx in range(x, x + w):
            if abs(xx - cx) > half:
                continue
            u = (xx - cx) / half
            col = ramp([SAND, CLAY, CLAY, RUST], (u + 1) / 2, xx, yy)
            if (xx - x) % 3 == 1 and -0.6 < u < 0.8:
                col = RUST                                  # stave lines
            if yy - y in (3, 4, h - 5, h - 4):
                col = IRON if u < 0.2 else IRON_D           # hoops
            L.set(xx, yy, col)
    for xx in range(x + 1, x + w - 1):
        L.set(xx, y, CREAM if xx < cx else SAND)
    put(L)


def sack(cx, base, w, h, lean=0):
    L = s.canvas()
    for yy in range(base - h, base + 1):
        k = (yy - (base - h)) / h
        half = w / 2 * (0.5 + 0.5 * (1 - (1 - k) ** 2)) if k < 0.85 else w / 2 * (1 - (k - 0.85) * 1.6)
        mid = cx + lean * (1 - k)
        for xx in range(int(mid - half + 0.5), int(mid + half + 0.5) + 1):
            u = (xx - mid) / max(half, 1)
            L.set(xx, yy, ramp([CREAM, CREAM, SAND, CLAY], (u + 1) / 2 * 0.75 + k * 0.3, xx, yy))
    nx = int(cx + lean)
    L.line(nx - 1, base - h, nx + 1, base - h, RUST)       # tie
    L.set(nx - 1, base - h - 1, SAND).set(nx + 1, base - h - 1, CREAM).set(nx, base - h - 2, SAND)
    L.set(int(cx) + 1, base - h // 2, SAND)                 # a stitched patch
    put(L)


ROPE_SWAY = [0, -1, -2, -1]   # bottom of the rope coil, px (0 at the peg)
PAN_SWAY = [0, 0, -1, 0]      # the scale pans lag behind with a smaller swing


def frame(t):
    global c
    c = s.canvas()
    # ---------------------------------------------------------------- post, crossarm (behind everything)
    L = s.canvas()
    for y in range(4, G + 1):
        L.set(72, y, SAND).set(73, y, CLAY).set(74, y, RUST)
    L.set(73, 3, CLAY)
    L.rect(40, 6, 36, 2, CLAY)
    L.line(40, 6, 75, 6, SAND)
    L.line(68, 8, 71, 12, CLAY)                                  # brace
    put(L)

    # ---------------------------------------------------------------- balance scale on the crossarm
    L = s.canvas()
    L.line(52, 8, 52, 12, IRON_D)
    L.rect(44, 13, 17, 1, IRON)
    L.rect(44, 14, 17, 1, IRON_D)
    L.set(51, 12, IRON).set(53, 12, IRON).set(52, 11, IRON)
    for px, drop in ((46 + PAN_SWAY[t], 24), (58 + PAN_SWAY[t], 21)):
        L.line(px - 2, 15, px - 3, drop - 1, IRON_D)
        L.line(px + 2, 15, px + 3, drop - 1, IRON_D)
        L.line(px - 4, drop, px + 4, drop, IRON)
        L.line(px - 3, drop + 1, px + 3, drop + 1, IRON_D)
        L.line(px - 4, drop, px - 2, drop, CREAM)
    L.rect(45 + PAN_SWAY[t], 22, 3, 2, RUST)                     # weight on the heavy pan
    L.set(45 + PAN_SWAY[t], 22, CLAY)
    L.rect(57 + PAN_SWAY[t], 19, 3, 2, SAND)                     # grain on the light pan
    put(L)

    # ---------------------------------------------------------------- crate stack with tarp
    crate(2, 40, 16, 16)
    crate(17, 40, 15, 16)
    crate(7, 25, 16, 16)
    crate(22, 30, 11, 11)
    L = s.canvas()
    tarp = [(5, 30), (8, 24), (14, 20), (21, 20), (28, 25), (34, 29), (35, 35), (32, 33), (29, 36), (25, 33),
            (20, 35), (15, 32), (10, 35), (6, 33)]
    L.polygon(tarp, CANVAS)
    for x in range(3, 37):
        for y in range(18, 38):
            if L.get(x, y) == L.palette(CANVAS):
                u = (x - 19) / 16 + (y - 27) / 9
                L.set(x, y, ramp([CREAM, CANVAS, CANVAS, CANVAS_D], (u + 1.3) / 2.6, x, y))
    for x0, y0, x1, y1 in ((15, 22, 14, 31), (25, 24, 24, 32)):
        L.line(x0, y0, x1, y1, CANVAS_D)                          # folds
        L.line(x0 - 1, y0, x1 - 1, y1 - 1, CREAM)
    put(L)
    L = s.canvas()                                                  # tie-down ropes over the crates
    for x0, y0, x1 in ((7, 33, 3), (33, 34, 36)):
        L.line(x0, y0, x1, 41, SAND)
    L.line(8, 28, 30, 30, SAND)
    c.paste(L)

    # ---------------------------------------------------------------- barrels and the rope coil
    barrel(44, 36, 12, 20)
    barrel(55, 41, 12, 15)
    L = s.canvas()
    for x in range(62, 80):
        for y in range(16, 36):
            sx = x - ROPE_SWAY[t] * max(0, y - 17) / 18             # hangs from the peg: the bottom swings most
            for k, (ox, oy) in enumerate(((0, 0), (1.5, 1))):     # two loops of rope, slightly offset
                d = (((sx - 72.5 - ox) / 4.5) ** 2 + ((y - 25 - oy) / 8) ** 2) ** 0.5
                if 0.68 <= d <= 1.0:
                    ang = math.atan2((y - 25 - oy) / 8, (sx - 72.5 - ox) / 4.5) / (2 * math.pi)
                    twist = int(ang * 30 + (d - 0.68) / 0.32 * 2.5 + 30 + k) % 3   # strands wind round the coil
                    L.set(x, y, CLAY if twist == 0 else (CREAM if sx < 72 else SAND))
    L.line(73, 17, 73, 15, RUST)                                   # peg
    put(L)

    # ---------------------------------------------------------------- sacks in front
    sack(31, G, 12, 12)
    sack(41, G, 10, 9, lean=1)
    sack(35, G - 10, 9, 7, lean=-1)
    return c


s.animation("idle", [(frame(t), 220) for t in range(4)], loops=True)
s.save("Assets/Art/Props/Storage.aseprite")
