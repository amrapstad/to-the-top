import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# SwampTree2 (round 4, redrawn from scratch; the owner's one condition: it has a rock).
# World style rules with the cave-forest palette shared with SwampTree/SwampTree3.
# A big angular rock outcrop sits on the left; the tree grows from the ground right beside it,
# its trunk curving up and leaning back over the rock, one thick root crawling over the rock's
# top and down its face. A lopsided, drooping crown leans over the rock with moss vines.
# Colours: rust, clay, moss, sage, teal, night, stone, pale-stone (8) + bark outline (2 px).
W, H = 48, 64
s = Sprite(W, H)
GROUND = H - 3
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def dither(u, x, y):
    """True on a Bayer pattern with coverage u (0..1)."""
    return u * 16 > BAYER[y % 4][x % 4] + 0.5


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


def clip_ground(canvas):
    for y in range(GROUND + 1, H):
        for x in range(W):
            canvas.clear(x, y)


# ---------------------------------------------------------------- rock outcrop (behind the tree)
# Three facets: a lit top plane, a front-left face in light, a right face in shadow.
rock = s.canvas()
ROCK = [(4, GROUND), (3, 55), (5, 49), (8, 44), (13, 40), (19, 37), (24, 37), (28, 40),
        (30, 45), (31, 52), (32, GROUND)]
rock.polygon(ROCK, "stone")
top = s.canvas().polygon([(8, 44), (13, 40), (19, 37), (24, 37), (28, 40), (20, 43), (14, 45)], "stone")


def ridge_x(y):                       # the edge between the front face and the shaded right face
    return 20 + (y - 43) * 0.15


for y in range(H):
    for x in range(W):
        if not rock.opaque(x, y):
            continue
        if top.opaque(x, y):
            u = (x - 8) / 20 + (y - 37) / 8 * 0.6
            col = "stone" if u > 0.95 and dither(u - 0.95, x, y) else "pale-stone"
        elif x >= ridge_x(y):
            d = x - ridge_x(y)
            col = "stone" if d < 1.5 else "night" if (d > 5 or (x + y) % 2) else "stone"
        else:
            u = (x - 3) / 19 * 0.6 + (y - 44) / 17 * 0.6
            col = "pale-stone" if u < 0.12 or (u < 0.32 and (x + y) % 2 == 0) else "stone"
        rock.set(x, y, col)
