import pathlib, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# Temporary sample (delete before release). Background style: dusky sky layer, no outline.
# 384x192 (12x6 units at 32 px per unit). Bands from deep dusk at the top to cream at the
# horizon, joined by ordered (Bayer) dithers, so the gradient uses palette colors only.
W, H = 384, 192
s = Sprite(W, H)
c = s.canvas()

BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]

# Solid bands with a 12-row ordered dither where two bands meet (a banded ramp, not noise
# everywhere). stops: (color, row where it is fully reached); rows between two stops blend.
bands = [("deep-dusk", 0), ("dusk", 24), ("dusk-blue", 52), ("soft-sky", 84), ("peach", 126), ("cream", 154)]
stops = []
for i, (color, top) in enumerate(bands):
    end = bands[i + 1][1] - 6 if i + 1 < len(bands) else H
    stops += [(color, top + 6 if i else 0), (color, end)]
for y in range(H):
    for i in range(len(stops) - 1):
        (a, ya), (b, yb) = stops[i], stops[i + 1]
        if ya <= y < yb:
            break
    t = (y - ya) / max(1, yb - ya)
    for x in range(W):
        c.set(x, y, b if t * 16 > BAYER[y % 4][x % 4] + 0.5 else a)


def cloud(x, y, w, body, light, shade):
    """A soft cumulus: flat base, four puffs on top. Lit top-left, shaded along the base."""
    layer = s.canvas()
    for off in (-W, 0, W):          # wrap so the layer tiles
        cx = x + off
        layer.ellipse(cx + w * 0.50, y + 9, w * 0.50, 5, body)
        layer.ellipse(cx + w * 0.22, y + 6, w * 0.15, 6, body)
        layer.ellipse(cx + w * 0.42, y + 3, w * 0.18, 9, body)
        layer.ellipse(cx + w * 0.63, y + 4, w * 0.15, 8, body)
        layer.ellipse(cx + w * 0.80, y + 7, w * 0.12, 5, body)
        layer.rect(cx - 2, y + 13, w + 4, 4, None)     # flat base
    for _ in range(2):
        layer.edge(light, dx=-1, dy=-1, only=body)     # 2 px rim light on the top-left
    layer.edge(shade, dx=0, dy=1)                      # base rows in shadow
    layer.edge(shade, dx=0, dy=1, only=body)
    # dither the shadow up into the body a little: a soft underside
    for yy in range(layer.height):
        for xx in range(layer.width):
            if layer.get(xx, yy) == layer.palette(body) and layer.get(xx, yy + 1) == layer.palette(shade) \
                    and (xx + yy) % 2 == 0:
                layer.set(xx, yy, shade)
    c.paste(layer)


cloud(24, 70, 84, "peach", "cream", "dusk-blue")
cloud(210, 24, 58, "dusk-blue", "soft-sky", "dusk")
cloud(282, 96, 92, "peach", "cream", "dusk-blue")
cloud(120, 128, 60, "cream", "cream", "sand")
cloud(340, 40, 40, "dusk-blue", "soft-sky", "dusk")

# faint stars in the darkest band: single dim dots and two small crosses
for x, y in [(12, 5), (47, 12), (83, 4), (121, 10), (160, 6), (181, 17), (98, 24), (30, 28),
             (250, 8), (300, 14), (330, 5), (366, 20), (200, 30), (60, 34)]:
    c.set(x, y, "pale-stone")
for x, y in [(140, 16), (276, 26)]:
    c.set(x, y, "cream")
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        c.set(x + dx, y + dy, "pale-stone")

s.still(c)
s.save("Assets/Art/Props/TmpBgSky.aseprite")
