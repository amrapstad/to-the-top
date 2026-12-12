import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# Palisade (round 4). World style: bark outline, 6 colors plus the outline, light from the
# top-left. One 64 px section of the camp's log wall; sections sit side by side (they tile) to
# fence the clearing off from the forest, and each is its own sprite for parallax. Sharpened
# stakes of slightly different heights, lit clay on the left and rust in the shade, bound by two
# rope bands, standing on the bottom row.
W, H = 64, 40
s = Sprite(W, H)

c = s.canvas()
HEIGHTS = [5, 2, 4, 1, 3, 6, 2, 4]                 # how far each stake's tip sits below the top
for i, drop in enumerate(HEIGHTS):
    x0 = i * 8
    stake = s.canvas()
    top = 1 + drop
    stake.polygon([(x0 + 0.5, top + 5), (x0 + 3.5, top), (x0 + 6.5, top + 5), (x0 + 6.5, 40), (x0 + 0.5, 40)], "rust")
    for y in range(H):
        for x in range(x0, x0 + 8):
            if stake.opaque(x, y):
                if x <= x0 + 1:
                    stake.set(x, y, "clay")                         # lit left side
                elif x >= x0 + 6:
                    stake.set(x, y, "bark")                         # shaded right side
    stake.set(x0 + 2, top + 2, "sand").set(x0 + 3, top + 1, "sand")  # cut tip catches the light
    stake.set(x0 + 4, 14 + i % 3 * 6, "bark")                        # a knot
    c.paste(stake)
    c.set(x0 + 7, 39, None)
# two rope bands across the stakes
for ry in (12, 30):
    for x in range(W):
        if c.opaque(x, ry):
            c.set(x, ry, "sand" if x % 4 < 2 else "sage")
            c.set(x, ry + 1, "sage" if x % 4 < 2 else "stone")
c.outline("bark")
s.still(c)
s.save("Assets/Art/Props/Palisade.aseprite")
