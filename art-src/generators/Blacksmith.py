import pathlib, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# Blacksmith (round 3, redrawn from scratch; issue 53 adds the looping 4-frame idle). World style: 8 colors plus the bark outline, light from
# the top-left. A stone forge with a tapered chimney and a glowing arched hearth, a plank lean-to on
# a post with hanging hammer, tongs and horseshoe, an anvil on a stump with a hot blade, a weapon rack
# and a coal pile. Brief colors: rust and clay wood, peach/cream glow, stone/dusk iron.
W, H = 80, 56
s = Sprite(W, H)
c = None
OUT = "bark"
LIGHT, STONE, IRON, DARK = "pale-stone", "stone", "dusk", "deep-dusk"
WOOD, WOOD_L, HOT, CORE = "rust", "clay", "peach", "cream"
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
G = H - 1        # ground row


def ramp(colors, t, x, y):
    t = min(max(t, 0.0), 0.9999) * (len(colors) - 1)
    i = int(t)
    return colors[i + 1] if (t - i) * 16 > BAYER[y % 4][x % 4] + 0.5 else colors[i]


def stones(x0, y0, x1, y1, inside=lambda x, y: True, course=4):
    """Fill with stone blocks: lit top-left edges, mortar lines in bark, dusk on the right side."""
    for y in range(y0, y1 + 1):
        row = (y - y0) // course
        off = 3 if row % 2 else 0
        for x in range(x0, x1 + 1):
            if not inside(x, y):
                continue
            bx = (x - x0 + off) % 7
            by = (y - y0) % course
            if by == course - 1 or bx == 6:
                col = OUT
            elif by == 0 or bx == 0:
                col = LIGHT
            else:
                col = STONE
            if x > x1 - 3 and col == STONE:
                col = IRON
            c.set(x, y, col)


def roof_y(x):
    return 13 + (x - 22) * 7 // 57


def forge_in(x, y):
    if y < 28:
        return False
    if y < 31:   # rounded shoulders
        return 4 + (31 - y) <= x <= 31 - (31 - y)
    return 3 <= x <= 31


def chimney_in(x, y):
    taper = (28 - y) // 9
    return 12 + taper <= x <= 22 - taper


def hang(x, y0, length):
    for y in range(y0, y0 + length):
        c.set(x, y, OUT)


# idle animation: only the hearth glow, the embers, the sparks and the hot blade change per frame
GLOW = [9.0, 8.0, 9.8, 8.6]        # glow radius: the fire breathes
GLOW_Y = [45, 45.5, 44.5, 45]      # hot spot bobs with the flames
SPARKS = [(14, 0), (18, 2), (21, 1)]   # (x, phase): fly out of the hearth mouth and up the stone face
SPARK_Y = [38, 34, 31, 28]
SPARK_DX = [0, 0, 1, 1]


