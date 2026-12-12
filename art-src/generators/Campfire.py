import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# Campfire (round 4). World style: bark outline, 8 colors plus the outline, light from the
# top-left. The camp's central fire, a still (fire animation is out of scope for this issue): a
# ring of pale-stone rocks shaded to stone and dusk, crossed rust logs, and a tapered three-tongue
# flame glowing cream at the core through peach and clay to a rust rim. Sits on the bottom row.
W, H = 32, 24
s = Sprite(W, H)
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def ramp(colors, t, x, y):
    t = min(max(t, 0.0), 0.9999) * (len(colors) - 1)
    i = int(t)
    return colors[i + 1] if (t - i) * 16 > BAYER[y % 4][x % 4] + 0.5 else colors[i]


c = s.canvas()
# back half of the stone ring
for i in range(7):
    a = math.pi + i * math.pi / 6
    sx, sy = 16 + 12 * math.cos(a), 17 + 4 * math.sin(a)
    st = s.canvas().ellipse(sx, sy, 2.6, 2, "stone")
    st.set(int(sx - 1), int(sy - 1), "pale-stone").set(int(sx), int(sy - 1), "pale-stone")
    st.outline("bark")
    c.paste(st)
# logs crossed in the middle, their ends poking out past the flame
logs = s.canvas()
for dy in range(3):
    logs.line(5, 17 + dy, 15, 13 + dy, "rust")
    logs.line(17, 13 + dy, 27, 17 + dy, "rust")
logs.line(5, 17, 15, 13, "clay").line(17, 13, 27, 17, "clay")      # lit upper edge
logs.rect(5, 17, 1, 3, "sand").rect(27, 17, 1, 3, "sand")          # cut log ends
logs.outline("bark")
c.paste(logs)
# flame: three tapering tongues, hottest (cream) low in the middle, rust at the tips
flame = s.canvas()
flame.polygon([(10, 17), (10, 13), (12, 7), (14, 11), (16, 0), (18, 10), (21, 5), (22, 12), (22, 17)], "clay")
for y in range(H):
    for x in range(W):
        if flame.opaque(x, y):
            d = math.hypot((x - 16) / 4.5, (y - 15) / 8)
            flame.set(x, y, ramp(["cream", "cream", "peach", "peach", "clay", "rust"], d * 0.8, x, y))
c.paste(flame)
c.outline("bark")
# front half of the ring, over the logs and flame base
for i in range(1, 6):
    a = i * math.pi / 6
    sx, sy = 16 + 13 * math.cos(a), 19 + 3 * math.sin(a)
    st = s.canvas().ellipse(sx, sy, 2.6, 1.8, "stone")
    st.set(int(sx - 1), int(sy - 1), "pale-stone").set(int(sx), int(sy - 1), "pale-stone")
    st.edge("dusk", dx=1, dy=1)
    st.outline("bark")
    c.paste(st)
s.still(c)
s.save("Assets/Art/Props/Campfire.aseprite")
