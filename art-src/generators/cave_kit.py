import math, random

# Shared painting for the cave background layers (issue 51), round 8.
# Round 7 was one opaque CaveBackdrop; the owner asked to drop its front-most (warm rust) layer and
# split the rest into four stacked sprites, numbered back to front:
#   CaveLayer1Void          the dark blue void (opaque, replaces the sky)
#   CaveLayer2Fog           the bright misty glow low in the centre (transparent elsewhere)
#   CaveLayer3BackPillars   the far, hazy pillars, ceiling and ridge (one step darker than the haze)
#   CaveLayer4FrontPillars  the nearer dark pillars, ceiling and ledges with a dusk rim
# Stacked unshifted they give exactly round 7's picture minus the front layer.
# World style, background layer, no outline; colors: dark-grey, navy, deep-dusk, dusk, dusk-blue,
# bark (darkest rock), teal and cyan (tiny glints). Light from the top-left.
# Painted on a 320x180 grid, doubled to 640x360 to match the other layers' pixel size.


W, H = 640, 360
LW, LH = 320, 180
rng = random.Random(51007)
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def blank():
    return [[None] * LW for _ in range(LH)]


VOID, FOG, FAR, MID = blank(), blank(), blank(), blank()


def put(img, x, y, col):
    if 0 <= x < LW and 0 <= y < LH:
        img[y][x] = col


def dith(t, x, y):
    """True with probability t, as a 4x4 ordered dither."""
    return t * 16 > BAYER[y % 4][x % 4] + 0.5


def ramp(colors, t, x, y, seam=0.35):
    """Banded ramp over palette colors, t in 0..1, with a short dithered seam between bands."""
    t = min(max(t, 0.0), 0.9999) * (len(colors) - 1)
    i = int(t)
    f = (t - i - (1 - seam) / 2) / seam
    return colors[min(i + 1, len(colors) - 1)] if dith(f, x, y) else colors[i]


# ---------------------------------------------------------------- value noise
_grid = {}


def _rv(ix, iy, seed):
    k = (ix, iy, seed)
    if k not in _grid:
        _grid[k] = random.Random(ix * 73856093 ^ iy * 19349663 ^ seed * 83492791).random()
    return _grid[k]


def noise(x, y, seed=0):
    ix, iy = math.floor(x), math.floor(y)
    fx, fy = x - ix, y - iy
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a, b = _rv(ix, iy, seed), _rv(ix + 1, iy, seed)
    c_, d = _rv(ix, iy + 1, seed), _rv(ix + 1, iy + 1, seed)
    return (a + (b - a) * fx) * (1 - fy) + (c_ + (d - c_) * fx) * fy


def fbm(x, y, seed=0):
    return 0.6 * noise(x, y, seed) + 0.3 * noise(x * 2.1, y * 2.1, seed + 1) + 0.1 * noise(x * 4.3, y * 4.3, seed + 2)


# ---------------------------------------------------------------- 1. the void: dark blue, glow low in the centre
HORIZON = 128


def glow(x, y):
    """0..1 brightness of the haze: dark blue above, a wide misty glow along the far floor."""
    band = math.exp(-(((y - HORIZON + 4) / 48) ** 2))
    g = band * (0.42 + 0.48 * math.exp(-(((x - 160) / 110) ** 2)))
    # streaky mist: long horizontal wisps instead of clean elliptical bands
    return max(0.0, min(1.0, g + (fbm(x * 0.012, y * 0.11, 3) - 0.5) * 0.30))


# dark-to-light ladder of cool tones; the void uses steps 2..5, nearer layers sit lower on it
LADDER = ["bark", "navy", "dark-grey", "deep-dusk", "dusk", "dusk-blue"]


def void_step(x, y):
    t = 2 + glow(x, y) * 3.5
    i = int(t)
    if t - i > 0.82 and dith((t - i - 0.82) / 0.18 * 0.5, x, y):   # short seam between bands
        i += 1
    return min(i, 5)


