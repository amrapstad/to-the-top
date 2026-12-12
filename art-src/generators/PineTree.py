import pathlib, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# PineTree (round 4). World style: bark outline, 5 colors plus the outline, light from the
# top-left. One tall forest pine for the dense woods around the camp, its own sprite so the scene
# can place many at different depths (flip and scale them for variety). Five drooping tiers with
# ragged skirts, fern catching the light on the upper-left of each tier, pine in the shade on the
# right and under each tier, and a short rust trunk. The trunk stands on the bottom row.
W, H = 32, 64
s = Sprite(W, H)
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
LIGHT, BASE, DARK, DEEP = "fern", "leaf", "pine", "deep-dusk"
CX = 15.5


def ramp(colors, t, x, y):
    t = min(max(t, 0.0), 0.9999) * (len(colors) - 1)
    i = int(t)
    return colors[i + 1] if (t - i) * 16 > BAYER[y % 4][x % 4] + 0.5 else colors[i]


c = s.canvas()
# trunk with a lit left side
c.rect(14, 52, 4, 11, "rust")
c.rect(14, 52, 1, 11, "clay")
c.rect(12, 62, 8, 1, "rust")                 # root flare
c.set(13, 61, "rust").set(18, 61, "rust")

# tiers from the bottom up so each upper tier overlaps the one below
TIERS = [(41, 15, 14.5), (31, 13, 12), (22, 11, 9.5), (13, 10, 7), (5, 8, 4.5)]   # top y, height, half width
LEAN = [0, -1, 0, 1, 0]                       # tiers sit a little off-center: less stiff
for i, (ty, th, half) in enumerate(TIERS):
    CX = 15.5 + LEAN[i]
    tier = s.canvas()
    for dy in range(th):
        span = half * ((dy + 1.5) / th) ** 1.1
        for x in range(int(CX - span + 0.5), int(CX + span + 0.5) + 1):
            tier.set(x, ty + dy, BASE)
    # ragged skirt: tufts hang lower, the tips droop
    for x in range(int(CX - half + 0.5), int(CX + half + 0.5) + 1):
        if (x + i) % 3 != 0:
            tier.set(x, ty + th, BASE)
        if (x + i) % 5 == 1 and abs(x - CX) > 2:
            tier.set(x, ty + th + 1, BASE)
    # shading: light from the top-left
    for y in range(ty, ty + th + 2):
        for x in range(W):
            if not tier.opaque(x, y):
                continue
            u = (x - CX) / half * 0.6 + (y - ty) / th * 0.8 - 0.2        # -0.8 lit .. 1.2 shade
            col = ramp([LIGHT, LIGHT, BASE, BASE, DARK], (u + 0.7) / 1.8, x, y)
            if not tier.opaque(x, y - 1) and x < CX + 1:
                col = LIGHT                                               # lit top edge of the tier
            if not tier.opaque(x, y + 1):
                col = DARK if x < CX + half * 0.4 else DEEP               # underside in shadow
            tier.set(x, y, col)
    # this tier casts a 1-2 px shadow onto the tier below, just under its skirt
    for y in range(ty, ty + th + 2):
        for x in range(W):
            if tier.opaque(x, y) and not tier.opaque(x, y + 1) and c.opaque(x, y + 1) and y + 1 < 52:
                c.set(x, y + 1, DARK)
                if x > CX + 2 and c.opaque(x, y + 2):
                    c.set(x, y + 2, DARK)
    c.paste(tier)

c.outline("bark")
s.still(c)
s.save("Assets/Art/Props/PineTree.aseprite")
