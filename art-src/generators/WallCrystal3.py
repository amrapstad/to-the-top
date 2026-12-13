import pathlib, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from crystal_kit import draw_shard, tip_pixel, sparkle, rock

# WallCrystal3 (issue 51), round 5, redrawn from scratch to match the owner's reference picture.
# Crystals: effects style (no outline; electric-cyan, teal, violet, glow-white, night). Rock nub:
# world style (rust, clay, bark outline), the same warm rock as CaveBackdrop.
# Variant 3, one massive cyan spire leaning right, wide enough to show its facets clearly, with
# small violet and cyan shards huddled at its foot.
# idle (4 frames, loops): glint climbs the spire, sparkle on its tip, glint on a foot shard.
W, H = 32, 48
s = Sprite(W, H)

MAIN = ((13.5, 45), (21.5, 3), 6.5, "cyan")
FOOT = ((22.5, 45), (28.5, 33), 2.6, "cyan")
SHARDS = [                                      # back to front
    ((8.5, 45), (2.5, 28), 3.2, "violet"),
    ((21, 45), (29.5, 27), 3.0, "violet"),
    MAIN,
    ((7.5, 45), (4.5, 36), 2.6, "cyan"),
    FOOT,
]


def frame(glint=None, spark=False, second=False):
    c = s.canvas()
    for sh in SHARDS:
        draw_shard(c, *sh, glint=glint if sh is MAIN else None)
    rock(c, 15, 49, 15, 7, seed=3)
    if spark:
        sparkle(c, *tip_pixel(*MAIN[:2]))
    if second:
        sparkle(c, *tip_pixel(*FOOT[:2]), big=False)
    return c


s.animation("idle", [(frame(), 320), (frame(glint=0.35), 140),
                     (frame(glint=0.62, spark=True), 220), (frame(second=True), 200)], loops=True)
s.save("Assets/Art/Props/WallCrystal3.aseprite")
