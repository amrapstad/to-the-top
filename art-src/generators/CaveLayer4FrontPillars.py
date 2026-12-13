import pathlib, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import cave_kit

# CaveLayer4FrontPillars (issue 51), round 8: layer 4 of 4 of the cave background, counted from the back
# (1 = furthest, 4 = nearest). All four are painted together in cave_kit.py; see its header.
cave_kit.save(cave_kit.MID, Sprite, "Assets/Art/Props/CaveLayer4FrontPillars.aseprite")
