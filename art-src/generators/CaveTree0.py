import pathlib, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# CaveTree0 (round 1). World style, cave-forest palette: a FAR pine for the back of the forest.
# Narrow and flat: the body is one dark teal, the underside of every bough tier is night (2 colours),
# no highlight, so it reads as a distant silhouette. Thick 2 px bark outline. The short night trunk
# stands on the bottom row, centred (bottom pivot).
W, H = 48, 80
s = Sprite(W, H)
BODY, SHADE = "teal", "night"
CX = 23.5

c = s.canvas()
c.rect(21, 66, 6, 12, SHADE)                       # trunk, ends 2 px above the bottom for the outline
c.rect(20, 76, 8, 2, SHADE)                        # root flare

# tiers: top y, bottom y, half width. Narrow, the lowest is the widest.
TIERS = [(4, 16, 5), (11, 26, 8), (19, 37, 11), (28, 48, 14), (38, 59, 16), (49, 70, 18)]
for i, (ty, by, half) in reversed(list(enumerate(TIERS))):   # bottom first: upper tiers overlap
    tier = s.canvas()
    th = by - ty
    for y in range(ty, by + 1):
        t = (y - ty) / th
        span = half * (0.12 + 0.88 * t ** 1.7)      # concave sides: each tier flares out
        tier.rect(round(CX - span), y, round(2 * span) + 1, 1, BODY)
    # jagged skirt: tufts hang 1-3 px under the tier, the outer tips droop
    for x in range(round(CX - half), round(CX + half) + 1):
        d = abs(x - CX) / half
        h = (x * 7 + i * 5) % 11                          # irregular tufts, not a regular zigzag
        drop = (2 if h < 3 else 1 if h < 7 else 0) + (1 if d > 0.75 else 0) + (1 if d > 0.92 else 0)
        for k in range(1, drop + 1):
            tier.set(x, by + k, BODY)
    # underside in shadow
    for y in range(ty, by + 5):
        for x in range(W):
            if tier.opaque(x, y) and not tier.opaque(x, y + 1):
                tier.set(x, y, SHADE)
                if x > CX - half * 0.2 and tier.opaque(x, y - 1) and tier.opaque(x, y - 2):
                    tier.set(x, y - 1, SHADE)                  # the shaded right side is 2 px deep
    c.paste(tier)

c.outline("bark").outline("bark")                  # thick outline
s.still(c)
s.save("Assets/Art/Props/CaveTree0.aseprite")
