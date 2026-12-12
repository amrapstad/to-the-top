import pathlib, sys, math, random
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# CampBackground (round 4): the ground layer of the camp. Background layer rules: world palette, no
# outline, 10 colors, transparent above the ground line (the sky and far forest layers show there).
# Only the floor is painted here; every object (trees, rocks, bushes, lanterns, banners, campfire,
# palisade) is its own sprite so the scene can parallax them. A forest clearing: dark forest floor
# at the edges where the tree sprites stand, a lit grassy hollow in the middle, worn sand paths from
# a central fire ring to four packed-earth clearings (blacksmith top-left, storage top-right,
# kitchen bottom-center, barracks bottom-right) and a trail out through the forest. The bottom-left
# corner is plain grass for the Climb tower button.
W, H = 320, 180
s = Sprite(W, H)
c = s.canvas()
rng = random.Random(4040)
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
TOP = 80                                            # ground line; the far forest hides it


def ramp(colors, t, x, y):
    t = min(max(t, 0.0), 0.9999) * (len(colors) - 1)
    i = int(t)
    return colors[i + 1] if (t - i) * 16 > BAYER[y % 4][x % 4] + 0.5 else colors[i]


def top_edge(x):
    return TOP + int(2 * math.sin(x * 0.21) + 1.5 * math.sin(x * 0.057 + 1))


# ---------------------------------------------------------------- floor: dark forest edges, lit hollow
GRASS = ["fern", "leaf", "leaf", "moss", "pine", "pine", "deep-dusk"]
CX, CY, RX, RY = 160, 134, 178, 62
for y in range(H):
    for x in range(W):
        if y < top_edge(x):
            continue
        d = math.hypot((x - CX) / RX, (y - CY) / RY)                  # 0 center .. 1 rim
        light = ((x - CX) / RX + (y - CY) / RY) * 0.12                 # warmer toward the top-left
        t = 0.1 + d * 0.75 + light
        t = max(t, 1.0 - (y - top_edge(x)) / 10)                      # forest shade under the treeline
        c.set(x, y, ramp(GRASS, t, x, y))

# ---------------------------------------------------------------- worn earth: paths and clearings
EARTH = s.canvas()                                   # mask first, shaded afterwards


def path(points, width):
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1
        for i in range(n + 1):
            px, py = x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n
            w = width * (0.75 + 0.25 * (py - TOP) / (H - TOP))   # narrower toward the back
            EARTH.ellipse(px, py, w, w * 0.6, "sand")


def patch(cx, cy, rx, ry, seed):
    """A worn oval with a ragged, irregular edge (grass creeping in)."""
    for y in range(int(cy - ry - 2), int(cy + ry + 3)):
        for x in range(int(cx - rx - 3), int(cx + rx + 4)):
            a = math.atan2((y - cy) / ry, (x - cx) / rx)
            wob = 1 + 0.07 * math.sin(a * 3 + seed) + 0.05 * math.sin(a * 7 + seed * 2)
            if math.hypot((x - cx) / rx, (y - cy) / ry) <= wob:
                EARTH.set(x, y, "sand")


HUB = (160, 116)
CLEARINGS = [(80, 114, 42, 11), (240, 114, 42, 11), (160, 166, 42, 11), (272, 163, 40, 11)]
path([HUB, (130, 116), (100, 115)], 4)
path([HUB, (190, 116), (220, 115)], 4)
path([HUB, (156, 136), (160, 156)], 4)
path([HUB, (200, 134), (252, 158)], 4)
path([HUB, (164, 102), (153, 92), (156, TOP + 2)], 3)             # trail north into the forest
path([(160, 174), (150, 180)], 4)                                    # and south, toward the viewer
for i, (cx, cy, rx, ry) in enumerate(CLEARINGS):
    patch(cx, cy, rx, ry, i * 1.7)
patch(HUB[0], HUB[1], 20, 8, 9)

# shade the earth: clay rim on the bottom-right, a few pale pebbles, packed clay toward the middle
for y in range(H):
    for x in range(W):
        if not EARTH.opaque(x, y) or y < top_edge(x) + 2:
            continue
        rim_br = not EARTH.opaque(x, y + 1) or not EARTH.opaque(x + 1, y)
        rim = any(not EARTH.opaque(x + dx, y + dy) for dx, dy in ((-1, 0), (0, -1), (1, 0), (0, 1)))
        if rim_br and y > TOP + 10:
            col = "clay"
        elif rim and (x + y) % 2:
            col = "moss"                               # grass creeping onto the edge
        else:
            depth = (y - TOP) / (H - TOP)
            col = ramp(["sand", "sand", "clay"], 0.35 + 0.4 * (1 - depth) * 0.5
                       + 0.25 * ((BAYER[(x // 3) % 4][(y // 2) % 4]) / 16), x, y)
        c.set(x, y, col)

# packed-earth patches inside each clearing: a darker worn oval where the building stands
for cx, cy, rx, ry in CLEARINGS:
    for y in range(int(cy - ry), int(cy + ry) + 1):
        for x in range(int(cx - rx), int(cx + rx) + 1):
            d = ((x - cx) / (rx * 0.72)) ** 2 + ((y - cy - 1) / (ry * 0.6)) ** 2
            d += 0.12 * math.sin(x * 0.4 + y) + 0.08 * math.sin(x * 0.13 + cx)
            if d < 1 and EARTH.opaque(x, y) and (d < 0.55 or BAYER[y % 4][x % 4] < (1 - d) * 30):
                c.set(x, y, "clay")
# fire ring scorch in the hub
for y in range(HUB[1] - 5, HUB[1] + 6):
    for x in range(HUB[0] - 12, HUB[0] + 13):
        d = ((x - HUB[0]) / 11) ** 2 + ((y - HUB[1]) / 4.5) ** 2
        if d < 1:
            c.set(x, y, "rust" if d < 0.45 or (d < 0.8 and (x + y) % 2) else "clay")

# ---------------------------------------------------------------- grass texture: tufts and pebbles
for _ in range(420):
    x, y = rng.randrange(2, W - 2), rng.randrange(TOP + 6, H - 2)
    if EARTH.opaque(x, y) or EARTH.opaque(x, y + 1):
        continue
    here = c.get(x, y)
    if here == c.palette("leaf") or here == c.palette("fern"):
        light, dark = "fern", "moss"
    elif here == c.palette("moss"):
        light, dark = "leaf", "pine"
    else:
        light, dark = "moss", "deep-dusk"
    # a small 3-pixel tuft: two blades and a shadowed root
    c.set(x, y, light).set(x + 2, y, light).set(x + 1, y + 1, light).set(x + 1, y + 2, dark)
for _ in range(60):                                       # pebbles on the paths
    x, y = rng.randrange(4, W - 4), rng.randrange(TOP + 8, H - 2)
    if EARTH.opaque(x - 2, y) and EARTH.opaque(x + 3, y) and EARTH.opaque(x, y + 2) \
            and c.get(x, y) == c.palette("sand"):
        c.set(x, y, "pale-stone").set(x + 1, y, "pale-stone").set(x + 1, y + 1, "stone")

s.still(c)
s.save("Assets/Art/Props/CampBackground.aseprite")
