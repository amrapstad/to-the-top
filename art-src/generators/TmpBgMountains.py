import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# Temporary sample (delete before release). Background style: two overlapping jagged ridges,
# transparent above, no outline, light from the top-left. Each face has a dithered ramp of
# palette colors (lighter at the crest). Everything wraps around x so the layer tiles.
W, H = 384, 192
s = Sprite(W, H)
c = s.canvas()
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def ramp(colors, t, x, y):
    """Ordered-dither blend along a list of colors; t in 0..1."""
    t = min(max(t, 0.0), 0.9999) * (len(colors) - 1)
    i = int(t)
    return colors[i + 1] if (t - i) * 16 > BAYER[y % 4][x % 4] + 0.5 else colors[i]


def wrap(d):
    d %= W
    return d - W if d > W / 2 else d          # signed distance, -W/2..W/2


def jag(x, seed):
    """Tiling ridge noise: sines whose periods divide W, plus a sawtooth for broken rock."""
    v = 0.0
    for k, amp, ph in ((5, 3.0, 0.3), (11, 2.0, 1.7), (23, 1.4, 4.1), (37, 0.9, 2.2)):
        v += amp * math.sin(2 * math.pi * k * x / W + ph + seed)
    return v + ((x * 7 + seed * 13) % 5 == 0) * 1.0


def draw_ridge(peaks, base, seed, lit, shade, cap=None, cap_depth=0, mist=None, crease=0.5):
    """peaks: (x, height, slope). lit/shade: color ramps from the crest downward."""
    tops = []
    for x in range(W):
        best, who = -1e9, 0
        for i, (px, ph, sl) in enumerate(peaks):
            h = ph - abs(wrap(x - px)) * sl
            if h > best:
                best, who = h, i
        top = H - int(base + best + jag(x, seed) * (0.4 + best / 90))
        tops.append((top, who))
    for x, (top, who) in enumerate(tops):
        px, ph, _ = peaks[who]
        peak_y = H - int(base + ph)
        for y in range(max(top, 0), H):
            depth = y - top
            off = wrap(x - px)
            # the shadow face lies right of a wobbly crease running down-right from the peak
            line = (y - peak_y) * crease + 2.5 * math.sin(y / 6.0 + seed)
            if off > line:
                color = ramp(shade, (y - peak_y) / 110, x, y)
            else:
                color = ramp(lit, depth / 70, x, y)
            if mist and y > H - 14:
                color = ramp([color, mist], (y - (H - 14)) / 14, x, y)
            c.set(x, y, color)
        # snow cap with a ragged lower edge: lit left, shaded right of the peak
        if cap and top - peak_y < cap_depth:
            lower = peak_y + cap_depth - (x * 7 % 4) - (top - peak_y) // 3
            for y in range(top, lower):
                c.set(x, y, cap[0] if wrap(x - px) <= (y - peak_y) * crease else cap[1])
    return tops


def spur(tops, x0, length, shade, light, lean=0.8):
    """A fold running down-left from the crest: a lit rim on its left and a tapering shadow wedge
    on its right, so the lit face gets volume instead of a flat fill."""
    y0 = tops[x0][0] + 2
    for i in range(length):
        x = int(x0 - i * lean + math.sin(i / 4.0) * 1.2)
        y = y0 + i
        if y >= H - 10:
            break
        width = max(1, int(8 * min(1, 2.2 * i / length) * (1 - i / length)) + 1)
        for k in range(-1, width):
            xx = (x + k) % W
            if y < tops[xx][0] + 3:                     # stay inside the face, below the crest
                continue
            if k < 0:
                c.set(xx, y, light)
            elif k < width - 1 or (x + y) % 2:          # dithered trailing edge
                c.set(xx, y, shade)


far = [(30, 120, 1.0), (118, 100, 0.95), (210, 128, 0.9), (300, 106, 1.05), (360, 92, 1.1)]
near = [(70, 72, 0.7), (160, 58, 0.8), (250, 80, 0.65), (340, 54, 0.85)]

far_tops = draw_ridge(far, 30, 1, ["soft-sky", "dusk-blue", "dusk-blue"], ["dusk", "dusk", "dusk-blue"],
                      cap=("cream", "pale-stone"), cap_depth=18, crease=0.4)
for x0, length in [(18, 52), (102, 44), (186, 60), (282, 48), (350, 36)]:
    spur(far_tops, x0, length, "dusk", "soft-sky", lean=0.45)

tops = draw_ridge(near, 10, 3, ["pale-stone", "stone", "stone"], ["deep-dusk", "deep-dusk", "dusk"],
                  mist="pale-stone", crease=0.6)
for x0, length in [(44, 50), (142, 36), (220, 56), (324, 36)]:
    spur(tops, x0, length, "deep-dusk", "pale-stone", lean=0.4)

s.still(c)
s.save("Assets/Art/Props/TmpBgMountains.aseprite")
