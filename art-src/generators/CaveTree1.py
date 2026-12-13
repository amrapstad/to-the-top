import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# CaveTree1 (round 1). World style, cave-forest palette: a FAR round bush-tree for the back of the
# forest. Flat dark crown built from a few lumpy clumps: mostly pine, with only the upper-left cap
# of each clump in moss (2 colours), so it reads as a dark, distant silhouette. A short pine-coloured trunk with a
# fork stands on the bottom row, centred (bottom pivot). Thick 2 px bark outline.
W, H = 56, 72
s = Sprite(W, H)
BODY, SHADE = "moss", "pine"

c = s.canvas()
# trunk with a small fork into the crown
c.polygon([(25, 69), (26, 50), (30, 50), (31, 69)], SHADE)
c.polygon([(22, 69), (25, 64), (31, 64), (34, 69)], SHADE)          # root flare
c.line(26, 52, 21, 45, SHADE).line(27, 52, 22, 45, SHADE)
c.line(30, 51, 35, 44, SHADE).line(29, 51, 34, 44, SHADE)

# crown: clumps drawn back to front, each one's lower rim in shade
CLUMPS = [(11, 40, 7), (45, 38, 7), (21, 41, 8), (36, 42, 8), (16, 25, 10), (40, 23, 10), (27, 12, 9), (28, 30, 10)]
for n, (cx, cy, r) in enumerate(CLUMPS):
    clump = s.canvas()
    for y in range(H):
        for x in range(W):
            a = math.atan2(y - cy, x - cx)
            rr = r * (1 + 0.14 * math.sin(a * 5 + n * 1.7) + 0.06 * math.sin(a * 11 + n))            # bumpy leafy edge
            if math.hypot(x - cx, (y - cy) * 1.05) <= rr:
                clump.set(x, y, BODY)
    for y in range(H):
        for x in range(W):
            lower = (x - cx) * 0.5 + (y - cy) > -r * 0.35                  # all but the upper-left cap
            if clump.opaque(x, y) and (lower or not clump.opaque(x, y + 1) or not clump.opaque(x, y + 2) and x > cx - r * 0.4):
                clump.set(x, y, SHADE)
    c.paste(clump)

# despeckle: a lone pixel whose four neighbours all share another colour takes that colour
for y in range(1, H - 1):
    for x in range(1, W - 1):
        n = {c.get(x + 1, y), c.get(x - 1, y), c.get(x, y + 1), c.get(x, y - 1)}
        if len(n) == 1 and c.get(x, y) not in n and c.opaque(x, y) and n.pop()[3] > 0:
            c.pixels[y][x] = c.get(x + 1, y)

c.outline("bark").outline("bark")
s.still(c)
s.save("Assets/Art/Props/CaveTree1.aseprite")
