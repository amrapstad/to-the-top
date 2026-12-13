import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# CaveTree5 (round 1). World style, cave-forest palette: a NEAR gnarled oak with full detail.
# A twisted rust trunk with a clay lit edge, bark furrows and a hollow knot splits into crooked
# limbs; separate leaf clusters sit at the limb ends with gaps between them, each shaded fern (lit
# upper-left), moss, pine and night underneath, with leaf flecks. Roots claw out along the bottom
# row. Thick 2 px bark outline; bottom pivot in the middle of the root flare.
W, H = 112, 128
s = Sprite(W, H)


def limb(canvas, pts, r0, r1, color):
    """A tapering limb through the points, radius r0 at the start to r1 at the end."""
    segs = list(zip(pts, pts[1:]))
    total = sum(math.dist(a, b) for a, b in segs)
    done = 0.0
    for (x0, y0), (x1, y1) in segs:
        n = max(1, int(math.dist((x0, y0), (x1, y1)) * 2))
        for k in range(n + 1):
            f = k / n
            r = r0 + (r1 - r0) * (done + f * math.dist((x0, y0), (x1, y1))) / total
            canvas.circle(x0 + (x1 - x0) * f, y0 + (y1 - y0) * f, r, color)
        done += math.dist((x0, y0), (x1, y1))


c = s.canvas()
# ---------------------------------------------------------------- trunk, limbs and roots
wood = s.canvas()
limb(wood, [(56, 124), (53, 108), (58, 92), (54, 78), (56, 70)], 9, 6, "rust")      # twisted trunk
limb(wood, [(55, 76), (44, 66), (30, 60), (20, 48)], 5, 2, "rust")                  # left limb
limb(wood, [(57, 74), (70, 66), (80, 54), (92, 48)], 5, 2, "rust")                  # right limb
limb(wood, [(56, 72), (52, 56), (58, 40), (56, 26)], 5, 2, "rust")                  # middle limb
limb(wood, [(44, 66), (40, 52), (38, 40)], 3, 1.5, "rust")
limb(wood, [(72, 64), (74, 50), (70, 38)], 3, 1.5, "rust")
limb(wood, [(53, 118), (40, 122), (30, 125), (22, 126)], 4, 1.5, "rust")             # roots
limb(wood, [(58, 118), (72, 121), (82, 125), (90, 126)], 4, 1.5, "rust")
limb(wood, [(50, 121), (44, 126)], 3, 1.5, "rust")
limb(wood, [(62, 121), (67, 126)], 3, 1.5, "rust")
for y in range(H):                                                     # nothing below the ground row
    for x in range(W):
        if y > 125:
            wood.clear(x, y)
for y in range(H):
    for x in range(W):
        if not wood.opaque(x, y):
            continue
        if not wood.opaque(x - 1, y) or not wood.opaque(x - 1, y - 1) and not wood.opaque(x, y - 1):
            wood.set(x, y, "clay")                                     # lit left / top edge
        elif not wood.opaque(x + 1, y) or not wood.opaque(x + 2, y) or not wood.opaque(x, y + 1):
            wood.set(x, y, "bark")                                     # shade right / under
# bark furrows that follow the twist, and a hollow knot
for (x0, y0, x1, y1) in [(52, 112, 55, 100), (56, 110, 58, 98), (55, 96, 53, 86), (58, 90, 56, 80)]:
    wood.line(x0, y0, x1, y1, "bark")
wood.ellipse(56, 103, 2, 3, "bark").set(55, 101, "night").set(55, 102, "night").set(56, 103, "night")
c.paste(wood)

# ---------------------------------------------------------------- leaf clusters at the limb ends
CLUSTERS = [(18, 50, 13), (94, 48, 13), (36, 38, 13), (74, 36, 13), (56, 22, 15),
            (30, 62, 9), (82, 62, 9), (56, 48, 11), (42, 22, 10), (70, 20, 10)]
for n, (cx, cy, r) in enumerate(CLUSTERS):
    cl = s.canvas()
    for y in range(H):
        for x in range(W):
            a = math.atan2(y - cy, x - cx)
            rr = r * (1 + 0.13 * math.sin(a * 7 + n * 2.1) + 0.06 * math.sin(a * 15 + n))
            if math.hypot(x - cx, (y - cy) * 1.15) <= rr:
                cl.set(x, y, "moss")
    for y in range(H):
        for x in range(W):
            if not cl.opaque(x, y):
                continue
            u = ((x - cx) * 0.55 + (y - cy)) / r                       # -1 lit .. +1 shade
            band = 0.12 * ((x // 3 + n) % 2)                             # stepped, leafy band edge
            col = "fern" if u < -0.45 - band else "moss" if u < 0.15 - band else "pine" if u < 0.65 else "night"
            if not cl.opaque(x, y + 1) or not cl.opaque(x, y + 2) and u > 0:
                col = "night"
            cl.set(x, y, col)
    # the cluster shades what is behind it
    for y in range(H - 1):
        for x in range(W):
            if cl.opaque(x, y) and not cl.opaque(x, y + 1) and c.opaque(x, y + 1) and y < 100:
                c.set(x, y + 1, "night")
    c.paste(cl)
# leaf flecks: small lit leaves in the moss, dark leaves in the pine
for y in range(H):
    for x in range(W):
        p = c.get(x, y)
        if p == c.palette("moss") and (x * 7 + y * 13) % 17 == 0 and c.get(x + 1, y - 1) == p:
            c.set(x, y, "fern").set(x + 1, y - 1, "fern")
        elif p == c.palette("pine") and (x * 5 + y * 11) % 29 == 0 and c.get(x + 1, y + 1) == p:
            c.set(x, y, "night").set(x + 1, y + 1, "night")

for y in range(1, H - 1):                          # despeckle lone pixels
    for x in range(1, W - 1):
        nb = {c.get(x + 1, y), c.get(x - 1, y), c.get(x, y + 1), c.get(x, y - 1)}
        if len(nb) == 1 and c.get(x, y) not in nb and c.opaque(x, y) and nb.pop()[3] > 0:
            c.pixels[y][x] = c.get(x + 1, y)

c.outline("bark").outline("bark")
s.still(c)
s.save("Assets/Art/Props/CaveTree5.aseprite")
