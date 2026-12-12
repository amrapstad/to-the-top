import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# Banner (round 4). World style: bark outline, 6 colors plus the outline, light from the top-left.
# A camp banner on a tall pole for around the central fire: a swallowtail clay cloth with a lit
# left fold, rust shade folds and a cream tower emblem (the camp's goal), hanging from a crossbar
# on a rust pole with a sand finial. The pole stands on the bottom row.
W, H = 16, 40
s = Sprite(W, H)

c = s.canvas()
c.rect(3, 3, 2, 37, "rust").rect(3, 3, 1, 37, "clay")                  # pole
c.rect(2, 1, 4, 2, "sand").set(3, 0, "cream").set(4, 0, "sand")        # finial
c.rect(3, 4, 11, 1, "rust")                                            # crossbar
cloth = s.canvas()
cloth.polygon([(5, 5), (14, 5), (14, 26), (10, 22), (5, 26)], "clay")
for y in range(5, 27):                                                 # vertical folds
    for x in range(5, 15):
        if cloth.opaque(x, y):
            if x == 5 or x == 6 and y % 3:
                cloth.set(x, y, "peach")
            elif x in (9, 13):
                cloth.set(x, y, "rust")
# tower emblem: a crenellated top, a slim shaft and a wider foot
cloth.set(8, 8, "cream").set(10, 8, "cream").set(12, 8, "cream").rect(8, 9, 5, 1, "cream")
cloth.rect(9, 10, 3, 7, "cream").rect(10, 12, 1, 2, "rust")
cloth.rect(8, 17, 5, 1, "cream")
c.paste(cloth)
c.rect(1, 39, 6, 1, "rust")
c.outline("bark")
s.still(c)
s.save("Assets/Art/Props/Banner.aseprite")
