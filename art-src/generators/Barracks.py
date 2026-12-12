import pathlib, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite
import math

# Barracks (round 3, redrawn from scratch; issue 53 adds the looping 4-frame idle: a wave travels along
# the banner, the free end moving up to 2 px while the pole edge stays fixed; everything else stays still). World style: 8 colors plus the bark outline, light from
# the top-left. A large ridge tent seen at three-quarters: a lit cream-to-sage front gable with its
# flaps tied open on a dusk interior holding two clay bedrolls and a cream pillow, a long shaded sage
# side with seams, guy ropes, a clay banner on the ridge pole, a weapon stand with two spears and a
# round shield, and a straw training dummy. Brief colors: sage, cream, clay.
W, H = 80, 56
s = Sprite(W, H)
c = None
OUT = "bark"
CREAM, SAGE, MOSS, CLAY = "cream", "sage", "moss", "clay"
RUST, STRAW, IRON, DARK = "rust", "sand", "stone", "dusk"
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
G = H - 1


def ramp(colors, t, x, y):
    t = min(max(t, 0.0), 0.9999) * (len(colors) - 1)
    i = int(t)
    return colors[i + 1] if (t - i) * 16 > BAYER[y % 4][x % 4] + 0.5 else colors[i]


def put(layer, outline=True):
    if outline:
        layer.outline(OUT)
    c.paste(layer)


def inside(pts, x, y):
    n, hit = len(pts), False
    for i in range(n):
        (x0, y0), (x1, y1) = pts[i], pts[(i + 1) % n]
        if (y0 > y) != (y1 > y) and x < x0 + (y - y0) * (x1 - x0) / (y1 - y0):
            hit = not hit
    return hit


