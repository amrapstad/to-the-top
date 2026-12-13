import pathlib, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# Kitchen (round 3, redrawn from scratch; issue 53 adds the looping 4-frame idle: steam puffs rise from
# the pot, shrink and fade to single pale pixels, and the cook fire flickers through four flame shapes). World style: 8 colors plus the bark outline, light from
# the top-left. A tripod over a cook fire in a stone ring with an iron pot hanging on a chain and
# puffs of vapor, a drying line between two poles with leaf-green herb bundles and hams, a long
# plank table with bread, cheese, a bowl and a jug, and a water barrel with a ladle. The brief's red,
# orange and cream are rust, clay, peach and cream.
W, H = 80, 56
s = Sprite(W, H)
c = None
OUT = "bark"
CREAM, PEACH, CLAY, RUST = "cream", "peach", "clay", "rust"
WOOD_L, IRON, IRON_D, HERB = "sand", "stone", "dusk", "leaf"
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


def pole(L, x, top):
    for y in range(top, G + 1):
        L.set(x, y, WOOD_L).set(x + 1, y, CLAY)


# idle animation: only the steam and the flame change per frame
STEAM = [((57, 22.5), (54, 9), 0.0),        # (bottom, top, phase) per steam column
         ((67.5, 21.5), (70, 8), 0.5)]
FLAMES = [["     #   #   ",
           "  #  ##  #   ",
           "  ## ### ##  ",
           " ###o##o###  ",
           " ##ooo#ooo## ",
           "##ooo***oo###",
           "#oo*****ooo##",
           "#oo******oo##"],
          ["    #    #   ",
           "   #  ## #   ",
           "  ### ##o##  ",
           " ##o####o##  ",
           " ##ooo#ooo## ",
           "##oo****oo###",
           "#ooo****ooo##",
           "#oo******oo##"],
          ["      #      ",
           "  #   ##  #  ",
           "  ## #### ## ",
           " ###o#o##o## ",
           " ##ooooooo## ",
           "##ooo****o###",
           "#oo******oo##",
           "#oo******oo##"],
          ["   #    #    ",
           " #  ##  ##   ",
           " ## ##o###   ",
           " ##o###o###  ",
           " ##oo##ooo## ",
           "##ooo***oo###",
           "#oo*****ooo##",
           "#oo******oo##"]]