rock.line(14, 45, 20, 43, "stone")                                            # front edge of the top
# cracks in the front face
rock.line(12, 46, 13, 49, "night").line(13, 49, 12, 53, "night").line(13, 50, 15, 52, "night")
rock.line(7, 56, 9, 58, "night")
# moss on the rock top and a fringe hanging over its left shoulder
rock.polygon([(9, 44), (13, 41), (17, 39), (16, 41), (12, 44)], "moss")
rock.line(11, 42, 14, 40, "sage")
for x, d in [(6, 2), (7, 3), (8, 2), (9, 1)]:
    for k in range(d):
        rock.set(x, 46 + (9 - x) // 2 + k, "moss")
clip_ground(rock)
for x in range(W):
    if rock.opaque(x, GROUND):
        rock.set(x, GROUND, "night")                                          # contact shadow

# small stone on the right
pebble = s.canvas().polygon([(39, GROUND), (39, 58), (42, 56), (45, 58), (45, GROUND)], "stone")
pebble.set(40, 58, "pale-stone").set(41, 57, "pale-stone").set(42, 57, "pale-stone")
pebble.set(40, 59, "moss").set(41, 58, "moss")
for x in range(43, 46):
    pebble.set(x, GROUND - 1, "night")
clip_ground(pebble)

# ---------------------------------------------------------------- wood
wood = s.canvas()
limb(wood, [(33, GROUND), (33, 53), (31, 45), (27, 37), (24, 30), (22, 23)], 3.6, 1.9, "rust")  # trunk
limb(wood, [(23, 27), (16, 22), (9, 20), (4, 23)], 1.6, 0.8, "rust")            # long left bough
limb(wood, [(26, 33), (32, 27), (38, 24), (42, 26)], 1.5, 0.8, "rust")          # right bough
limb(wood, [(22, 24), (21, 17), (24, 11)], 1.5, 0.9, "rust")                    # leader
limb(wood, [(24, 30), (28, 22)], 1.1, 0.7, "rust")
# root over the rock: leaves the trunk, crawls over the rock top, down the left face
limb(wood, [(30, 45), (26, 41), (21, 40), (17, 42), (15, 45)], 1.6, 0.9, "rust")
limb(wood, [(23, 40), (20, 37)], 0.9, 0.6, "rust")                              # rootlet on top
# flared roots on the open ground side
limb(wood, [(34, 55), (37, 58), (41, GROUND)], 1.6, 1.0, "rust")
limb(wood, [(31, 56), (29, 59), (28, GROUND)], 1.4, 1.0, "rust")
clip_ground(wood)
for y in range(H):
    for x in range(W):
        if not wood.opaque(x, y):
            continue
        if not wood.opaque(x - 1, y) and wood.opaque(x + 2, y) and wood.opaque(x + 1, y):
            wood.set(x, y, "clay")                                      # lit left edge
        elif not wood.opaque(x + 1, y) or not wood.opaque(x, y + 1):
            wood.set(x, y, "bark")                                      # shadow right/under edge
CLAY = wood.palette("clay")
for y in range(H):
    for x in range(W):
        if wood.get(x, y) == CLAY and CLAY not in (wood.get(x, y - 1), wood.get(x, y + 1),
                                                   wood.get(x - 1, y - 1), wood.get(x + 1, y + 1),
                                                   wood.get(x - 1, y + 1), wood.get(x + 1, y - 1)):
            wood.set(x, y, "rust")
for (x0, y0, x1, y1) in [(33, 57, 33, 52), (28, 40, 26, 37)]:                   # bark furrows
    wood.line(x0, y0, x1, y1, "bark")
wood.set(31, 47, "bark").set(32, 47, "bark")                                      # knot

# ---------------------------------------------------------------- crown: lopsided, leans over the rock
CLUMPS = [(6, 19, 5, 3), (13, 14, 7, 4), (21, 9, 6, 4.5), (28, 13, 5, 3.5),
          (37, 20, 5, 3), (17, 19, 5, 2.5), (29, 6, 3.5, 2.5)]
crown = s.canvas()
for n, (cx, cy, rx, ry) in enumerate(CLUMPS):
    cl = s.canvas()
    for y in range(H):
        for x in range(W):
            a = math.atan2(y - cy, x - cx)
            k = 1 + 0.15 * math.sin(a * 5 + n * 1.7)
            if ((x - cx) / (rx * k)) ** 2 + ((y - cy) / (ry * k)) ** 2 <= 1:
                cl.set(x, y, "teal")
    for y in range(H):
        for x in range(W):
            if not cl.opaque(x, y):
                continue
            u = (x - cx) / rx * 0.5 + (y - cy) / ry
            band = 0.15 * ((x // 2 + n) % 2)
            col = "moss" if u < -0.55 - band else "sage" if u < -0.95 else "teal" if u < 0.35 - band else "night"
            cl.set(x, y, col)
    crown.paste(cl)
for x in range(W):                                                    # ragged drooping fringe
    ys = [y for y in range(H) if crown.opaque(x, y)]
    if not ys:
        continue
    drop = (1, 0, 2, 3, 1, 0, 2, 1)[(x * 3) % 8]
    for k in range(1, drop + 1):
        crown.set(x, ys[-1] + k, "night")

main = s.canvas()
main.paste(rock)
main.paste(pebble)
main.paste(wood)
main.paste(crown)
for y in range(1, H - 1):                                             # remove lone pixels
    for x in range(1, W - 1):
        nb = {main.get(x + 1, y), main.get(x - 1, y), main.get(x, y + 1), main.get(x, y - 1)}
        if rock.opaque(x, y) and not wood.opaque(x, y):
            continue                                                  # keep the rock's dither
        if len(nb) == 1 and main.get(x, y) not in nb and main.opaque(x, y) and nb.pop()[3] > 0:
            main.pixels[y][x] = main.get(x + 1, y)
main.outline("bark").outline("bark")

# ---------------------------------------------------------------- moss vines, some resting on the rock
vines = s.canvas()
VINES = [(3, 24, 14), (9, 22, 12), (14, 22, 15), (34, 23, 18), (40, 23, 12)]
for i, (x, top_y, length) in enumerate(VINES):
    for k in range(length):
        sway = round(math.sin((k + i * 4) / 6.0) * 1.0)
        col = "sage" if (k + i) % 7 == 0 else "moss"
        vines.set(x + sway, top_y + k, col)
        if k < length // 4:
            vines.set(x + sway + 1, top_y + k, "moss")
    vines.set(x + round(math.sin((length - 1 + i * 4) / 6.0) * 1.0), top_y + length - 1, "sage")
vines.outline("bark")

c = s.canvas()
c.paste(vines)
c.paste(main)
s.still(c)
s.save("Assets/Art/Props/SwampTree2.aseprite")
