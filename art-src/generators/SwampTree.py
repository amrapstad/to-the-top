import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# SwampTree (round 1). World style rules with the cave-forest palette from the brief: a twisted
# swamp tree on arched, exposed roots. Dark teal crown (night underneath, a little moss on the lit
# upper-left), rust trunk with a clay lit edge, long moss vines hanging from the drooping boughs.
# Thick 2 px bark outline on trunk and crown, 1 px around the thin vines so the gaps between them
# stay open. Trunk base centred on the bottom row (bottom pivot).
W, H = 48, 64
s = Sprite(W, H)
GROUND = H - 3          # last row of wood inside the 2 px outline


def limb(canvas, pts, r0, r1, color):
    """A tapering limb through the points, radius r0 at the start to r1 at the end."""
    segs = list(zip(pts, pts[1:]))
    total = sum(math.dist(a, b) for a, b in segs)
    done = 0.0
    for (x0, y0), (x1, y1) in segs:
        d = math.dist((x0, y0), (x1, y1))
        n = max(1, int(d * 2))
        for k in range(n + 1):
            f = k / n
            r = r0 + (r1 - r0) * (done + f * d) / total
            canvas.circle(x0 + (x1 - x0) * f, y0 + (y1 - y0) * f, r, color)
        done += d


# ---------------------------------------------------------------- trunk, limbs, roots
wood = s.canvas()
limb(wood, [(23.5, 52), (22, 44), (25.5, 36), (23, 28), (24, 22)], 3.6, 2.4, "rust")   # twisted trunk
limb(wood, [(23, 27), (16, 21), (9, 21), (6, 25)], 2.2, 1.0, "rust")                  # left bough, droops
limb(wood, [(24.5, 26), (32, 20), (38, 20), (40, 22)], 2.2, 1.0, "rust")              # right bough, droops
limb(wood, [(24, 23), (22, 15), (25, 9)], 1.8, 1.0, "rust")                           # leader
# arched roots: they leave the trunk above ground and come down in a curve, with gaps beneath
limb(wood, [(22, 48), (15, 50), (10, 54), (7, GROUND)], 2.0, 1.2, "rust")
limb(wood, [(25, 48), (32, 50), (37, 54), (40, GROUND)], 2.0, 1.2, "rust")
limb(wood, [(22, 52), (18, 56), (16, GROUND)], 1.6, 1.1, "rust")
limb(wood, [(25.5, 52), (29, 56), (31, GROUND)], 1.6, 1.1, "rust")
limb(wood, [(23.5, 52), (23.5, GROUND)], 2.4, 2.0, "rust")                            # tap root on the pivot
for y in range(GROUND + 1, H):
    for x in range(W):
        wood.clear(x, y)
for y in range(H):
    for x in range(W):
        if not wood.opaque(x, y):
            continue
        if not wood.opaque(x - 1, y) and not wood.opaque(x - 1, y - 1) and wood.opaque(x + 2, y):
            wood.set(x, y, "clay")                                    # thin lit left edge
        elif not wood.opaque(x + 1, y) or not wood.opaque(x + 2, y) or not wood.opaque(x, y + 1):
            wood.set(x, y, "bark")                                    # wide shade right / under
CLAY = wood.palette("clay")
for y in range(H):                                                    # no lone highlight dots
    for x in range(W):
        if wood.get(x, y) == CLAY and CLAY not in (wood.get(x, y - 1), wood.get(x, y + 1),
                                                   wood.get(x - 1, y - 1), wood.get(x + 1, y + 1),
                                                   wood.get(x - 1, y + 1), wood.get(x + 1, y - 1)):
            wood.set(x, y, "rust")
for (x0, y0, x1, y1) in [(23, 46, 22, 41), (24, 38, 25, 33), (23, 31, 23, 28)]:
    wood.line(x0, y0, x1, y1, "bark")                                 # furrows along the twist

# ---------------------------------------------------------------- crown: drooping clumps
CLUMPS = [(5, 26, 3.5, 3.5), (43, 25, 3.5, 3.5), (10, 20, 6, 4.0), (38, 19, 6, 4.0),
          (17, 14, 6.5, 4.5), (31, 13, 6.5, 4.5), (24, 8, 7, 5)]
crown = s.canvas()
for n, (cx, cy, rx, ry) in enumerate(CLUMPS):
    cl = s.canvas()
    for y in range(H):
        for x in range(W):
            a = math.atan2(y - cy, x - cx)
            k = 1 + 0.12 * math.sin(a * 6 + n * 1.7)
            if ((x - cx) / (rx * k)) ** 2 + ((y - cy) / (ry * k)) ** 2 <= 1:
                cl.set(x, y, "teal")
    for y in range(H):
        for x in range(W):
            if not cl.opaque(x, y):
                continue
            u = ((x - cx) / rx * 0.5 + (y - cy) / ry)                 # -1 lit .. +1 shade
            band = 0.15 * ((x // 2 + n) % 2)
            col = "moss" if u < -0.55 - band else "teal" if u < 0.35 - band else "night"
            cl.set(x, y, col)
    crown.paste(cl)
# ragged drooping fringe under the crown
for x in range(W):
    ys = [y for y in range(H) if crown.opaque(x, y)]
    if not ys:
        continue
    drop = (0, 1, 2, 1, 0, 3, 1, 2)[(x * 5) % 8]
    for k in range(1, drop + 1):
        crown.set(x, ys[-1] + k, "night")

main = s.canvas()
main.paste(wood)
main.paste(crown)
for y in range(1, H - 1):                          # despeckle lone pixels
    for x in range(1, W - 1):
        nb = {main.get(x + 1, y), main.get(x - 1, y), main.get(x, y + 1), main.get(x, y - 1)}
        if len(nb) == 1 and main.get(x, y) not in nb and main.opaque(x, y) and nb.pop()[3] > 0:
            main.pixels[y][x] = main.get(x + 1, y)
main.outline("bark").outline("bark")

# ---------------------------------------------------------------- hanging moss vines
vines = s.canvas()
VINES = [(3, 28, 18), (6, 28, 11), (10, 23, 24), (14, 22, 12), (19, 19, 15), (29, 18, 10),
         (33, 22, 21), (37, 22, 13), (41, 27, 23), (45, 28, 12)]
for i, (x, top, length) in enumerate(VINES):
    for k in range(length):
        sway = round(math.sin((k + i * 3) / 5.0) * 0.8)
        col = "sage" if (k + i) % 6 == 0 else "moss"
        vines.set(x + sway, top + k, col)
        if k < length // 3:                                           # thicker clump at the top
            vines.set(x + sway + 1, top + k, "moss")
    vines.set(x + round(math.sin((length - 1 + i * 3) / 5.0) * 0.8), top + length - 1, "sage")
vines.outline("bark")

c = s.canvas()
c.paste(vines)
c.paste(main)
s.still(c)
s.save("Assets/Art/Props/SwampTree.aseprite")
