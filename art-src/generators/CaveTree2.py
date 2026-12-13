import pathlib, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# CaveTree2 (round 1). World style, cave-forest palette: a MID-distance pine. Two foliage tones:
# green on the lit upper-left of every bough, teal for the shaded rest, plus a simple
# bark-and-rust trunk. The boughs are simple, drooping branches that step out from a visible
# trunk, each lifted a little at the tip, light from the top-left. Thick 2 px bark outline; the
# trunk stands on the bottom row, centred (bottom pivot).
W, H = 64, 112
s = Sprite(W, H)
LIT, BODY = "green", "teal"
CX = 31.5

c = s.canvas()
c.rect(29, 20, 6, 88, "rust")                       # trunk, visible between the boughs
c.rect(29, 20, 2, 88, "clay")                       # lit left side
c.rect(33, 20, 2, 88, "bark")                       # shaded right side
c.polygon([(25, 109), (29, 102), (34, 102), (38, 109)], "rust")   # root flare
c.line(29, 102, 26, 109, "clay")

# boughs (left and right), from the bottom up so upper boughs overlap lower ones
TIERS = [(5, 18, 6), (14, 30, 10), (24, 43, 14), (36, 57, 18), (49, 72, 22), (63, 88, 25), (78, 101, 28)]
for i, (ty, by, half) in reversed(list(enumerate(TIERS))):
    tier = s.canvas()
    th = by - ty
    for y in range(ty, by + 1):
        t = (y - ty) / th
        span = half * (0.12 + 0.88 * t ** 1.6)
        for x in range(round(CX - span), round(CX + span) + 1):
            tier.set(x, y, BODY)
    # drooping tufts along the skirt, the tips curl up a little
    for x in range(round(CX - half), round(CX + half) + 1):
        d = abs(x - CX) / half
        h = (x * 7 + i * 5) % 11
        drop = (2 if h < 3 else 1 if h < 7 else 0) + (1 if 0.55 < d < 0.9 else 0)
        for k in range(1, drop + 1):
            tier.set(x, by + k, BODY)
        if d > 0.93:
            tier.set(x, by - 1, BODY).set(x, by - 2, BODY)  # upturned tip
    # two tones: the upper-left of each bough catches the light in green, a banded edge
    # (no dither) slanting down to the left; the rest of the bough stays teal
    for y in range(ty, by + 5):
        for x in range(W):
            if not tier.opaque(x, y):
                continue
            u = (x - CX) / half * 0.8 + (y - ty) / th * 0.9      # lit at the upper-left, shade lower-right
            if u < 0.45 - 0.1 * ((x + y) // 3 % 2) and tier.opaque(x, y + 2):
                tier.set(x, y, LIT)
    c.paste(tier)

for y in range(1, H - 1):                          # despeckle lone pixels
    for x in range(1, W - 1):
        n = {c.get(x + 1, y), c.get(x - 1, y), c.get(x, y + 1), c.get(x, y - 1)}
        if len(n) == 1 and c.get(x, y) not in n and c.opaque(x, y) and n.pop()[3] > 0:
            c.pixels[y][x] = c.get(x + 1, y)

c.outline("bark").outline("bark")
s.still(c)
s.save("Assets/Art/Props/CaveTree2.aseprite")
