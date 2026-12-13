import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# SwampTreeShort (issue 65, round 1). World style rules with the cave-forest palette shared with
# SwampTree/SwampTree2/SwampTree3: a short, stout swamp tree, 40x48 (1.5 units). A thick, squat
# trunk flares into heavy gnarled roots that grip a low rock on the left; a broad, low, drooping
# crown spreads wider than it is tall, with short moss beards. Light from the top-left.
# Colours: rust, clay, teal, night, moss, sage, stone, pale-stone (8) + bark outline (2 px).
W, H = 40, 48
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
            elif not wood.opaque(x + 1, y) or not wood.opaque(x + 2, y) or not wood.opaque(x, y + 1):
                wood.set(x, y, "bark")                                # shade right / under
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

# ---------------------------------------------------------------- low rock on the left
rock = s.canvas().polygon([(3, GROUND + 1), (4, 40), (7, 37), (12, 36), (16, 38), (17, GROUND + 1)], "stone")
shade_rock(rock, 14)
rock.line(8, 40, 7, 43, "night")                                      # crack
rock.line(6, 38, 10, 37, "moss").line(5, 39, 6, 39, "moss")           # moss cap
rock.set(8, 37, "sage")
clip_ground(rock)

# ---------------------------------------------------------------- stout trunk, boughs, roots
wood = s.canvas()
limb(wood, [(20.5, 40), (20, 31), (21, 22)], 4.2, 3.0, "rust")                       # thick squat trunk
limb(wood, [(20, 24), (14, 19), (8, 19), (5, 21)], 2.0, 1.0, "rust")                 # left bough, droops
limb(wood, [(21.5, 23), (27, 18), (32, 18), (35, 20)], 2.0, 1.0, "rust")             # right bough, droops
limb(wood, [(21, 22), (20, 15), (22, 11)], 2.0, 1.2, "rust")                         # short leader
# heavy gnarled roots
limb(wood, [(18, 39), (14, 38), (10, 38.5), (7, 40)], 1.8, 1.1, "rust")              # root over the rock
limb(wood, [(18, 41), (14, 43), (12, GROUND)], 1.8, 1.1, "rust")
limb(wood, [(23, 39), (28, 41), (32, 43), (34, GROUND)], 2.0, 1.1, "rust")
limb(wood, [(23, 42), (26, 44), (27, GROUND)], 1.6, 1.1, "rust")
limb(wood, [(20.5, 40), (20.5, GROUND)], 4.0, 3.4, "rust")                          # flared foot on the pivot
clip_ground(wood)
shade_wood(wood)
for (x0, y0, x1, y1) in [(19, 42, 19, 37), (22, 39, 23, 33), (19, 32, 20, 27)]:
    wood.line(x0, y0, x1, y1, "bark")                                 # furrows
wood.rect(21, 29, 2, 2, "night")                                      # knot hole
wood.set(21, 28, "bark")

# ---------------------------------------------------------------- crown: broad, low, drooping
CLUMPS = [(5, 21, 4.0, 3.0), (35, 20, 4.0, 3.0), (10, 16, 6.0, 4.0), (30, 15, 6.0, 4.0),
          (16, 10, 6.5, 4.5), (25, 9, 6.5, 4.5), (20, 6, 6.0, 4.0)]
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
for x in range(W):                                                    # ragged drooping fringe
    ys = [y for y in range(H) if crown.opaque(x, y)]
    if not ys:
        continue
    drop = (0, 1, 2, 1, 0, 2, 1, 1)[(x * 5) % 8]
    for k in range(1, drop + 1):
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

# ---------------------------------------------------------------- short moss beards
vines = s.canvas()
VINES = [(3, 23, 7), (8, 21, 10), (13, 20, 5), (27, 20, 6), (32, 21, 9), (37, 22, 6)]
for i, (x, top, length) in enumerate(VINES):
    for k in range(length):
        sway = round(math.sin((k + i * 2) / 3.0) * 0.6)
        col = "sage" if (k + i) % 5 == 0 else "moss"
        vines.set(x + sway, top + k, col)
        if k < length // 2:
            vines.set(x + sway + 1, top + k, "moss")
    vines.set(x + round(math.sin((length - 1 + i * 2) / 3.0) * 0.6), top + length - 1, "sage")
vines.outline("bark")

c = s.canvas()
c.paste(vines)
c.paste(main)
s.still(c)
s.save("Assets/Art/Props/SwampTreeShort.aseprite")
