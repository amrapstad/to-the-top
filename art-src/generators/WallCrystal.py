import pathlib, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from crystal_kit import draw_shard, tip_pixel, sparkle, rock

# WallCrystal (issue 51), round 5, redrawn from scratch to match the owner's reference picture.
# Crystals: effects style (no outline; electric-cyan, teal, violet, glow-white, night). The rock nub
# they grow from: world style (rust, clay, peach, bark outline), the same warm rock as CaveBackdrop.
# Variant 1, the classic cluster: one tall cyan spire, a second cyan shard, two violet shards
# behind and small cyan shards at the foot, rooted in a rock nub on the bottom row.
# idle (4 frames, loops): glint climbs the spire, sparkle on its tip, glint on the second tip.
W, H = 32, 48
s = Sprite(W, H)

MAIN = ((14.5, 45), (13.5, 2), 5.0, "cyan")
SECOND = ((20.5, 45), (23.5, 13), 3.6, "cyan")
SHARDS = [                                      # back to front
    ((22, 45), (29, 18), 3.6, "violet"),
    ((10, 45), (2.5, 21), 3.6, "violet"),
    SECOND,
    MAIN,
    ((7.5, 45), (3.5, 36), 2.4, "cyan"),
    ((25.5, 45), (30, 38), 2.0, "cyan"),
]


def frame(glint=None, spark=False, second=False):
    c = s.canvas()
    for sh in SHARDS:
        draw_shard(c, *sh, glint=glint if sh is MAIN else None)
    rock(c, 16, 49, 15, 7.5, seed=1)
    if spark:
        sparkle(c, *tip_pixel(*MAIN[:2]))
    if second:
        sparkle(c, *tip_pixel(*SECOND[:2]), big=False)
    return c


s.animation("idle", [(frame(), 320), (frame(glint=0.35), 140),
                     (frame(glint=0.6, spark=True), 220), (frame(second=True), 200)], loops=True)
s.save("Assets/Art/Props/WallCrystal.aseprite")
