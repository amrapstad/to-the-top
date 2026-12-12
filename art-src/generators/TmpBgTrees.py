import pathlib, sys, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
from pixelart import Sprite

# Temporary sample (delete before release). Background style: a row of pines and round trees in
# three greens (fern light, leaf base, pine shadow) with bark trunks, transparent background, no
# outline. Foliage gets a dithered ramp: fern on the top-left, pine on the bottom-right.
# Every tree is drawn at x, x-W and x+W so the layer tiles seamlessly.
W, H = 384, 192
s = Sprite(W, H)
c = s.canvas()
GROUND = H - 1
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
LIGHT, BASE, DARK, TRUNK = "fern", "leaf", "pine", "bark"


def ramp(colors, t, x, y):
    t = min(max(t, 0.0), 0.9999) * (len(colors) - 1)
    i = int(t)
    return colors[i + 1] if (t - i) * 16 > BAYER[y % 4][x % 4] + 0.5 else colors[i]


def foliage_shade(layer, cx, cy, rx, ry):
    """Recolor every opaque foliage pixel by its direction from (cx, cy): light from the top-left."""
    for y in range(layer.height):
        for x in range(layer.width):
            if layer.get(x, y) == layer.palette(BASE):
                u = ((x - cx) / rx + (y - cy) / ry) * 0.7      # -1 top-left .. +1 bottom-right
                layer.set(x, y, ramp([LIGHT, BASE, BASE, DARK], (u + 0.9) / 1.6, x, y))


def pine(layer, x, h, w, seed=0):
    """A pine: tapered, slightly drooping tiers stacked bottom-up, each with a ragged skirt."""
    for off in (-W, 0, W):
        cx = x + off
        layer.rect(cx - 2, GROUND - 14, 4, 15, TRUNK)
        tiers = 5
        crown_h = h - 10
        step = crown_h / (tiers + 1.0)
        tier_h = int(step * 1.9)
        for t in reversed(range(tiers)):
            ty = GROUND - h + int(t * step)
            half = 2 + (t + 1) * w / (2 * tiers)
            tier = s.canvas()
            for dy in range(tier_h):
                span = half * ((dy + 1) / tier_h) ** 1.4
                for dx in range(-int(span), int(span) + 1):
                    tier.set(cx + dx, ty + dy, BASE)
            # ragged skirt: every other 2-px tuft hangs lower; the tips droop at the sides
            for dx in range(-int(half), int(half) + 1):
                tuft = (dx + seed + t) % 4 < 2
                drop = 1 + tuft * 2 + (abs(dx) > half - 3)
                for k in range(drop):
                    tier.set(cx + dx, ty + tier_h + k, BASE)
            foliage_shade(tier, cx - half * 0.2, ty + tier_h * 0.55, half, tier_h * 0.7)
            # a shadow under each tier where it overlaps the tier below (2 rows, the 2nd dithered)
            for xx in range(int(cx - half) - 1, int(cx + half) + 2):
                low = max((yy for yy in range(ty, ty + tier_h + 4) if tier.opaque(xx, yy)), default=None)
                if low is None:
                    continue
                for k, solid in ((1, True), (2, False)):
                    yy = low + k
                    if layer.opaque(xx, yy) and layer.get(xx, yy) != layer.palette(TRUNK) \
                            and (solid or (xx + yy) % 2):
                        layer.set(xx, yy, DARK)
            layer.paste(tier)
        layer.set(cx, GROUND - h - 1, LIGHT)                        # tip


def round_tree(layer, x, h, r, seed=0):
    """A broadleaf tree: forked trunk, a cloud of leaf clumps with dithered shading."""
    for off in (-W, 0, W):
        cx = x + off
        cy = GROUND - h + r
        layer.rect(cx - 2, cy, 4, GROUND - cy + 1, TRUNK)
        layer.rect(cx - 4, GROUND, 9, 1, TRUNK)                     # root flare
        layer.line(cx - 1, cy + r * 0.6, cx - r * 0.45, cy + r * 0.1, TRUNK)   # forks
        layer.line(cx + 1, cy + r * 0.5, cx + r * 0.5, cy, TRUNK)
        # back to front: low side clumps first, the crown top last
        clumps = [(-r * 0.9, r * 0.15, r * 0.42), (r * 0.95, r * 0.1, r * 0.4),
                  (-r * 0.62, r * 0.32, r * 0.66), (r * 0.62, r * 0.28, r * 0.7), (0, 0, r),
                  (r * 0.35, -r * 0.42, r * 0.58), (-r * 0.3, -r * 0.5, r * 0.62)]
        for i, (dx, dy, rr) in enumerate(clumps):
            clump = s.canvas()
            clump.circle(cx + dx, cy + dy, rr, BASE)
            # bumpy rim: nibble a few pixels so the clump is not a perfect circle
            for a in range(0, 360, 23):
                ax = cx + dx + math.cos(math.radians(a + seed * 17)) * rr
                ay = cy + dy + math.sin(math.radians(a + seed * 17)) * rr
                clump.clear(int(round(ax)), int(round(ay)))
            foliage_shade(clump, cx + dx - rr * 0.15, cy + dy - rr * 0.1, rr, rr)
            layer.paste(clump)
        # leaf flecks: small light dashes on the lit side, dark ones on the shade side
        for i in range(10):
            fx = int(cx - r + (i * 11 + seed * 5) % int(2 * r))
            fy = int(cy - r * 0.7 + (i * 7 + seed * 3) % int(r * 1.5))
            here = layer.get(fx, fy)
            if here == layer.palette(BASE):
                col = LIGHT if fx + fy < cx + cy else DARK
                layer.set(fx, fy, col).set(fx + 1, fy, col)


# the back row: smaller, behind, hazier (lighter and lower contrast) so it reads as farther away
back = s.canvas()
for i, (x, h, w) in enumerate([(16, 88, 28), (80, 104, 32), (172, 80, 24), (240, 112, 36), (316, 92, 28)]):
    pine(back, x, h, w, i)
for i, (x, h, r) in enumerate([(48, 72, 18), (128, 80, 22), (204, 68, 18), (280, 76, 20), (356, 72, 18)]):
    round_tree(back, x, h, r, i)
back.replace(LIGHT, "sage").replace(BASE, "moss").replace(DARK, "leaf").replace(TRUNK, "dusk")
c.paste(back)

front = s.canvas()
for i, (x, h, w) in enumerate([(56, 140, 44), (220, 156, 48), (344, 132, 40)]):
    pine(front, x, h, w, i)
for i, (x, h, r) in enumerate([(132, 116, 30), (292, 108, 26), (10, 92, 22)]):
    round_tree(front, x, h, r, i + 3)
c.paste(front)

# undergrowth strip so trunks meet the ground; ragged top, lit tufts
for x in range(W):
    top = H - 8 + int(2 * math.sin(2 * math.pi * 12 * x / W) + 1.5 * math.sin(2 * math.pi * 31 * x / W))
    for y in range(top, H):
        c.set(x, y, ramp([BASE, DARK, DARK], (y - top) / 6, x, y))
    if x % 3 == 0:
        c.set(x, top - 1, LIGHT if x % 2 else BASE)

s.still(c)
s.save("Assets/Art/Props/TmpBgTrees.aseprite")
