import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# Bush (round 4). World style: bark outline, 6 colors plus the outline, light from the top-left.
# A low round shrub to fill gaps between the tree trunks and soften the clearing edge: three
# overlapping leaf lumps lit fern on the upper-left and pine underneath, with a few peach berries.
# Its own sprite for parallax; the base sits on the bottom row.
W, H = 24, 16
s = Sprite(W, H)
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def ramp(colors, t, x, y):
    t = min(max(t, 0.0), 0.9999) * (len(colors) - 1)
    i = int(t)
    return colors[i + 1] if (t - i) * 16 > BAYER[y % 4][x % 4] + 0.5 else colors[i]


c = s.canvas()
for cx, cy, r in ((7, 10, 6), (17, 10, 6), (12, 7, 6.5)):
    L = s.canvas()
    for y in range(H):
        for x in range(W):
            a = math.atan2(y - cy, x - cx)
            if math.hypot(x - cx, (y - cy) * 1.1) <= r * (1 + 0.1 * math.sin(a * 6 + cx)) and y < H:
                L.set(x, y, "leaf")
    for y in range(H):
        for x in range(W):
            if L.opaque(x, y):
                u = ((x - cx) + (y - cy) * 1.2) / (r * 2.2)
                col = ramp(["fern", "leaf", "leaf", "moss", "pine"], u + 0.45, x, y)
                if not L.opaque(x, y + 1):
                    col = "pine"
                L.set(x, y, col)
    for y in range(H):
        for x in range(W):
            if L.opaque(x, y) and not L.opaque(x, y + 1) and c.opaque(x, y + 1):
                c.set(x, y + 1, "pine")
    c.paste(L)
c.rect(1, 15, 22, 1, "pine")                      # flat base on the ground row
for bx, by in ((9, 5), (15, 8), (6, 10)):         # berries: a lit pixel over a clay one
    c.set(bx, by, "peach").set(bx, by + 1, "clay")
c.outline("bark")
s.still(c)
s.save("Assets/Art/Props/Bush.aseprite")