def frame(t):
    global c
    c = s.canvas()
    # ---------------------------------------------------------------- drying line between two poles
    L = s.canvas()
    pole(L, 14, 6)
    pole(L, 44, 6)
    L.set(14, 5, CLAY).set(45, 5, CLAY)
    put(L)
    L = s.canvas()
    for x in range(16, 44):
        L.set(x, 8 + (1 if 22 < x < 38 else 0), RUST)         # sagging line


    def herbs(L, x, y):
        L.set(x, y, RUST).set(x, y + 1, RUST)
        for k, (w, dy) in enumerate(((3, 2), (3, 3), (4, 4), (4, 5), (3, 6), (2, 7))):
            for xx in range(x - w // 2, x - w // 2 + w):
                L.set(xx, y + dy, ramp([WOOD_L, HERB, HERB, IRON_D], (xx - x + w / 2) / w * 0.8 + k * 0.08, xx, y + dy))
        L.set(x - 2, y + 4, HERB).set(x + 2, y + 6, HERB)


    def meat(L, x, y):
        """A cured ham hanging by its string: narrow tied top, round bottom, bone sticking out below."""
        L.set(x, y, RUST).set(x, y + 1, RUST)
        for dy, w in ((2, 3), (3, 3), (4, 5), (5, 5), (6, 7), (7, 7), (8, 7), (9, 5)):
            for xx in range(x - w // 2, x - w // 2 + w):
                u = xx - x
                L.set(xx, y + dy, PEACH if u < 0 and dy < 8 else CLAY if u < 2 else RUST)
        L.set(x - 1, y + 5, CREAM).set(x - 2, y + 7, CREAM)          # fat
        L.set(x, y + 10, CREAM).set(x, y + 11, CREAM).set(x + 1, y + 11, CREAM)   # bone end


    herbs(L, 19, 9)
    meat(L, 25, 9)
    herbs(L, 31, 9)
    meat(L, 37, 9)
    herbs(L, 42, 9)
    put(L)

    # ---------------------------------------------------------------- water barrel with ladle
    L = s.canvas()
    bx, by, bw, bh = 1, 36, 12, 20
    cx = bx + (bw - 1) / 2
    for y in range(by, by + bh):
        half = bw / 2 * (1 - ((y - by - bh / 2) / (bh / 2)) ** 2 * 0.2)
        for x in range(bx, bx + bw):
            if abs(x - cx) <= half:
                u = (x - cx) / half
                col = CLAY if u < 0.35 else RUST
                if u < -0.55:
                    col = WOOD_L
                if y - by in (3, 4, bh - 5, bh - 4):
                    col = IRON if u < 0.2 else IRON_D
                elif (x - bx) % 3 == 1 and -0.6 < u < 0.8:
                    col = RUST
                L.set(x, y, col)
    for x in range(bx + 1, bx + bw - 1):
        L.set(x, by, IRON_D)                                     # water surface
        L.set(x, by + 1, IRON)
    L.set(bx + 3, by, CREAM)
    put(L)
    L = s.canvas()
    L.line(9, 36, 13, 29, WOOD_L)                                # ladle handle
    L.rect(7, 35, 3, 2, IRON)
    put(L)

    # ---------------------------------------------------------------- long table with food
    L = s.canvas()
    L.rect(14, 40, 32, 3, WOOD_L)
    L.line(14, 40, 45, 40, CREAM)
    L.line(14, 42, 45, 42, CLAY)
    for x in (16, 42):
        for y in range(43, G + 1):
            L.set(x, y, CLAY).set(x + 1, y, RUST)
    L.line(18, 50, 41, 50, RUST)                                 # stretcher
    put(L)
    L = s.canvas()
    for x in range(17, 25):                                      # bread loaf
        for y in range(36, 40):
            if ((x - 20.5) / 4) ** 2 + ((y - 39.5) / 3.8) ** 2 <= 1:
                L.set(x, y, PEACH if x + y < 56 else CLAY)
    L.set(19, 37, CREAM).set(21, 37, RUST).set(23, 38, RUST)
    L.polygon([(27, 39), (33, 39), (33, 36)], CREAM)             # cheese wedge
    L.line(32, 37, 33, 39, WOOD_L)
    L.set(30, 38, WOOD_L)
    L.rect(35, 37, 5, 2, CLAY)                                   # bowl
    L.line(35, 37, 39, 37, PEACH)
    L.line(36, 39, 38, 39, RUST)
    L.rect(41, 33, 4, 7, CLAY)                                   # jug
    L.line(41, 33, 41, 39, PEACH)
    L.set(44, 35, RUST).set(44, 36, RUST)
    L.line(42, 32, 43, 32, CLAY)
    L.set(45, 35, CLAY).set(45, 36, CLAY)
    put(L)

    # ---------------------------------------------------------------- tripod, pot, vapor, fire
    FX = 62
    L = s.canvas()
    L.line(FX, 2, 49, G, CLAY)
    L.line(FX + 1, 2, 50, G, RUST)
    L.line(FX + 1, 2, 76, G, RUST)
    L.set(FX - 1, 1, RUST).set(FX + 2, 1, RUST).set(FX, 3, WOOD_L)   # lashing at the top
    put(L)
    L = s.canvas()
    for y in range(4, 27):                                        # chain
        L.set(FX, y, IRON if y % 2 else IRON_D)
    put(L)
    L = s.canvas()
    for y in range(27, 39):
        for x in range(53, 72):
            d = ((x - 62) / 8.5) ** 2 + ((y - 30) / 8.5) ** 2
            if d <= 1:
                u = (x - 62) / 8.5 + (y - 31) / 10
                L.set(x, y, ramp([IRON, IRON, IRON_D, IRON_D], (u + 0.9) / 1.8, x, y))
    L.rect(53, 27, 19, 2, IRON_D)                                 # rim
    L.line(53, 27, 71, 27, IRON)
    L.line(55, 28, 69, 28, CLAY)                                  # stew showing
    L.line(57, 28, 59, 28, PEACH)
    L.set(56, 32, CREAM).set(57, 31, IRON)
    L.line(54, 26, 61, 22, IRON_D)                                # bail handle
    L.line(63, 22, 70, 26, IRON_D)
    put(L)
    L = s.canvas()
    wisps = []
    for (bx, by), (tx, ty), offset in STEAM:
        for k in range(3):                                         # three puffs per column, a third apart
            p = (k / 3 + t / 4 + offset) % 1.0
            px, py = bx + (tx - bx) * p, by + (ty - by) * p
            r = 2.9 - 2.3 * p
            if r < 1.2:                                            # near the top: a lone pale pixel, then gone
                if p < 0.92:
                    wisps.append((round(px), round(py)))
                continue
            for y in range(int(py - r) - 1, int(py + r) + 2):
                for x in range(int(px - r) - 1, int(px + r) + 2):
                    if (x - px) ** 2 + (y - py) ** 2 <= r * r:
                        L.set(x, y, CREAM if x - px + y - py < 1 else PEACH)
    put(L)
    for x, y in wisps:
        c.set(x, y, CREAM)
    L = s.canvas()
    for x0 in range(50, 75, 5):                                   # stone ring
        L.rect(x0, G - 3, 5, 4, IRON)
        L.line(x0, G - 3, x0 + 3, G - 3, CREAM if x0 < 60 else WOOD_L)
        L.line(x0 + 4, G - 3, x0 + 4, G, IRON_D)
        L.line(x0, G, x0 + 4, G, IRON_D)
    put(L)
    L = s.canvas()
    for j, row in enumerate(FLAMES[t]):
        for i, ch in enumerate(row):
            if ch != " ":
                L.set(56 + i, 40 + j, {"#": CLAY, "o": PEACH, "*": CREAM}[ch])
    L.line(54, 47, 71, 50, RUST)                                   # logs
    L.line(54, 50, 71, 47, RUST)
    put(L)
    return c


s.animation("idle", [(frame(t), 150) for t in range(4)], loops=True)
s.save("Assets/Art/Props/Kitchen.aseprite")
