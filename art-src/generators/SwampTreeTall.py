import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# SwampTreeTall (issue 65, round 1). World style rules with the cave-forest palette shared with
# SwampTree/SwampTree2/SwampTree3: a tall, thin swamp tree, 48x80 (2.5 units). A slender trunk
# with a gentle S-bend rises from gnarled, arching roots; one root crawls over a small mossy rock
# at the base. Two short boughs carry small drooping clumps halfway up, a narrow drooping crown
# sits on top, moss vines hang from the clumps. Light from the top-left.
# Colours: rust, clay, teal, night, moss, sage, stone, pale-stone (8) + bark outline (2 px).
W, H = 48, 80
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


def clip_ground(canvas):
    for y in range(GROUND + 1, H):
        for x in range(W):
            canvas.clear(x, y)


def shade_wood(wood):
    for y in range(H):
        for x in range(W):
            if not wood.opaque(x, y):
                continue
            if not wood.opaque(x - 1, y) and not wood.opaque(x - 1, y - 1) and wood.opaque(x + 2, y):
                wood.set(x, y, "clay")                                # thin lit left edge
            elif not wood.opaque(x + 1, y) or not wood.opaque(x, y + 1):
                wood.set(x, y, "bark")                                # 1 px shade right / under (thin trunk)
    clay = wood.palette("clay")
    for y in range(H):                                                # no lone highlight dots
        for x in range(W):
            if wood.get(x, y) == clay and clay not in (wood.get(x, y - 1), wood.get(x, y + 1),
                                                       wood.get(x - 1, y - 1), wood.get(x + 1, y + 1),
                                                       wood.get(x - 1, y + 1), wood.get(x + 1, y - 1)):
                wood.set(x, y, "rust")


def shade_rock(rock, lit_max_x):
    """Top-left planes catch the light, the right face falls into dithered shadow, solid contact row."""
    for y in range(H):
        for x in range(W):
            if not rock.opaque(x, y):
                continue
            edge_r1 = not rock.opaque(x + 1, y)
            edge_r2 = not rock.opaque(x + 2, y) or not rock.opaque(x + 3, y)
            top = not rock.opaque(x, y - 1) or not rock.opaque(x, y - 2)
            left = not rock.opaque(x - 1, y)
            if y >= GROUND:
                rock.set(x, y, "night")                               # contact shadow
            elif edge_r1:
                rock.set(x, y, "night")
            elif edge_r2:
                rock.set(x, y, "night" if (x + y) % 2 == 0 else "stone")
            elif (top or left) and x < lit_max_x:
                rock.set(x, y, "pale-stone")

# ---------------------------------------------------------------- small rock at the base (right)
rock = s.canvas().polygon([(27, GROUND + 1), (28, 72), (31, 69), (36, 68), (40, 70), (42, 74),
                           (42, GROUND + 1)], "stone")
shade_rock(rock, 39)
rock.line(33, 72, 34, 75, "night")                                    # crack
rock.line(30, 69, 34, 68, "moss").line(31, 68, 33, 68, "moss")        # moss cap
rock.set(30, 70, "moss").set(31, 70, "sage")
clip_ground(rock)

# ---------------------------------------------------------------- trunk, boughs, roots
wood = s.canvas()
limb(wood, [(22.5, 70), (21, 58), (24, 46), (25, 34), (23, 22), (24, 12)], 3.0, 1.6, "rust")  # S-bent trunk
limb(wood, [(23.5, 44), (17, 39), (11, 38), (8, 40)], 1.5, 0.8, "rust")              # left bough, droops
limb(wood, [(24.5, 31), (31, 27), (37, 27), (40, 29)], 1.4, 0.8, "rust")             # right bough, droops
limb(wood, [(24, 18), (19, 14), (16, 15)], 1.1, 0.7, "rust")                         # small top-left bough
# gnarled arching roots, with gaps beneath them
limb(wood, [(21, 67), (15, 69), (11, 72), (8, GROUND)], 1.8, 1.0, "rust")
limb(wood, [(21.5, 71), (17, 73), (15, GROUND)], 1.5, 1.0, "rust")
limb(wood, [(24, 67), (28, 67), (31, 68.5), (34, 70)], 1.6, 1.0, "rust")             # root over the rock
limb(wood, [(24, 71), (27, 74), (28, GROUND)], 1.4, 1.0, "rust")
limb(wood, [(22.5, 70), (22.5, GROUND)], 2.6, 2.2, "rust")                          # tap root on the pivot
clip_ground(wood)
shade_wood(wood)
for (x0, y0, x1, y1) in [(22, 64, 21, 59), (22, 55, 23, 50), (24, 43, 25, 38), (24, 30, 24, 26)]:
    wood.line(x0, y0, x1, y1, "bark")                                 # furrows along the bend
wood.rect(22, 52, 1, 2, "night")                                      # small knot

# ---------------------------------------------------------------- crown: narrow, drooping clumps
CLUMPS = [(9, 39, 4.5, 3.0), (14, 37, 4.0, 3.0),                     # left bough
          (39, 28, 4.5, 3.0), (34, 26, 4.0, 3.0),                     # right bough
          (17, 15, 4.5, 3.0),                                         # small top-left
          (28, 13, 5.0, 3.5), (20, 9, 5.5, 3.5), (27, 6, 5.5, 3.5), (23, 3.5, 4.0, 2.5)]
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
# ragged drooping fringe under each clump group
for x in range(W):
    ys = [y for y in range(H) if crown.opaque(x, y)]
    if not ys:
        continue
    drop = (0, 1, 2, 1, 0, 2, 1, 1)[(x * 5) % 8]
    for k in range(1, drop + 1):
        if not crown.opaque(x, ys[-1] + k):
            crown.set(x, ys[-1] + k, "night")

main = s.canvas()
main.paste(rock)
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
VINES = [(6, 41, 12), (10, 42, 17), (15, 40, 8), (17, 18, 10), (20, 12, 7),
         (31, 30, 9), (36, 30, 15), (41, 30, 10), (28, 16, 8)]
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
s.save("Assets/Art/Props/SwampTreeTall.aseprite")
