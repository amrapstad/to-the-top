import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# Rock (round 4). World style: bark outline, 5 colors plus the outline, light from the top-left.
# A mossy boulder for the forest floor and the clearing edges, its own sprite for parallax. Two
# faceted stones leaning together: pale-stone faces toward the light, stone and dusk on the
# shaded right and underside, a cap of moss and leaf on top. The base sits on the bottom row.
W, H = 24, 16
s = Sprite(W, H)
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def ramp(colors, t, x, y):
    t = min(max(t, 0.0), 0.9999) * (len(colors) - 1)
    i = int(t)
    return colors[i + 1] if (t - i) * 16 > BAYER[y % 4][x % 4] + 0.5 else colors[i]


c = s.canvas()
big = [(2, 15), (1, 10), (4, 5), (9, 2), (14, 3), (17, 7), (17, 15)]
small = [(14, 15), (15, 9), (18, 7), (22, 9), (23, 15)]
for poly, cx, cy, rx in ((big, 8, 8, 9), (small, 19, 11, 5)):
    L = s.canvas().polygon(poly, "stone")
    for y in range(H):
        for x in range(W):
            if L.opaque(x, y):
                u = ((x - cx) / rx + (y - cy) / 7) * 0.5
                L.set(x, y, ramp(["pale-stone", "pale-stone", "stone", "stone", "dusk"], u + 0.45, x, y))
    L.edge("dusk", dx=1, dy=1)
    c.paste(L)
# a facet crease and a crack
c.line(9, 3, 7, 9, "stone").line(7, 9, 9, 14, "dusk")
c.line(4, 6, 8, 4, "pale-stone")
# moss cap on the top-left of the big stone
moss = s.canvas()
moss.polygon([(3, 6), (6, 3), (10, 2), (13, 3), (11, 5), (7, 6), (4, 8)], "moss")
moss.line(5, 4, 9, 2, "leaf").set(4, 5, "leaf")
moss.set(4, 9, "moss").set(12, 5, "moss")
c.paste(moss)
c.line(1, 15, 22, 15, "dusk")                     # contact shadow on the ground row
c.outline("bark")
s.still(c)
s.save("Assets/Art/Props/Rock.aseprite")
