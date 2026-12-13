import pathlib, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# CaveTree4 (round 1). World style, cave-forest palette: a NEAR tall pine with full detail.
# Layered boughs: each tier is a left and a right bough that grow out of the trunk, sag and lift
# again at the tip, with a ragged needle fringe underneath. Every bough is shaded in a banded ramp
# from green (lit upper-left) through teal to night (underside, right), with a few fern needle
# tips catching the light. Between the tiers the rust trunk shows its bark detail: clay lit edge,
# bark furrows and knots. Thick 2 px bark outline; the root flare stands on the bottom row.
W, H = 80, 144
s = Sprite(W, H)
CX = 39.5
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def ramp(colors, t, x, y):
    t = min(max(t, 0.0), 0.9999) * (len(colors) - 1)
    i = int(t)
    return colors[i + 1] if (t - i) * 16 > BAYER[y % 4][x % 4] + 0.5 else colors[i]


c = s.canvas()
# ---------------------------------------------------------------- trunk with bark detail
trunk = s.canvas()
trunk.polygon([(36, 141), (37.5, 10), (41.5, 10), (43, 141)], "rust")
trunk.polygon([(29, 141), (35, 130), (44, 130), (50, 141)], "rust")       # root flare
trunk.polygon([(30, 141), (33, 136), (35, 141)], "rust")
for y in range(H):
    for x in range(W):
        if not trunk.opaque(x, y):
            continue
        if not trunk.opaque(x - 1, y):
            trunk.set(x, y, "clay")
        elif not trunk.opaque(x + 1, y) or not trunk.opaque(x + 2, y):
            trunk.set(x, y, "bark")
for y in range(20, 136, 5):                                             # furrows, alternating
    x = 39 + (y // 5) % 2
    trunk.set(x, y, "bark").set(x, y + 1, "bark").set(x, y + 2, "bark")
trunk.set(38, 124, "bark").set(39, 124, "bark").set(38, 125, "clay")   # a knot
c.paste(trunk)

# ---------------------------------------------------------------- boughs, bottom tier first
# (root y at the trunk, reach in px, sag in px, thickness at the trunk)
TIERS = [(116, 37, 9, 13), (101, 34, 8, 12), (86, 30, 7, 12), (71, 26, 6, 11),
         (57, 22, 5, 10), (44, 17, 4, 9), (32, 13, 3, 8), (21, 9, 2, 7), (11, 5, 1, 6)]
for i, (ry, reach, sag, thick) in reversed(list(enumerate(TIERS))):
    tier = s.canvas()
    tops = {}
    for side in (-1, 1):
        r = reach - (2 if side > 0 and i % 2 else 0) - (2 if side < 0 and i % 2 == 0 else 0)  # less symmetric
        for k in range(r + 1):
            d = k / r
            x = 39 - k if side < 0 else 40 + k
            top = ry - thick * 0.3 * (1 - d) + sag * (2.4 * d - 1.2 * d * d)    # sags, the tip lifts a little
            bot = top + max(2, thick * (0.5 + 1.9 * d * (1 - d) - 0.25 * d))   # thin at the trunk: bark shows
            tuft = (k + i * 2 + (side > 0)) // 3                              # needle tufts 3 px wide
            bot += (2, 0, 1, 3, 0, 1)[tuft % 6] * (0.4 + 0.6 * d)              # ragged fringe, longer outside
            tops[x] = round(top)
            for y in range(round(top), round(bot) + 1):
                tier.set(x, y, "teal")
    # banded ramp: green on the upper-left of the bough, teal in the middle, night underneath and
    # on the right; a few fern needle tips on the lit top edge
    for y in range(H):
        for x in range(W):
            if not tier.opaque(x, y):
                continue
            depth = y - tops.get(x, y)
            u = depth / 2.6 + (x - CX) / 18
            col = "green" if u < 0.9 else "teal" if u < 2.1 else "night"
            if depth == 0 and x < CX + 10:
                col = "fern" if (x * 3 + i) % 7 == 0 else "green"
            if not tier.opaque(x, y + 1) or (not tier.opaque(x, y + 2) and x > CX - 8):
                col = "night"
            tier.set(x, y, col)
    # the tier drops a shadow on the bough below it
    for y in range(H - 1):
        for x in range(W):
            if tier.opaque(x, y) and not tier.opaque(x, y + 1) and c.opaque(x, y + 1) and y < 128:
                c.set(x, y + 1, "night")
    c.paste(tier)

for y in range(1, H - 1):                          # despeckle lone pixels
    for x in range(1, W - 1):
        nb = {c.get(x + 1, y), c.get(x - 1, y), c.get(x, y + 1), c.get(x, y - 1)}
        if len(nb) == 1 and c.get(x, y) not in nb and c.opaque(x, y) and nb.pop()[3] > 0 \
                and c.get(x, y) != c.palette("fern"):
            c.pixels[y][x] = c.get(x + 1, y)

c.outline("bark").outline("bark")
s.still(c)
s.save("Assets/Art/Props/CaveTree4.aseprite")
