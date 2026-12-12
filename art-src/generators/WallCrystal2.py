import pathlib, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from crystal_kit import draw_shard, tip_pixel, sparkle, rock

# WallCrystal2 (issue 51), round 5, redrawn from scratch to match the owner's reference picture.
# Crystals: effects style (no outline; violet, electric-cyan, teal, glow-white, night). Rock nub:
# world style (rust, clay, bark outline), the same warm rock as CaveBackdrop.
# Variant 2, a low, wide violet fan: five violet shards spread from one root like an open hand,
# two short cyan shards in front, on a wide rock nub on the bottom row.
# idle (4 frames, loops): glint climbs the middle violet shard, sparkle on its tip, then a small
# glint on the front cyan shard.
W, H = 32, 48
s = Sprite(W, H)

MAIN = ((16, 45), (16.5, 17), 3.8, "violet")
FRONT = ((19.5, 45), (23.5, 30), 3.2, "cyan")
SHARDS = [                                      # back to front
    ((13, 45), (2.5, 27), 3.2, "violet"),
    ((19, 45), (29.5, 26), 3.2, "violet"),
    ((14, 45), (8.5, 20), 3.4, "violet"),
    ((18, 45), (24.5, 19), 3.4, "violet"),
    MAIN,
    ((12.5, 45), (8.5, 33), 2.8, "cyan"),
    FRONT,
]


def frame(glint=None, spark=False, second=False):
    c = s.canvas()
    for sh in SHARDS:
        draw_shard(c, *sh, glint=glint if sh is MAIN else None)
    rock(c, 16, 49, 15, 6.5, seed=2)
    if spark:
        sparkle(c, *tip_pixel(*MAIN[:2]))
    if second:
        sparkle(c, *tip_pixel(*FRONT[:2]), big=False)
    return c


s.animation("idle", [(frame(), 320), (frame(glint=0.35), 140),
                     (frame(glint=0.62, spark=True), 220), (frame(second=True), 200)], loops=True)
s.save("Assets/Art/Props/WallCrystal2.aseprite")
