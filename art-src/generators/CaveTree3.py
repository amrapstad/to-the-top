import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# CaveTree3 (round 1). World style, cave-forest palette: a MID-distance oak. A broad crown of
# overlapping leaf clumps in two tones, moss lit on the upper-left of each clump and pine in the
# shade under it, over a thick rust trunk (clay lit edge, bark shaded edge) that forks into two
# limbs. Thick 2 px bark outline; the root flare stands on the bottom row, centred (bottom pivot).
W, H = 80, 104
s = Sprite(W, H)
LIT, SHADE = "moss", "pine"

c = s.canvas()
# ---------------------------------------------------------------- thick trunk with a fork
trunk = s.canvas()
trunk.polygon([(33, 101), (34, 72), (31, 58), (36, 58), (40, 66), (45, 56), (50, 57), (45, 72), (46, 101)], "rust")
trunk.polygon([(26, 101), (33, 92), (46, 92), (54, 101)], "rust")       # root flare
trunk.line(34, 70, 22, 54, "rust").line(35, 70, 23, 54, "rust").line(35, 71, 24, 55, "rust")   # left limb
trunk.line(45, 68, 58, 55, "rust").line(44, 68, 57, 55, "rust").line(44, 69, 58, 56, "rust")   # right limb
for y in range(H):
    for x in range(W):
        if trunk.opaque(x, y) and not trunk.opaque(x - 1, y):
            trunk.set(x, y, "clay")                                    # lit left edge
        elif trunk.opaque(x, y) and (not trunk.opaque(x + 1, y) or not trunk.opaque(x + 2, y)):
            trunk.set(x, y, "bark")                                    # shaded right edge, 2 px
for y in (78, 79, 86):                                                 # bark furrows
    trunk.set(39, y, "bark").set(41, y + 3, "bark")
c.paste(trunk)

# ---------------------------------------------------------------- crown: clumps back to front
CLUMPS = [(13, 50, 9), (66, 48, 9), (23, 54, 8), (57, 53, 8), (16, 34, 12), (63, 33, 12),
          (30, 20, 13), (50, 19, 13), (40, 12, 10), (40, 36, 13), (27, 42, 10), (53, 41, 9), (40, 46, 8)]
for n, (cx, cy, r) in enumerate(CLUMPS):
    clump = s.canvas()
    for y in range(H):
        for x in range(W):
            a = math.atan2(y - cy, x - cx)
            rr = r * (1 + 0.12 * math.sin(a * 6 + n * 1.3) + 0.05 * math.sin(a * 13 + n))
            if math.hypot(x - cx, (y - cy) * 1.08) <= rr:
                clump.set(x, y, LIT)
    for y in range(H):
        for x in range(W):
            if not clump.opaque(x, y):
                continue
            u = ((x - cx) * 0.6 + (y - cy)) / r                    # < 0 lit upper-left
            if u > 0.05 - 0.12 * ((x // 2 + y) % 2) or not clump.opaque(x, y + 2):
                clump.set(x, y, SHADE)
    c.paste(clump)

for y in range(1, H - 1):                          # despeckle lone pixels
    for x in range(1, W - 1):
        nb = {c.get(x + 1, y), c.get(x - 1, y), c.get(x, y + 1), c.get(x, y - 1)}
        if len(nb) == 1 and c.get(x, y) not in nb and c.opaque(x, y) and nb.pop()[3] > 0:
            c.pixels[y][x] = c.get(x + 1, y)

c.outline("bark").outline("bark")
s.still(c)
s.save("Assets/Art/Props/CaveTree3.aseprite")
