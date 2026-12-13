import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# SwampTree3 (round 2, variant of SwampTree). World style rules with the same cave-forest palette:
# a tall, narrow swamp cypress. Flared buttress base with cypress knees poking up beside it, a
# straight trunk with a dark knot hole and a dead, broken branch stub, and a crown of three stacked
# drooping tiers, each fringed with short beards of moss. 2 px bark outline on wood and crown, 1 px
# on the moss. Trunk base centred on the bottom row.
W, H = 48, 64
s = Sprite(W, H)
GROUND = H - 3


def limb(canvas, pts, r0, r1, color):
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


# ---------------------------------------------------------------- wood: buttress, trunk, stub, knees
wood = s.canvas()
wood.polygon([(17, GROUND + 1), (21, 53), (22.5, 46), (25.5, 46), (27, 53), (31, GROUND + 1)], "rust")  # flared buttress
limb(wood, [(24, 50), (23, 38), (24.5, 22), (24, 6)], 2.8, 1.3, "rust")               # tall straight trunk
limb(wood, [(23, 41), (17, 38), (12, 39)], 1.3, 0.8, "rust")                          # dead branch, broken off
limb(wood, [(25, 31), (32, 28), (37, 29)], 1.4, 0.9, "rust")                          # bough under mid tier
limb(wood, [(23.5, 20), (17, 17), (13, 18)], 1.2, 0.8, "rust")                        # bough under top tier
for y in range(GROUND + 1, H):
    for x in range(W):
        wood.clear(x, y)
for y in range(H):
    for x in range(W):
        if not wood.opaque(x, y):
            continue
        if not wood.opaque(x - 1, y) and not wood.opaque(x - 1, y - 1) and wood.opaque(x + 2, y):
            wood.set(x, y, "clay")
        elif not wood.opaque(x + 1, y) or not wood.opaque(x + 2, y) or not wood.opaque(x, y + 1):
            wood.set(x, y, "bark")
CLAY = wood.palette("clay")
for y in range(H):
    for x in range(W):
        if wood.get(x, y) == CLAY and CLAY not in (wood.get(x, y - 1), wood.get(x, y + 1),
                                                   wood.get(x - 1, y - 1), wood.get(x + 1, y + 1),
                                                   wood.get(x - 1, y + 1), wood.get(x + 1, y - 1)):
            wood.set(x, y, "rust")
for (x0, y0, x1, y1) in [(21, 59, 22, 53), (27, 59, 26, 53), (24, 47, 24, 43), (24, 37, 24, 34)]:
    wood.line(x0, y0, x1, y1, "bark")                                 # buttress ribs and furrows
wood.rect(23, 44, 2, 3, "night")                                      # knot hole
wood.set(23, 43, "bark")

# ---------------------------------------------------------------- crown: three drooping tiers
TIERS = [(24, 5, 6, 3.5), (23, 17, 10, 3), (26, 29, 13, 3)]
CLUMPS = []
for (tx, ty, half, ry) in TIERS:
    CLUMPS.append((tx, ty, half * 0.6, ry))
    CLUMPS.append((tx - half * 0.55, ty + 1, half * 0.5, ry * 0.85))
    CLUMPS.append((tx + half * 0.55, ty + 1.5, half * 0.5, ry * 0.85))
crown = s.canvas()
for n, (cx, cy, rx, ry) in enumerate(CLUMPS):
    cl = s.canvas()
    for y in range(H):
        for x in range(W):
            a = math.atan2(y - cy, x - cx)
            k = 1 + 0.13 * math.sin(a * 6 + n * 1.3)
            if ((x - cx) / (rx * k)) ** 2 + ((y - cy) / (ry * k)) ** 2 <= 1:
                cl.set(x, y, "teal")
    for y in range(H):
        for x in range(W):
            if not cl.opaque(x, y):
                continue
            u = ((x - cx) / rx * 0.5 + (y - cy) / ry)
            band = 0.15 * ((x // 2 + n) % 2)
            col = "moss" if u < -0.55 - band else "teal" if u < 0.35 - band else "night"
            cl.set(x, y, col)
    crown.paste(cl)

main = s.canvas()
main.paste(wood)
main.paste(crown)
for y in range(1, H - 1):
    for x in range(1, W - 1):
        nb = {main.get(x + 1, y), main.get(x - 1, y), main.get(x, y + 1), main.get(x, y - 1)}
        if len(nb) == 1 and main.get(x, y) not in nb and main.opaque(x, y) and nb.pop()[3] > 0:
            main.pixels[y][x] = main.get(x + 1, y)
main.outline("bark").outline("bark")

# ---------------------------------------------------------------- short moss beards under each tier
vines = s.canvas()
BEARDS = [(19, 8, 4), (28, 9, 5), (14, 20, 6), (20, 21, 4), (29, 21, 7), (33, 20, 4),
          (15, 32, 9), (21, 33, 5), (30, 33, 11), (35, 33, 7), (39, 32, 5)]
for i, (x, top, length) in enumerate(BEARDS):
    for k in range(length):
        sway = round(math.sin((k + i * 2) / 3.0) * 0.6)
        col = "sage" if (k + i) % 5 == 0 else "moss"
        vines.set(x + sway, top + k, col)
        if k < length // 2:
            vines.set(x + sway + 1, top + k, "moss")
    vines.set(x + round(math.sin((length - 1 + i * 2) / 3.0) * 0.6), top + length - 1, "sage")
vines.outline("bark")

# cypress knees: slender pointed root stumps poking out of the ground, 1 px outline so they stay thin
knees = s.canvas()
for (kx, kh) in [(8, 5), (11, 3), (37, 4), (40, 6)]:
    for k in range(kh + 1):
        y = H - 2 - k
        w = 2 if k < kh - 1 else 1
        knees.set(kx, y, "clay" if w == 2 else "rust")
        if w == 2:
            knees.set(kx + 1, y, "rust")
knees.outline("bark")

c = s.canvas()
c.paste(knees)
c.paste(vines)
c.paste(main)
s.still(c)
s.save("Assets/Art/Props/SwampTree3.aseprite")
