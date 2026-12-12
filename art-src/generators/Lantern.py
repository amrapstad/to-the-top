import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# Lantern (round 4). World style: bark outline, 7 colors plus the outline, light from the top-left.
# A camp lamp post to line the paths: a rust wooden post with a clay lit edge on a small stone
# foot, a crossarm, and a hanging iron lantern whose glass glows cream at the core and peach
# toward the frame. Its own sprite, so lamps can be placed and parallaxed one by one.
W, H = 16, 32
s = Sprite(W, H)

c = s.canvas()
# post and foot
c.rect(4, 4, 3, 26, "rust").rect(4, 4, 1, 26, "clay")
c.rect(2, 29, 7, 3, "stone").rect(2, 29, 7, 1, "pale-stone").rect(7, 30, 2, 2, "dusk")
# crossarm with a brace
c.rect(3, 4, 10, 2, "rust").rect(3, 4, 10, 1, "clay")
c.line(7, 8, 9, 6, "rust")
# hook and lantern
c.rect(11, 6, 1, 2, "stone")
lamp = s.canvas()
lamp.polygon([(9, 9), (13, 9), (14, 11), (8, 11)], "stone")           # cap
lamp.rect(9, 11, 5, 7, "dusk")                                         # frame
lamp.rect(10, 12, 3, 5, "peach")                                       # glass
lamp.rect(10, 12, 2, 3, "cream")                                       # bright core, upper-left
lamp.rect(9, 18, 5, 1, "stone")                                        # base
lamp.set(11, 8, "stone")
lamp.set(9, 9, "pale-stone").set(10, 9, "pale-stone")
c.paste(lamp)
c.outline("bark")
s.still(c)
s.save("Assets/Art/Props/Lantern.aseprite")
