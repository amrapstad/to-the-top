import pathlib, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# CampSky (issue 49: tower removed). Background layer, the only opaque one: world palette, no outline, at most 10
# colors. A calm dusk sky ramping from deep-dusk at the top through dusk and dusk-blue to a warm
# peach band at the horizon, a few soft clouds lit from the top-left, a handful of small stars,
# and open sky only (no tower). Width 320 (10 x 32) and the stars and clouds
# wrap, so the layer tiles when it scrolls.
W, H = 320, 180
s = Sprite(W, H)
c = s.canvas()
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
HORIZON = 84                       # the far forest covers everything below about y 60


def ramp(colors, t, x, y):
    t = min(max(t, 0.0), 0.9999) * (len(colors) - 1)
    i = int(t)
    return colors[i + 1] if (t - i) * 16 > BAYER[y % 4][x % 4] + 0.5 else colors[i]


SKY = ["deep-dusk", "dusk", "dusk-blue", "soft-sky", "peach"]
# banded sky: each tone gets a solid band and a short dithered step (6 px) into the next
BANDS = [12, 26, 38, 48]                           # where each tone starts dithering into the next
for y in range(H):
    for x in range(W):
        col = SKY[-1]
        for i, b in enumerate(BANDS):
            if y < b:
                col = SKY[i]
                break
            if y < b + 6:
                col = SKY[i + 1] if (y - b + 0.5) / 6 * 16 > BAYER[y % 4][x % 4] else SKY[i]
                break
        c.set(x, y, col)

# ---------------------------------------------------------------- clouds: flat-bottomed, lit on top
def cloud(cx, cy, w, tone, light, under=None):
    for off in (-W, 0, W):
        x0 = cx + off
        lumps = [(x0 - w * 0.30, cy, w * 0.26, 3.5), (x0, cy - 2, w * 0.30, 4.5), (x0 + w * 0.32, cy, w * 0.24, 3.2)]
        for y in range(cy - 8, cy + 3):
            for x in range(int(x0 - w * 0.6), int(x0 + w * 0.6) + 1):
                if not 0 <= x < W or y > cy + 1:
                    continue
                inside = lambda yy: any(((x - lx) / rx) ** 2 + ((yy - ly) / ry) ** 2 <= 1 for lx, ly, rx, ry in lumps)
                if inside(y):
                    # lit rim: the point 1.5 px above is outside the whole cloud (light from the top)
                    col = tone if inside(y - 1.5) else light
                    if under and y == cy + 1:              # flat shaded underside keeps it off the band below
                        col = under
                    c.set(x, y, col)


cloud(60, 9, 46, "dusk", "dusk-blue")
cloud(140, 22, 38, "dusk-blue", "soft-sky")
cloud(272, 20, 54, "dusk-blue", "soft-sky")
cloud(296, 46, 34, "soft-sky", "cream", "dusk-blue")
cloud(30, 42, 40, "soft-sky", "cream", "dusk-blue")
cloud(112, 44, 24, "soft-sky", "cream", "dusk-blue")          # floats clear of the horizon, so it reads as a cloud, not a hill

# ---------------------------------------------------------------- stars: small crosses or single points, top band only
for sx, sy, big in [(18, 6, 1), (47, 15, 0), (96, 8, 1), (116, 12, 0), (165, 5, 0), (178, 18, 1),
                    (242, 9, 0), (306, 12, 1), (312, 4, 0), (233, 24, 0), (80, 22, 0)]:
    c.set(sx, sy, "cream")
    if big:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            c.set((sx + dx) % W, sy + dy, "pale-stone")

s.still(c)
s.save("Assets/Art/Props/CampSky.aseprite")