# Layer 1 (void) keeps the dark steps 2..3 everywhere, opaque. Layer 2 (fog) holds only the bright
# mist steps 4..5 and is transparent elsewhere, so stacked they give the full haze back.
FOG_STEP = 4
for y in range(LH):
    for x in range(LW):
        v = void_step(x, y)
        VOID[y][x] = LADDER[min(v, FOG_STEP - 1)]
        if v >= FOG_STEP:
            FOG[y][x] = LADDER[v]


# ---------------------------------------------------------------- shapes shared by the layers
def ceiling_fringe(x, base, teeth, seed):
    """Lowest row of a ceiling silhouette at column x: a wavy band plus small hanging teeth."""
    # a broad vault: higher over the middle of the hall, sagging in slow lobes toward the sides
    y = base + 7 * (abs(x - 160) / 160) ** 2 + 6 * (fbm(x * 0.025, 0.5, seed) - 0.5) * 2
    tooth = fbm(x * 0.35, 1.5, seed + 1)
    if tooth > 0.55:
        y += (tooth - 0.55) / 0.45 * teeth
    return y


def pillar_half_width(y, top, bottom, w, seed):
    """Half width of a column at row y: a stalactite cone from the ceiling fused with a
    stalagmite cone from the floor, with a slim, slightly knobbly waist."""
    t = (y - top) / (bottom - top)
    up = max(0.0, 1 - t / 0.32) ** 1.7          # ceiling cone
    down = max(0.0, 1 - (1 - t) / 0.26) ** 1.5  # floor cone
    knob = 0.35 * math.sin(t * 9 + seed) * (1 - up) * (1 - down)
    return w / 2 * (0.55 + 2.2 * up + 1.9 * down + knob) + 0.8 * (fbm(y * 0.12, 0.3, seed) - 0.5)


class Layer:
    """A depth layer: a mask of rock pixels drawn over what is behind it."""

    def __init__(self):
        self.m = [[False] * LW for _ in range(LH)]

    def set(self, x, y):
        if 0 <= x < LW and 0 <= y < LH:
            self.m[y][x] = True

    def get(self, x, y):
        return 0 <= x < LW and 0 <= y < LH and self.m[y][x]

    def pillar(self, cx, top, bottom, w, seed, lean=0.0):
        for y in range(max(0, int(top)), min(LH, int(bottom) + 1)):
            hw = pillar_half_width(y, top, bottom, w, seed)
            mx = cx + lean * (y - top) + 1.5 * (fbm(y * 0.05, 2.2, seed + 7) - 0.5)
            for x in range(int(mx - hw), int(mx + hw) + 1):
                self.set(x, y)

    def ceiling(self, base, teeth, seed, x0=0, x1=LW):
        for x in range(x0, x1):
            for y in range(0, int(ceiling_fringe(x, base, teeth, seed)) + 1):
                self.set(x, y)

    def ridge(self, top, amp, seed, freq=0.03, x0=0, x1=LW, step=True):
        """Flat-topped stepped rock edge from `top` down to the bottom of the image."""
        for x in range(x0, x1):
            n = min(1.0, max(-1.0, (fbm(x * freq, 3.3, seed) - 0.5) * 3.2))
            if step:
                n = round(n * 3) / 3                                  # stepped, ledge-like
            yt = top + amp * n + 0.9 * (fbm(x * 0.4, 1.1, seed + 3) - 0.5)
            for y in range(int(yt), LH):
                self.set(x, y)

    def stalagmite(self, cx, base, h, w):
        for y in range(int(base - h), int(base) + 1):
            hw = w / 2 * max(0.0, (y - (base - h)) / h) ** 1.3
            for x in range(int(cx - hw), int(cx + hw) + 1):
                self.set(x, y)

    def stalactite(self, cx, top, h, w):
        for y in range(int(top), int(top + h) + 1):
            hw = w / 2 * max(0.0, 1 - (y - top) / h) ** 1.3
            for x in range(int(round(cx - hw)), int(round(cx + hw)) + 1):
                self.set(x, y)