def frame(t):
    global c
    c = s.canvas()
    # ---------------------------------------------------------------- roof plank lean-to (behind tools, in front of sky)
    for x in range(22, 80):
        y0 = roof_y(x)
        for y in range(y0, y0 + 5):
            k = y - y0
            col = WOOD_L if k == 0 else WOOD if k < 4 else OUT
            if (x - 22) % 6 == 5 and 0 < k < 4:
                col = OUT                                   # plank gaps
            c.set(x, y, col)
    # post and beam
    for y in range(roof_y(73) + 5, G + 1):
        c.set(72, y, WOOD_L).set(73, y, WOOD).set(74, y, WOOD)
    c.line(22, roof_y(22) + 6, 74, roof_y(74) + 5, WOOD)

    # ---------------------------------------------------------------- forge body and chimney
    stones(3, 28, 31, G, forge_in)


    stones(12, 2, 22, 29, chimney_in, course=4)
    c.rect(11, 1, 13, 2, IRON)                    # chimney cap
    c.line(11, 1, 23, 1, LIGHT)
    # hearth arch with radial glow
    HX, HY = 17, 44
    for y in range(35, 49):
        for x in range(8, 27):
            dx, dy = (x - HX) / 9.5, (y - 48) / 13.0
            d = (dx * dx + dy * dy) ** 0.5
            if d <= 1.0:
                if d > 0.9:
                    col = OUT
                else:
                    g = ((x - HX) ** 2 + ((y - GLOW_Y[t]) * 1.4) ** 2) ** 0.5 / GLOW[t]
                    col = ramp([CORE, HOT, WOOD_L, WOOD], g, x, y)
                c.set(x, y, col)
    # coals at the hearth floor
    for x in range(9, 26):
        c.set(x, 47, DARK if x % 3 else WOOD_L)
        c.set(x, 48, DARK)
    for k, x in enumerate((11, 15, 19, 23)):        # embers glint, alternating left and right
        lit = (k + t) % 2
        c.set(x + lit, 46, HOT).set(x + 1 - lit, 46, DARK)
    # stone sill under the hearth
    c.rect(6, 49, 23, 2, LIGHT)
    c.line(6, 50, 28, 50, STONE)
    c.line(6, 51, 28, 51, OUT)

    # bellows leaning on the forge
    c.polygon([(26, 42), (34, 40), (35, 46), (27, 47)], WOOD_L)
    c.line(27, 47, 35, 46, WOOD)
    c.line(30, 41, 31, 47, WOOD)
    c.line(35, 43, 39, 42, WOOD)

    # ---------------------------------------------------------------- hanging tools under the roof
    # hammer
    hang(36, roof_y(36) + 6, 3)
    c.rect(36, roof_y(36) + 9, 1, 8, WOOD_L)
    c.rect(34, roof_y(36) + 9, 5, 3, IRON)
    c.line(34, roof_y(36) + 9, 38, roof_y(36) + 9, LIGHT)
    # tongs
    hang(43, roof_y(43) + 6, 2)
    c.line(42, roof_y(43) + 8, 41, roof_y(43) + 18, IRON)
    c.line(44, roof_y(43) + 8, 45, roof_y(43) + 18, STONE)
    c.set(43, roof_y(43) + 8, LIGHT)
    # horseshoe (2 px thick U)
    hang(51, roof_y(51) + 6, 2)
    hy = roof_y(51) + 8
    for x in range(48, 55):
        for y in range(hy, hy + 8):
            d = ((x - 51) ** 2 + max(0, y - hy - 4) ** 2 * 1.4) ** 0.5
            if (x in (48, 49, 53, 54) and y < hy + 5) or (y >= hy + 4 and 1.5 <= d <= 3.6):
                c.set(x, y, LIGHT if x < 51 else STONE)
    # saw / file
    hang(58, roof_y(58) + 6, 2)
    c.rect(58, roof_y(58) + 8, 2, 9, STONE)
    c.line(58, roof_y(58) + 8, 58, roof_y(58) + 16, LIGHT)

    # ---------------------------------------------------------------- anvil on a stump, hot blade
    # stump
    for y in range(47, G + 1):
        for x in range(40, 52):
            col = WOOD_L if x < 42 else WOOD if x < 50 else OUT
            c.set(x, y, col)
    c.line(39, G, 52, G, WOOD)
    c.line(40, 47, 51, 47, HOT)                     # cut ring top
    # anvil
    c.polygon([(34, 37), (55, 37), (55, 39), (51, 41), (49, 41), (49, 44), (52, 46), (39, 46), (42, 44), (42, 41),
               (37, 40)], IRON)
    c.line(35, 37, 54, 37, LIGHT)
    c.line(38, 38, 54, 38, STONE)
    c.line(42, 42, 42, 45, STONE)
    c.set(33, 37, IRON).set(32, 38, IRON)          # horn tip
    # hot blade on top
    c.line(40, 36, 53, 36, HOT)
    core = [(45, 52), (46, 51), (44, 53), (46, 51)][t]   # the white-hot core pulses
    c.line(core[0], 35, core[1], 35, CORE)
    if t == 2:
        c.set(47, 36, CORE).set(48, 36, CORE)
    c.set(54, 36, WOOD_L)
    c.line(37, 36, 39, 36, WOOD)                    # handle

    # ---------------------------------------------------------------- weapon rack
    c.rect(59, 33, 13, 2, WOOD)                     # top bar
    c.line(59, 33, 71, 33, WOOD_L)
    c.rect(59, 50, 13, 2, WOOD)
    for x in (59, 71):
        for y in range(31, G + 1):
            c.set(x, y, WOOD_L if x == 59 else WOOD)
    # swords: blade, crossguard, grip, pommel
    for x in (62, 65):
        c.line(x, 25, x, 44, LIGHT)
        c.line(x + 1, 25, x + 1, 44, STONE)
        c.set(x, 24, LIGHT)
        c.line(x - 1, 45, x + 2, 45, HOT)
        c.rect(x, 46, 2, 3, WOOD)
        c.set(x, 49, HOT)
    # axe
    c.line(68, 26, 68, 49, WOOD_L)
    c.polygon([(69, 27), (73, 25), (73, 32), (69, 30)], STONE)
    c.line(73, 25, 73, 32, LIGHT)
    # spear behind the post
    c.line(76, 18, 76, G, WOOD)
    c.polygon([(76, 12), (77, 16), (76, 18), (75, 16)], LIGHT)

    # ---------------------------------------------------------------- coal pile in front of the forge
    for y in range(47, G + 1):
        half = (y - 46) * 1.6
        for x in range(int(30 - half), int(30 + half) + 1):
            lumpy = (x * 5 + y * 3) % 7
            col = IRON if (lumpy == 0 or (x < 30 and lumpy == 3)) else DARK
            c.set(x, y, col)
    c.set(29, 47, IRON).set(30, 47, DARK)
    c.set(33, 52, HOT).set(26, 54, WOOD_L)          # a couple of embers
    c.outline(OUT)
    for x, phase in SPARKS:                         # sparks drawn last so nothing covers them
        k = (t + phase) % 4
        sx, sy = x + SPARK_DX[k], SPARK_Y[k]
        if k < 3:                                   # bright head with a peach trail below it
            c.set(sx, sy, CORE).set(sx, sy + 1, HOT)
        else:                                       # last frame: a single cooling peach pixel
            c.set(sx, sy, HOT)
    return c


s.animation("idle", [(frame(t), 130) for t in range(4)], loops=True)
s.save("Assets/Art/Props/Blacksmith.aseprite")