def frame(t):
    global c
    c = s.canvas()
    # ---------------------------------------------------------------- banner pole and flag (behind the tent)
    APEX = (20, 13)
    L = s.canvas()
    L.line(20, 1, 20, 14, RUST)
    L.set(20, 0, STRAW)
    put(L)
    L = s.canvas()
    flag = [(21, 2), (33, 3), (30, 6), (33, 9), (21, 9)]
    L.polygon(flag, CLAY)
    L.line(21, 2, 32, 3, CREAM)
    L.line(21, 9, 31, 9, RUST)

    def dy(x):                                 # wave: columns shift more toward the free end
        return round(1.8 * (x - 21) / 12 * math.sin(2 * math.pi * t / 4 - (x - 21) * 0.28))
    WV = s.canvas()
    for x in range(21, 35):
        for y in range(H):
            if L.opaque(x, y):
                WV.set(x, y + dy(x), L.get(x, y))
    WV.rect(24, 5 + dy(25), 3, 2, CREAM)       # emblem moves as one piece with its middle column
    WV.set(25, 4 + dy(25), CREAM)
    put(WV)

    # ---------------------------------------------------------------- tent: long side first, then the gable
    side = [(APEX[0], APEX[1]), (56, 10), (66, 47), (38, 53)]
    gable = [(APEX[0], APEX[1]), (38, 53), (2, 53)]
    T = s.canvas()
    for y in range(0, H):
        for x in range(W):
            if inside(side, x, y):
                u = (x - 20) / 46 * 0.5 + (y - 10) / 43 * 0.7
                col = ramp([SAGE, SAGE, MOSS, MOSS], u, x, y)
                if (x - 20 - (y - 13) * 0.35) % 9 < 1:          # roof seams running down the slope
                    col = MOSS
                T.set(x, y, col)
    for y in range(0, H):
        for x in range(W):
            if inside(gable, x, y):
                u = (x - APEX[0]) / 18 * 0.35 + (y - APEX[1]) / 40 * 0.6
                T.set(x, y, ramp([CREAM, CREAM, SAGE, SAGE], u + 0.25, x, y))
    # ridge and crease between gable and side
    T.line(APEX[0], APEX[1], 38, 53, OUT)
    T.line(APEX[0] + 1, APEX[1], 56, 10, CREAM)
    T.line(57, 10, 66, 47, MOSS)
    # scalloped hem along the side
    for x in range(39, 66):
        yb = 53 - (x - 38) * 6 / 28
        T.set(x, int(yb) + 1, MOSS if x % 4 else None)
    put(T)

    # open doorway with tied-back flaps
    D = s.canvas()
    door = [(20, 24), (29, 53), (11, 53)]
    for y in range(H):
        for x in range(W):
            if inside(door, x, y):
                D.set(x, y, DARK)
    c.paste(D)
    F = s.canvas()
    F.polygon([(20, 23), (11, 53), (7, 53), (14, 38)], CREAM)       # left flap, lit
    F.polygon([(20, 23), (29, 53), (33, 53), (25, 38)], SAGE)       # right flap
    F.line(13, 40, 9, 41, CLAY)                                     # ties
    F.line(26, 40, 30, 41, CLAY)
    put(F)
    # bedrolls and pillow inside
    B = s.canvas()
    B.rect(13, 47, 9, 3, CLAY)
    B.line(13, 47, 21, 47, CREAM)
    B.rect(15, 50, 11, 3, RUST)
    B.line(15, 50, 25, 50, CLAY)
    B.rect(22, 44, 4, 3, CREAM)
    c.paste(B)

    # ---------------------------------------------------------------- guy ropes and pegs
    R = s.canvas()
    R.line(8, 38, 0, 50, STRAW)
    R.line(60, 20, 70, 30, STRAW)
    put(R, outline=False)
    c.set(0, 51, RUST).set(70, 31, RUST)

    # ---------------------------------------------------------------- weapon stand in front of the side
    L = s.canvas()
    L.line(44, 30, 41, G, RUST)
    L.line(53, 30, 56, G, RUST)
    L.line(42, 42, 55, 42, CLAY)
    L.line(43, 33, 54, 33, CLAY)
    put(L)
    L = s.canvas()
    for x, top in ((46, 18), (50, 16)):                     # spears
        L.line(x, top + 4, x, G - 1, STRAW)
        L.polygon([(x, top), (x + 1, top + 2), (x, top + 4), (x - 1, top + 2)], IRON)
        L.set(x, top + 1, CREAM)
        L.set(x, top + 5, CLAY)
    put(L)
    L = s.canvas()
    for y in range(36, 51):                                  # round shield leaning on the stand
        for x in range(41, 56):
            d = ((x - 48) ** 2 + (y - 43.5) ** 2) ** 0.5 / 7.2
            if d <= 1:
                if d > 0.8:
                    col = IRON if x + y < 92 else DARK
                else:
                    col = ramp([CREAM, CLAY, CLAY, RUST], (x - 41 + y - 36) / 28, x, y)
                L.set(x, y, col)
    L.rect(47, 42, 3, 3, IRON)
    L.set(47, 42, CREAM)
    put(L)

    # ---------------------------------------------------------------- training dummy
    L = s.canvas()
    L.line(73, 22, 73, G, RUST)
    L.line(72, 22, 72, G, CLAY)
    L.line(68, G, 77, G, RUST)
    L.rect(65, 27, 16, 2, CLAY)                             # arms
    L.line(65, 27, 79, 27, STRAW)
    put(L)
    L = s.canvas()
    for y in range(24, 43):                                  # straw body
        half = 4 if y < 40 else 3
        for x in range(73 - half, 73 + half + 1):
            L.set(x, y, ramp([CREAM, STRAW, STRAW, CLAY], (x - 73 + half) / (2 * half) * 0.8 + (y - 24) / 60, x, y))
    for y in (29, 36):
        L.line(69, y, 77, y, RUST)                           # rope bands
    L.rect(72, 31, 3, 3, CLAY)                               # target patch
    L.set(73, 32, CREAM)
    for y in range(16, 24):                                  # head
        for x in range(69, 78):
            if ((x - 73) / 3.6) ** 2 + ((y - 19.5) / 3.6) ** 2 <= 1:
                L.set(x, y, CREAM if x + y < 90 else STRAW)
    L.set(73, 15, STRAW).set(74, 14, STRAW)                  # straw tuft
    put(L)
    return c


s.animation("idle", [(frame(t), 200) for t in range(4)], loops=True)
s.save("Assets/Art/Props/Barracks.aseprite")