def paint(img, layer, body, rim, mist, mist_top, mist_bottom):
    """Paint a layer in fixed colors, so it still reads when it scrolls on its own (parallax):
    `body` inside, `rim` on edges open to the top-left light (None: no rim). From row mist_top
    down the rock turns `mist` and thins out with an ordered dither until mist_bottom, where it is
    gone: the pillar feet sink into the fog layer behind."""
    for y in range(LH):
        for x in range(LW):
            if not layer.get(x, y):
                continue
            col = body
            if y > mist_top:
                a = 1 - (y - mist_top) / (mist_bottom - mist_top)
                a += (fbm(x * 0.06, y * 0.3, 9) - 0.5) * 0.6    # wispy, uneven mist line
                if a < 0.7:                       # solid rock first, then misty rock that thins out
                    if not dith(a / 0.7, x, y):
                        continue
                    col = mist
            if rim and col == body and y > 4 and (not layer.get(x - 1, y) or not layer.get(x, y - 1)):
                col = rim
            img[y][x] = col


# ---------------------------------------------------------------- 2. far layer: one step darker than the haze
far = Layer()
far.ceiling(base=10, teeth=6, seed=21)
for cx, w, sd in [(14, 4, 37), (106, 3, 32), (154, 4, 33), (250, 4, 35), (300, 3, 36)]:
    far.pillar(cx, 8, HORIZON - 6, w, sd)
for cx, h1, h2 in [(58, 30, 22), (200, 38, 18)]:       # columns still growing: the two halves don't meet
    far.stalactite(cx, 10, h1, 7)
    far.stalagmite(cx + 1, HORIZON - 12, h2, 8)
far.ridge(HORIZON - 14, 6, 22, freq=0.05)
for i in range(24):                                   # small ceiling teeth and floor spikes, far away
    far.stalactite(rng.uniform(0, LW), 12, rng.uniform(4, 12), rng.choice((2, 3)))
    far.stalagmite(rng.uniform(0, LW), HORIZON - 13, rng.uniform(3, 8), rng.choice((2, 3, 4)))
paint(FAR, far, "navy", None, "deep-dusk", HORIZON - 34, HORIZON - 8)

# a few far glints (tiny cyan crystals deep in the dark), 1x2 so they read as points of light
for gx, gy in [(154, 44), (106, 60), (250, 34), (14, 72), (300, 62)]:
    if far.get(gx, gy) and far.get(gx, gy + 1):
        put(FAR, gx, gy, "teal")
        put(FAR, gx, gy + 1, "cyan")

# ---------------------------------------------------------------- 3. mid layer: two steps darker, dusk rim
mid = Layer()
mid.ceiling(base=0, teeth=7, seed=41)
for cx, w, sd, lean in [(38, 6, 51, 0.02), (126, 5, 52, -0.015), (176, 5, 53, 0.015), (262, 6, 54, -0.02)]:
    mid.pillar(cx, 0, HORIZON + 4, w, sd, lean)
mid.ridge(HORIZON - 2, 9, 42, freq=0.035)
for i in range(12):
    mid.stalactite(rng.uniform(0, LW), 4, rng.uniform(4, 10), rng.choice((3, 4)))
    mid.stalagmite(rng.uniform(0, LW), HORIZON - 1, rng.uniform(4, 10), rng.choice((3, 4, 5)))
paint(MID, mid, "bark", "navy", "deep-dusk", HORIZON - 8, HORIZON + 24)


def save(img, sprite_cls, path):
    """Double the 320x180 layer into a 640x360 still and save it."""
    s = sprite_cls(LW, LH)          # Sprite() caps sizes at 512: create small, then resize
    s.width, s.height = W, H
    c = s.canvas()
    for y in range(LH):
        for x in range(LW):
            col = img[y][x]
            if col is None:
                continue
            for dy in (0, 1):
                for dx in (0, 1):
                    c.set(2 * x + dx, 2 * y + dy, col)
    s.still(c)
    s.save(path)
