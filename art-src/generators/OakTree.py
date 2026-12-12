import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# OakTree (round 4). World style: bark outline, 7 colors plus the outline, light from the top-left.
# A broad leafy tree to mix with the pines so the forest around the camp feels thick and varied.
# The crown is a cluster of overlapping leaf clumps, each lit fern on its upper-left and shaded
# pine/deep-dusk underneath, over a forked rust trunk with roots on the bottom row.
W, H = 48, 56
s = Sprite(W, H)
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def ramp(colors, t, x, y):
    t = min(max(t, 0.0), 0.9999) * (len(colors) - 1)
    i = int(t)
    return colors[i + 1] if (t - i) * 16 > BAYER[y % 4][x % 4] + 0.5 else colors[i]


c = s.canvas()
# ---------------------------------------------------------------- trunk and branches
trunk = s.canvas()
trunk.polygon([(20, 55), (21, 36), (19, 30), (22, 30), (24, 34), (27, 29), (29, 30), (26, 37), (27, 55)], "rust")
trunk.polygon([(17, 56), (21, 50), (27, 50), (31, 56)], "rust")          # root flare
for y in range(29, 56):
    for x in range(W):
        if trunk.opaque(x, y) and not trunk.opaque(x - 1, y):
            trunk.set(x, y, "clay")                                    # lit left edge
        elif trunk.opaque(x, y) and not trunk.opaque(x + 1, y):
            trunk.set(x, y, "bark")                                    # shaded right edge
trunk.set(23, 44, "bark").set(23, 45, "bark")                          # a knot
c.paste(trunk)

# ---------------------------------------------------------------- crown: overlapping clumps, back to front
CLUMPS = [  # cx, cy, r  (drawn in order: the back and lower clumps first)
    (11, 28, 8), (37, 27, 8), (25, 31, 8),
    (16, 18, 10), (33, 17, 10), (23, 11, 9),
    (25, 23, 9),
]
crown = s.canvas()
for cx, cy, r in CLUMPS:
    clump = s.canvas()
    for y in range(int(cy - r), int(cy + r) + 1):
        for x in range(int(cx - r - 1), int(cx + r) + 2):
            a = math.atan2(y - cy, x - cx)
            rr = r * (1 + 0.09 * math.sin(a * 5 + cx))                # bumpy leaf edge
            if math.hypot((x - cx) * 0.95, y - cy) <= rr and y > 0:
                clump.set(x, y, "leaf")
    for y in range(H):
        for x in range(W):
            if not clump.opaque(x, y):
                continue
            u = ((x - cx) + (y - cy) * 1.2) / (r * 2.2)                # -0.5 lit .. 0.5 shade
            col = ramp(["fern", "leaf", "leaf", "moss", "pine"], u + 0.42, x, y)
            if not clump.opaque(x, y + 1) or not clump.opaque(x + 1, y + 1) and u > 0.2:
                col = "pine"
            clump.set(x, y, col)
    # the clump drops a shadow on what is already behind it
    for y in range(H):
        for x in range(W):
            if clump.opaque(x, y) and not clump.opaque(x, y + 1) and crown.opaque(x, y + 1):
                crown.set(x, y + 1, "deep-dusk" if x > cx else "pine")
    crown.paste(clump)
# leaf texture: small lit flecks in the light, dark flecks in the shade
for y in range(H):
    for x in range(W):
        if crown.get(x, y) == crown.palette("leaf") and (x * 7 + y * 13) % 23 == 0:
            crown.set(x, y, "fern").set(x + 1, y - 1, "fern") if crown.opaque(x + 1, y - 1) else None
        elif crown.get(x, y) == crown.palette("moss") and (x * 5 + y * 11) % 19 == 0:
            crown.set(x, y, "pine")
c.paste(crown)

c.outline("bark")
s.still(c)
s.save("Assets/Art/Props/OakTree.aseprite")
