import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# CampFx (#50): particle sprites for the base camp's effects (embers, sparks, smoke, dust, mist,
# spores, drips). White, so each ParticleSystem tints them with its own colours. Effects style:
# no outline. Soft shapes are dithered (pixel art has no partial transparency here), so a particle
# fades by its colour's alpha, not by blurred edges.
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def save(name, w, h, density):
    """density(x, y) in [0, 1] -> dithered white pixels."""
    s = Sprite(w, h)
    c = s.canvas()
    for y in range(h):
        for x in range(w):
            if density(x, y) * 16 > BAYER[y % 4][x % 4] + 0.5:
                c.set(x, y, "white")
    s.still(c)
    s.save(f"Assets/Art/Effects/{name}.aseprite", previews=False)


def blob(w, h, power=1.0):
    def d(x, y):
        u = (x + 0.5 - w / 2) / (w / 2)
        v = (y + 0.5 - h / 2) / (h / 2)
        return max(0.0, 1.0 - math.sqrt(u * u + v * v)) ** power * 1.6
    return d


save("FxPixel", 1, 1, lambda x, y: 1.0)          # embers, sparks, dust, spores, drips
save("FxSoft", 4, 4, blob(4, 4, 0.6))             # a slightly bigger glowing ember
save("FxSmoke", 12, 12, blob(12, 12, 1.2))        # smoke puff
save("FxMist", 48, 16, blob(48, 16, 1.6))         # low ground mist
save("FxGlow", 64, 64, lambda x, y: max(0.0, 1.0 - math.hypot(x + 0.5 - 32, y + 0.5 - 32) / 32) ** 2.2 * 0.9)  # far cave glow
