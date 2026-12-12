import pathlib, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# Temporary sample (delete before release). Effects style: a pulsing firefly spark, no outline.
# A glow-white core, a sun inner glow, and a neon-lime halo whose outer ring is an ordered
# dither that thins out with distance (a gradient made of palette colors only). At the peak,
# cross rays and diagonal glints flare out, then drift away as the glow fades.
N = 32
s = Sprite(N, N)
CX = CY = 15
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def dist(x, y):
    return ((x - CX) ** 2 + (y - CY) ** 2) ** 0.5


def spark(halo, inner, core, rays=0, ray_from=1, diag=0, diag_from=1):
    c = s.canvas()
    for y in range(N):
        for x in range(N):
            d = dist(x, y)
            b = BAYER[y % 4][x % 4] + 0.5
            if d <= core:
                c.set(x, y, "glow-white")
            elif d <= inner:
                c.set(x, y, "sun")
            elif d <= inner + 1.5 and (d - inner) / 1.5 * 16 < b:    # sun dithers into lime
                c.set(x, y, "sun")
            elif d <= halo * 0.55:
                c.set(x, y, "neon-lime")
            elif d <= halo and (d - halo * 0.55) / (halo * 0.45) * 16 < b * 0.9:
                c.set(x, y, "neon-lime")                              # thinning outer halo
    for i in range(ray_from, rays + 1):        # cross rays: white near the body, sun, lime tips
        col = "glow-white" if i <= core + 1 else ("sun" if i < rays - 2 else "neon-lime")
        for dx, dy in ((i, 0), (-i, 0), (0, i), (0, -i)):
            c.set(CX + dx, CY + dy, col)
    for i in range(diag_from, diag + 1):       # diagonal glints, shorter than the rays
        col = "sun" if i < diag - 1 else "neon-lime"
        for dx, dy in ((i, i), (-i, -i), (i, -i), (-i, i)):
            c.set(CX + dx, CY + dy, col)
    c.set(CX, CY, "glow-white")                # the core is always lit
    return c


frames = [
    (spark(3.0, 1.0, 0.0), 140),                                   # dim ember
    (spark(5.0, 2.0, 1.0), 90),                                    # waking
    (spark(7.5, 3.2, 1.0, rays=6), 80),                            # brightening, rays start
    (spark(10.0, 4.4, 1.6, rays=11, diag=5), 110),                 # peak flare
    (spark(9.0, 4.0, 1.6, rays=14, diag=7), 100),                  # rays reach out
    (spark(7.0, 3.0, 1.0, rays=14, ray_from=10, diag=9, diag_from=7), 90),   # rays detach as glints
    (spark(5.0, 2.0, 1.0, diag=11, diag_from=10), 100),            # glints drift out, glow fades
    (spark(3.6, 1.3, 0.0), 140),                                   # back toward the ember
]
s.animation("glow", frames, loops=True)
s.save("Assets/Art/Effects/TmpFirefly.aseprite")
