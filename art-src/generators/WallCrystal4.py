import pathlib, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from crystal_kit import draw_shard, tip_pixel, sparkle, rock

# WallCrystal4 (issue 51), round 5, redrawn from scratch to match the owner's reference picture.
# Crystals: effects style (no outline; electric-cyan, teal, violet, glow-white, night). Rock: world
# style (rust, clay, bark outline), the same warm rock as CaveBackdrop.
# Variant 4 grows sideways out of a wall: a rock ledge juts from the left edge (cut off, as if part
# of the wall) and the shards fan up and to the right across the canvas. Flip it
# (SpriteRenderer.flipX) for a right-hand wall.
# idle (4 frames, loops): glint climbs the long shard, sparkle on its tip, glint on a second tip.
W, H = 32, 48
s = Sprite(W, H)

MAIN = ((4, 30), (27.5, 6), 4.6, "cyan")
SECOND = ((4, 34), (29, 27), 3.4, "cyan")
SHARDS = [                                      # back to front
    ((3, 26), (12.5, 3), 3.2, "violet"),
    ((4, 33), (24.5, 16), 3.4, "violet"),
    MAIN,
    SECOND,
    ((6, 41), (21.5, 37), 3.0, "violet"),
    ((5, 24), (11.5, 14), 2.4, "cyan"),
]


def frame(glint=None, spark=False, second=False):
    c = s.canvas()
    for sh in SHARDS:
        draw_shard(c, *sh, glint=glint if sh is MAIN else None)
    rock(c, 0, 31, 9, 16, seed=4)
    if spark:
        sparkle(c, *tip_pixel(*MAIN[:2]))
    if second:
        sparkle(c, *tip_pixel(*SECOND[:2]), big=False)
    return c


s.animation("idle", [(frame(), 320), (frame(glint=0.35), 140),
                     (frame(glint=0.62, spark=True), 220), (frame(second=True), 200)], loops=True)
s.save("Assets/Art/Props/WallCrystal4.aseprite")
