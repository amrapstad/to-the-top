import pathlib, sys, random
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# CampForestFar (round 4). Background layer: world palette, no outline, at most 10 colors,
# transparent above the treeline. The thick forest wall that rings the camp, seen far off:
# three rows of tightly packed pines, the back row hazy in dusk tones, the middle in deep-dusk
# and pine, the front row in pine and leaf, each lit on its top-left edge. Below the treeline it
# stays solid down to y 96 so the ground layer can sit on it. Every tree is drawn at x, x-W and
# x+W, so the 320 px layer tiles seamlessly.
W, H = 320, 180
s = Sprite(W, H)
c = s.canvas()
rng = random.Random(40)
BOTTOM = 96


def pine(layer, cx, base, h, half, body, lit, shade):
    """A narrow pine: stacked jagged tiers. The top edge of each tier's left side catches the light,
    the right third sits in shade."""
    step = max(4, h // max(3, h // 6))
    for off in (-W, 0, W):
        x0 = cx + off
        mask = set()
        for y in range(base - h, base + 1):
            t = (y - (base - h)) / h                      # 0 at the tip, 1 at the base
            tier = ((y - (base - h)) % step) / step
            w = half * (0.12 + 0.88 * t) * (0.55 + 0.45 * tier)
            for x in range(int(round(x0 - w)), int(round(x0 + w)) + 1):
                mask.add((x, y, w))
        pts = {(x, y) for x, y, _ in mask}
        for x, y, w in mask:
            if not 0 <= x < W:
                continue
            col = body
            if lit and (x, y - 1) not in pts and x <= x0:
                col = lit
            elif shade and x > x0 + w * 0.3 and (x, y - 1) in pts:
                col = shade
            layer.set(x, y, col)


def row(base, count, hmin, hmax, body, lit, shade, fill):
    spacing = W / count
    for i in range(count):
        cx = int(i * spacing + rng.uniform(-spacing * 0.3, spacing * 0.3))
        h = rng.randint(hmin, hmax)
        b = base + rng.randint(-2, 2)
        pine(c, cx, b, h, h * 0.27 + 2, body, lit, shade)
    c.rect(0, base, W, BOTTOM - base, fill)


# back row: hazy, cool, the tallest tips reach high against the sky
row(62, 40, 18, 34, "dusk", "dusk-blue", None, "dusk")
# middle row
row(72, 34, 18, 30, "deep-dusk", "dusk", None, "deep-dusk")
# front row: the nearest edge of the far forest, a touch of green
row(84, 30, 16, 30, "pine", "leaf", "deep-dusk", "pine")

# dither the bottom edge of each row into the next so the rows sit in haze
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
for y in range(84, BOTTOM):
    for x in range(W):
        if c.get(x, y) == c.palette("pine") and (y - 84) / 12 * 16 > BAYER[y % 4][x % 4]:
            c.set(x, y, "deep-dusk")

s.still(c)
s.save("Assets/Art/Props/CampForestFar.aseprite")
