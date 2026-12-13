#!/usr/bin/env python3
"""Pixel art toolkit for generated game art. Standard library only.

Claude can't paint, so generated art is code: one generator script per asset
(art-src/generators/<Name>.py) places every pixel with this library and saves a tagged
.aseprite file that Unity's Aseprite importer turns into animation clips, plus previews
(art-src/previews/<Name>/) that Claude looks at to improve the script and the owner reviews.

A generator script:

    import pathlib, sys
    sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))
    from pixelart import Sprite

    s = Sprite(16, 24)                          # canvas in pixels; 32 px = 1 Unity unit
    def body(squash=0, lift=0):
        c = s.canvas()                          # empty frame; colors are art-src/style.json names
        c.ellipse(7.5, 23 - lift - (8 - squash) / 2, 6 + squash / 2, (8 - squash) / 2, "green")
        c.edge("teal", dx=1, dy=1)              # shade the bottom-right edge
        c.outline("night")                      # 1 px outline around everything drawn
        return c
    s.animation("idle", [(body(), 300), (body(1), 300)], loops=True)
    s.animation("hop", [(body(3), 80), (body(0, 4), 120), (body(2), 100)], loops=False)
    s.save("Assets/Art/Enemies/Slime.aseprite")  # writes the .aseprite file and the previews

Single images (logo, UI frame, background, prop) use s.still(canvas) instead of animations.
Coordinates: x right, y down, (0, 0) is the top-left pixel, like Aseprite.

Command line:
    pixelart.py check MANIFEST                  rerun every generator in the manifest and check its
                                                file against the manifest (size, tags, frames, palette)
    pixelart.py style                            check art-src/style.json (hex colors, style color names resolve)
    pixelart.py comment MANIFEST --repo OWNER/REPO --ref SHA [--round N]
                                                print the owner's review comment (markdown)
    pixelart.py preview FILE.aseprite           render previews for a file this tool wrote
"""
import argparse
import json
import math
import os
import re
import struct
import subprocess
import sys
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
STYLE_FILE = ROOT / "art-src" / "style.json"
PREVIEW_DIR = ROOT / "art-src" / "previews"
CLEAR = (0, 0, 0, 0)
PREVIEW_BACKGROUND = (160, 168, 184)
PREVIEW_MAX = 192          # previews are scaled up to about this many screen pixels


# ---------------------------------------------------------------- colors and style
def load_style() -> dict:
    if STYLE_FILE.exists():
        return json.loads(STYLE_FILE.read_text())
    return {"palette": {}}


def parse_hex(text: str) -> tuple:
    h = text.lstrip("#")
    if len(h) not in (6, 8) or any(ch not in "0123456789abcdefABCDEF" for ch in h):
        raise ValueError(f"not a color: {text!r} (use a palette name, '#rrggbb' or '#rrggbbaa')")
    r, g, b = (int(h[i:i + 2], 16) for i in (0, 2, 4))
    a = int(h[6:8], 16) if len(h) == 8 else 255
    return (r, g, b, a)


class Palette:
    def __init__(self, style: dict):
        self.named = {name: parse_hex(value) for name, value in style.get("palette", {}).items()}

    def __call__(self, color) -> tuple:
        if color is None:
            return CLEAR
        if isinstance(color, tuple):
            if len(color) == 3:
                return color + (255,)
            if len(color) == 4:
                return color
        if isinstance(color, str):
            if color in self.named:
                return self.named[color]
            if color.startswith("#"):
                return parse_hex(color)
            raise ValueError(f"unknown color {color!r}. Palette names: {', '.join(self.named)}")
        raise ValueError(f"not a color: {color!r}")

    def shade(self, color, amount: float) -> tuple:
        """Lighter (amount > 0) or darker (amount < 0) version of a color, e.g. -0.3 for a shadow."""
        r, g, b, a = self(color)
        if amount >= 0:
            return tuple(round(v + (255 - v) * amount) for v in (r, g, b)) + (a,)
        return tuple(round(v * (1 + amount)) for v in (r, g, b)) + (a,)


# ---------------------------------------------------------------- one frame
class Canvas:
    """One frame of pixels. Every drawing method returns the canvas, so calls can be chained."""

    def __init__(self, width: int, height: int, palette: Palette):
        self.width, self.height, self.palette = width, height, palette
        self.pixels = [[CLEAR] * width for _ in range(height)]

    # -- basics
    def copy(self) -> "Canvas":
        c = Canvas(self.width, self.height, self.palette)
        c.pixels = [row[:] for row in self.pixels]
        return c

    def inside(self, x, y) -> bool:
        return 0 <= x < self.width and 0 <= y < self.height

    def get(self, x, y) -> tuple:
        return self.pixels[y][x] if self.inside(x, y) else CLEAR

    def opaque(self, x, y) -> bool:
        return self.get(x, y)[3] > 0

    def set(self, x, y, color) -> "Canvas":
        x, y = int(round(x)), int(round(y))
        if self.inside(x, y):
            self.pixels[y][x] = self.palette(color)
        return self

    def clear(self, x, y) -> "Canvas":
        return self.set(x, y, None)

    # -- shapes
    def rect(self, x, y, w, h, color, fill=True) -> "Canvas":
        for yy in range(int(y), int(y + h)):
            for xx in range(int(x), int(x + w)):
                if fill or yy in (int(y), int(y + h) - 1) or xx in (int(x), int(x + w) - 1):
                    self.set(xx, yy, color)
        return self

    def line(self, x0, y0, x1, y1, color) -> "Canvas":
        x0, y0, x1, y1 = (int(round(v)) for v in (x0, y0, x1, y1))
        dx, dy = abs(x1 - x0), -abs(y1 - y0)
        sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
        err = dx + dy
        while True:
            self.set(x0, y0, color)
            if x0 == x1 and y0 == y1:
                return self
            e2 = 2 * err
            if e2 >= dy:
                err += dy
                x0 += sx
            if e2 <= dx:
                err += dx
                y0 += sy

    def ellipse(self, cx, cy, rx, ry, color, fill=True) -> "Canvas":
        """Pixels whose centers lie inside the ellipse. Centers may be fractional (7.5 = between columns 7 and 8)."""
        rx, ry = max(rx, 0.5), max(ry, 0.5)
        inside = [[((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0 for x in range(self.width)]
                  for y in range(self.height)]
        for y in range(self.height):
            for x in range(self.width):
                if not inside[y][x]:
                    continue
                edge = any(not (0 <= x + ox < self.width and 0 <= y + oy < self.height) or not inside[y + oy][x + ox]
                           for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                if fill or edge:
                    self.set(x, y, color)
        return self

    def circle(self, cx, cy, r, color, fill=True) -> "Canvas":
        return self.ellipse(cx, cy, r, r, color, fill)

    def polygon(self, points, color) -> "Canvas":
        """Filled polygon through [(x, y), ...] (pixel centers inside the shape)."""
        for y in range(self.height):
            for x in range(self.width):
                if _point_in_polygon(x, y, points):
                    self.set(x, y, color)
        for (x0, y0), (x1, y1) in zip(points, points[1:] + points[:1]):
            self.line(x0, y0, x1, y1, color)
        return self

    def flood(self, x, y, color) -> "Canvas":
        """Paint bucket: recolors the connected area of the same color as (x, y)."""
        if not self.inside(x, y):
            return self
        target, new = self.get(x, y), self.palette(color)
        if target == new:
            return self
        stack = [(x, y)]
        while stack:
            px, py = stack.pop()
            if self.inside(px, py) and self.pixels[py][px] == target:
                self.pixels[py][px] = new
                stack += [(px + 1, py), (px - 1, py), (px, py + 1), (px, py - 1)]
        return self

    # -- whole-frame effects
    def outline(self, color, diagonal=False) -> "Canvas":
        """Draws `color` on every empty pixel next to a drawn one: the classic 1 px sprite outline."""
        c = self.palette(color)
        around = [(1, 0), (-1, 0), (0, 1), (0, -1)] + ([(1, 1), (1, -1), (-1, 1), (-1, -1)] if diagonal else [])
        marks = [(x, y) for y in range(self.height) for x in range(self.width)
                 if not self.opaque(x, y) and any(self.opaque(x + ox, y + oy) for ox, oy in around)]
        for x, y in marks:
            self.pixels[y][x] = c
        return self

    def edge(self, color, dx=1, dy=1, only=None) -> "Canvas":
        """Recolors drawn pixels whose neighbor at (x+dx, y+dy) is empty: shading on the side facing away
        from the light (dx=1, dy=1 for light from the top-left) or a highlight (dx=-1, dy=-1).
        `only` limits it to pixels of that color."""
        c = self.palette(color)
        limit = self.palette(only) if only is not None else None
        marks = [(x, y) for y in range(self.height) for x in range(self.width)
                 if self.opaque(x, y) and not self.opaque(x + dx, y + dy)
                 and (limit is None or self.pixels[y][x] == limit)]
        for x, y in marks:
            self.pixels[y][x] = c
        return self

    def replace(self, old, new) -> "Canvas":
        o, n = self.palette(old), self.palette(new)
        self.pixels = [[n if p == o else p for p in row] for row in self.pixels]
        return self

    def shifted(self, dx=0, dy=0) -> "Canvas":
        """A copy moved by (dx, dy); pixels pushed off the edge are lost."""
        c = Canvas(self.width, self.height, self.palette)
        for y in range(self.height):
            for x in range(self.width):
                if self.inside(x - dx, y - dy):
                    c.pixels[y][x] = self.pixels[y - dy][x - dx]
        return c

    def flipped(self) -> "Canvas":
        """A horizontally mirrored copy (the sprite facing the other way)."""
        c = self.copy()
        c.pixels = [row[::-1] for row in c.pixels]
        return c

    def mirror(self) -> "Canvas":
        """Copies the left half onto the right half, mirrored: draw half of a symmetric sprite."""
        for row in self.pixels:
            for x in range(self.width // 2):
                row[self.width - 1 - x] = row[x]
        return self

    def paste(self, other: "Canvas", dx=0, dy=0) -> "Canvas":
        """Draws the drawn pixels of `other` on top of this canvas, moved by (dx, dy)."""
        for y in range(other.height):
            for x in range(other.width):
                p = other.pixels[y][x]
                if p[3] > 0 and self.inside(x + dx, y + dy):
                    self.pixels[y + dy][x + dx] = p
        return self

    def is_empty(self) -> bool:
        return not any(p[3] > 0 for row in self.pixels for p in row)


def _point_in_polygon(x, y, points) -> bool:
    inside = False
    for (x0, y0), (x1, y1) in zip(points, points[1:] + points[:1]):
        if (y0 > y) != (y1 > y) and x < (x1 - x0) * (y - y0) / (y1 - y0) + x0:
            inside = not inside
    return inside


# ---------------------------------------------------------------- a sprite with animations
class Sprite:
    def __init__(self, width: int, height: int, style: dict | None = None):
        if not (1 <= width <= 512 and 1 <= height <= 512):
            raise ValueError("sprite size must be 1-512 px per side")
        self.width, self.height = width, height
        self.style = style if style is not None else load_style()
        self.palette = Palette(self.style)
        self.frames = []        # [(Canvas, ms)]
        self.tags = []          # [(name, first, last, loops)]
        self.is_still = False

    def canvas(self) -> Canvas:
        return Canvas(self.width, self.height, self.palette)

    def animation(self, tag: str, frames, loops: bool = True) -> "Sprite":
        """Adds frames under one Aseprite tag (= one Unity animation clip named `tag`).
        frames: [(canvas, milliseconds), ...] or [canvas, ...] (100 ms each).
        loops=True repeats forever (idle, walk); False plays once (hop, hurt, die)."""
        if self.is_still:
            raise ValueError("a still sprite has no animations")
        if not tag or any(t[0] == tag for t in self.tags):
            raise ValueError(f"tag names must be unique and non-empty: {tag!r}")
        frames = [f if isinstance(f, tuple) else (f, 100) for f in frames]
        if not frames:
            raise ValueError(f"animation {tag!r} has no frames")
        first = len(self.frames)
        for canvas, ms in frames:
            if (canvas.width, canvas.height) != (self.width, self.height):
                raise ValueError(f"frame size {canvas.width}x{canvas.height} != sprite size {self.width}x{self.height}")
            self.frames.append((canvas.copy(), max(10, min(int(ms), 65535))))
        self.tags.append((tag, first, len(self.frames) - 1, loops))
        return self

    def still(self, canvas: Canvas) -> "Sprite":
        """A single image without animations (logo, UI frame, background, prop)."""
        if self.frames:
            raise ValueError("still() is for a sprite with exactly one frame and no animations")
        self.frames.append((canvas.copy(), 100))
        self.is_still = True
        return self

    def save(self, path: str, previews: bool = True) -> Path:
        """Writes the .aseprite file (under Assets/Art/) and, by default, the previews."""
        rel = Path(path)
        if rel.is_absolute() or ".." in rel.parts or rel.parts[:2] != ("Assets", "Art") or rel.suffix != ".aseprite":
            raise ValueError(f"art goes under Assets/Art/ as .aseprite, not {path}")
        if not self.frames:
            raise ValueError("nothing to save: add an animation or a still")
        out = ROOT / rel
        out.parent.mkdir(parents=True, exist_ok=True)
        out.write_bytes(write_aseprite(self.width, self.height, self.frames, self.tags))
        print(f"wrote {rel}: {self.width}x{self.height} px, {len(self.frames)} frames, "
              f"tags {[t[0] for t in self.tags] or 'none (still)'}")
        if previews:
            folder = render_previews(rel.stem, self.width, self.height, self.frames, self.tags)
            print(f"previews in {folder.relative_to(ROOT)}/ (sheet.png: one row per tag, in order)")
        return out


# ---------------------------------------------------------------- .aseprite writing and reading
# File format: https://github.com/aseprite/aseprite/blob/main/docs/ase-file-specs.md
# RGBA, one layer named "Art", one compressed image cel per frame, tags in the first frame.
def _string(s: str) -> bytes:
    b = s.encode()
    return struct.pack("<H", len(b)) + b


def _chunk(kind: int, data: bytes) -> bytes:
    return struct.pack("<IH", len(data) + 6, kind) + data


def write_aseprite(width, height, frames, tags) -> bytes:
    layer = _chunk(0x2004, struct.pack("<HHHHHHB3x", 3, 0, 0, 0, 0, 0, 255) + _string("Art"))
    palette = _chunk(0x2019, struct.pack("<III8x", 1, 0, 0) + struct.pack("<HBBBB", 0, 0, 0, 0, 0))
    tag_body = struct.pack("<H8x", len(tags))
    for name, first, last, loops in tags:
        tag_body += struct.pack("<HHBH6x3xx", first, last, 0, 0 if loops else 1) + _string(name)
    tag_chunk = _chunk(0x2018, tag_body)
    body = b""
    for i, (canvas, ms) in enumerate(frames):
        raw = b"".join(bytes(p) for row in canvas.pixels for p in row)
        cel = _chunk(0x2005, struct.pack("<HhhBHh5x", 0, 0, 0, 255, 2, 0) + struct.pack("<HH", width, height)
                     + zlib.compress(raw, 9))
        chunks = ([palette, layer] + ([tag_chunk] if tags else []) if i == 0 else []) + [cel]
        data = b"".join(chunks)
        body += struct.pack("<IHHH2xI", len(data) + 16, 0xF1FA, len(chunks), ms, len(chunks)) + data
    header = struct.pack("<IHHHHHIHIIB3xHBBhhHH84x", 128 + len(body), 0xA5E0, len(frames), width, height,
                         32, 1, 100, 0, 0, 0, 1, 1, 1, 0, 0, 16, 16)
    return header + body


def read_aseprite(data: bytes) -> dict:
    """Reads an RGBA Aseprite file: size, frames as pixel grids (all image cels composited in order,
    ignoring blend modes), durations and tags. Good enough for checking and previewing."""
    if len(data) < 128 or struct.unpack_from("<H", data, 4)[0] != 0xA5E0:
        raise ValueError("not an Aseprite file")
    _, _, count, width, height, depth = struct.unpack_from("<IHHHHH", data, 0)
    if depth != 32:
        raise ValueError(f"only RGBA files can be previewed (this one is {depth}-bit)")
    pos, frames, tags = 128, [], []
    cels_by_frame = []
    for _ in range(count):
        size, magic, old_chunks, ms = struct.unpack_from("<IHHH", data, pos)
        if magic != 0xF1FA:
            raise ValueError("broken frame header")
        n = struct.unpack_from("<I", data, pos + 12)[0] or old_chunks
        cpos, grid = pos + 16, [[CLEAR] * width for _ in range(height)]
        cels = []
        for _ in range(n):
            csize, ctype = struct.unpack_from("<IH", data, cpos)
            body = cpos + 6
            if ctype == 0x2005:
                layer, x, y, opacity, ctype2 = struct.unpack_from("<HhhBH", data, body)
                if ctype2 == 2:
                    w, h = struct.unpack_from("<HH", data, body + 16)
                    raw = zlib.decompress(data[body + 20:cpos + csize])
                    cels.append((layer, x, y, w, h, raw))
                elif ctype2 == 0:
                    w, h = struct.unpack_from("<HH", data, body + 16)
                    cels.append((layer, x, y, w, h, data[body + 20:body + 20 + w * h * 4]))
            elif ctype == 0x2018:
                k = struct.unpack_from("<H", data, body)[0]
                tpos = body + 10
                for _ in range(k):
                    first, last, _, repeat = struct.unpack_from("<HHBH", data, tpos)
                    name, tpos = _read_string(data, tpos + 17)
                    tags.append((name, first, last, repeat == 0))
            cpos += csize
        for layer, x, y, w, h, raw in sorted(cels):
            for yy in range(h):
                for xx in range(w):
                    p = tuple(raw[(yy * w + xx) * 4:(yy * w + xx) * 4 + 4])
                    if p[3] > 0 and 0 <= x + xx < width and 0 <= y + yy < height:
                        grid[y + yy][x + xx] = p
        frames.append((grid, ms))
        pos += size
    return {"width": width, "height": height, "frames": frames, "tags": tags}


def _read_string(data, pos):
    n = struct.unpack_from("<H", data, pos)[0]
    return data[pos + 2:pos + 2 + n].decode("utf-8", "replace"), pos + 2 + n


# ---------------------------------------------------------------- previews (PNG and GIF)
def _scale_for(width, height) -> int:
    return max(2, min(12, PREVIEW_MAX // max(width, height)))


def _flatten(p, background=PREVIEW_BACKGROUND) -> tuple:
    a = p[3] / 255
    return tuple(round(p[i] * a + background[i] * (1 - a)) for i in range(3))


def _scaled_rows(pixels, scale):
    for row in pixels:
        line = []
        for p in row:
            line += [_flatten(p)] * scale
        for _ in range(scale):
            yield line


def write_png(path: Path, rows) -> None:
    rows = list(rows)
    h, w = len(rows), len(rows[0])
    raw = b"".join(b"\x00" + bytes(c for p in row for c in p) for row in rows)

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)

    path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0))
                     + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def _lzw(indices, min_size: int) -> bytes:
    clear, end = 1 << min_size, (1 << min_size) + 1
    out, bits, nbits = bytearray(), 0, 0
    size = min_size + 1

    def emit(code):
        nonlocal bits, nbits
        bits |= code << nbits
        nbits += size
        while nbits >= 8:
            out.append(bits & 0xFF)
            bits >>= 8
            nbits -= 8

    def reset():
        return {bytes([i]): i for i in range(clear)}, end + 1, min_size + 1

    table, nxt, size = reset()
    emit(clear)
    word = b""
    for i in indices:
        grown = word + bytes([i])
        if grown in table:
            word = grown
            continue
        emit(table[word])
        if nxt < 4095:
            table[grown] = nxt
            nxt += 1
            if nxt > (1 << size) and size < 12:
                size += 1
        else:
            emit(clear)
            table, nxt, size = reset()
        word = bytes([i])
    if word:
        emit(table[word])
    emit(end)
    if nbits:
        out.append(bits & 0xFF)
    return bytes(out)


def write_gif(path: Path, frames, width, height) -> None:
    """frames: [(rows of RGB tuples, delay in ms)]. Loops forever."""
    colors = sorted({p for rows, _ in frames for row in rows for p in row})
    if len(colors) > 256:          # never happens with palette art, but stay valid
        def q(p):
            return tuple(min(255, round(v / 51) * 51) for v in p)
        frames = [([[q(p) for p in row] for row in rows], ms) for rows, ms in frames]
        colors = sorted({p for rows, _ in frames for row in rows for p in row})
    bits = max(1, math.ceil(math.log2(max(2, len(colors)))))
    index = {c: i for i, c in enumerate(colors)}
    table = b"".join(bytes(c) for c in colors) + b"\x00" * (3 * ((1 << bits) - len(colors)))
    out = bytearray(b"GIF89a" + struct.pack("<HHBBB", width, height, 0xF0 | (bits - 1), 0, 0) + table)
    out += b"\x21\xFF\x0BNETSCAPE2.0\x03\x01\x00\x00\x00"
    min_size = max(2, bits)
    for rows, ms in frames:
        out += b"\x21\xF9\x04\x00" + struct.pack("<H", max(2, round(ms / 10))) + b"\x00\x00"
        out += b"\x2C" + struct.pack("<HHHHB", 0, 0, width, height, 0)
        data = _lzw([index[p] for row in rows for p in row], min_size)
        out.append(min_size)
        for i in range(0, len(data), 255):
            block = data[i:i + 255]
            out += bytes([len(block)]) + block
        out += b"\x00"
    out += b"\x3B"
    path.write_bytes(bytes(out))


def render_previews(name: str, width, height, frames, tags) -> Path:
    """art-src/previews/<name>/sheet.png (one row per tag, frames left to right, scaled up) and one
    looping <tag>.gif per tag (a play-once tag holds its last frame for a moment)."""
    folder = PREVIEW_DIR / name
    folder.mkdir(parents=True, exist_ok=True)
    for old in folder.glob("*"):
        old.unlink()
    scale = _scale_for(width, height)
    pixels = [(c.pixels if isinstance(c, Canvas) else c, ms) for c, ms in frames]
    rows_of_tags = [(t[0], list(range(t[1], t[2] + 1)), t[3]) for t in tags] or [("still", [0], True)]
    gap = scale
    fw, fh = width * scale, height * scale
    sheet_w = max(len(f) for _, f, _ in rows_of_tags) * (fw + gap) + gap
    sheet = []
    border = (120, 126, 140)
    for _, idx, _ in rows_of_tags:
        sheet += [[border] * sheet_w for _ in range(gap)]
        scaled = [list(_scaled_rows(pixels[i][0], scale)) for i in idx]
        for y in range(fh):
            line = [border] * gap
            for s in scaled:
                line += s[y] + [border] * gap
            sheet.append(line + [border] * (sheet_w - len(line)))
    sheet += [[border] * sheet_w for _ in range(gap)]
    write_png(folder / "sheet.png", sheet)
    for tag, idx, loops in rows_of_tags:
        if tag == "still":
            write_png(folder / "still.png", list(_scaled_rows(pixels[0][0], scale)))
            continue
        gif_frames = [(list(_scaled_rows(pixels[i][0], scale)), pixels[i][1]) for i in idx]
        if not loops:
            last_rows, last_ms = gif_frames[-1]
            gif_frames[-1] = (last_rows, last_ms + 700)
        write_gif(folder / f"{tag}.gif", gif_frames, fw, fh)
    return folder


# ---------------------------------------------------------------- manifest: check and review comment
def load_manifest(path: str) -> dict:
    manifest = json.loads((ROOT / path).read_text())
    if not isinstance(manifest.get("assets"), list) or not manifest["assets"]:
        raise ValueError(f"{path} has no assets")
    return manifest


def check(manifest_path: str) -> int:
    """Reruns every generator and checks its output. Prints a report; returns the number of errors."""
    errors, warnings = [], []
    try:
        manifest = load_manifest(manifest_path)
    except (OSError, ValueError) as err:
        print(f"ERROR: {err}")
        return 1
    palette = {parse_hex(v) for v in load_style().get("palette", {}).values()}
    for asset in manifest["assets"]:
        name, path, gen = asset.get("name", "?"), asset.get("path", ""), asset.get("generator", "")
        tag = f"{name}:"
        rel = Path(path)
        if rel.parts[:2] != ("Assets", "Art") or rel.suffix != ".aseprite" or ".." in rel.parts:
            errors.append(f"{tag} path {path!r} must be Assets/Art/<Category>/<Name>.aseprite")
            continue
        if rel.stem != name:
            errors.append(f"{tag} name must equal the file name ({rel.stem})")
        g = Path(gen)
        if g.parts[:2] != ("art-src", "generators") or g.suffix != ".py" or ".." in g.parts or not (ROOT / g).exists():
            errors.append(f"{tag} generator {gen!r} must be an existing art-src/generators/<Name>.py")
            continue
        proc = subprocess.run([sys.executable, "-I", str(ROOT / g)], cwd=ROOT, capture_output=True, text=True,
                              timeout=300)
        if proc.returncode != 0:
            errors.append(f"{tag} generator failed:\n{(proc.stderr or proc.stdout).strip()[-1500:]}")
            continue
        if not (ROOT / rel).exists():
            errors.append(f"{tag} the generator did not write {path}")
            continue
        try:
            art = read_aseprite((ROOT / rel).read_bytes())
        except (ValueError, struct.error, zlib.error) as err:
            errors.append(f"{tag} {path} is unreadable: {err}")
            continue
        if (art["width"], art["height"]) != (asset.get("width"), asset.get("height")):
            errors.append(f"{tag} size is {art['width']}x{art['height']}, the brief says "
                          f"{asset.get('width')}x{asset.get('height')}")
        want = [(t["name"], t["frames"], bool(t["loops"])) for t in asset.get("tags", [])]
        have = [(n, last - first + 1, loops) for n, first, last, loops in art["tags"]]
        if want != have:
            fmt = lambda ts: ", ".join(f"{n} ({f} frames, {'loops' if l else 'once'})" for n, f, l in ts) or "none"
            errors.append(f"{tag} tags are [{fmt(have)}], the manifest says [{fmt(want)}]")
        if not want and len(art["frames"]) != 1:
            errors.append(f"{tag} a still image must have exactly 1 frame, it has {len(art['frames'])}")
        for n, first, last, _ in art["tags"]:
            empty = [i - first + 1 for i in range(first, last + 1)
                     if not any(p[3] for row in art["frames"][i][0] for p in row)]
            if len(empty) == last - first + 1:
                errors.append(f"{tag} every frame of '{n}' is empty")
            elif empty:
                warnings.append(f"{tag} '{n}' has empty frame(s) {empty}")
        if not art["tags"] and not any(p[3] for row in art["frames"][0][0] for p in row):
            errors.append(f"{tag} the image is empty")
        used = {p for grid, _ in art["frames"] for row in grid for p in row if p[3] > 0}
        off = {p for p in used if p not in palette}
        if palette and off:
            warnings.append(f"{tag} {len(off)} color(s) outside art-src/style.json: "
                            + ", ".join("#%02x%02x%02x" % p[:3] for p in sorted(off)[:6]))
        if not (PREVIEW_DIR / name / "sheet.png").exists():
            errors.append(f"{tag} no preview (art-src/previews/{name}/sheet.png)")
    print("# Art check\n")
    for e in errors:
        print(f"- ERROR: {e}")
    for w in warnings:
        print(f"- warning: {w}")
    if not errors and not warnings:
        print("All assets match the manifest.")
    return len(errors)


LEGACY_COLORS = ("night", "plum", "red", "orange", "yellow", "lime", "green", "teal", "navy", "blue", "sky",
                 "cyan", "white", "light-grey", "grey", "dark-grey")


def check_style() -> int:
    """Validates art-src/style.json. Prints a report; returns the number of errors."""
    errors = []
    try:
        style = json.loads(STYLE_FILE.read_text())
    except (OSError, ValueError) as err:
        print("# Style check\n")
        print(f"- ERROR: {STYLE_FILE} is unreadable: {err}")
        return 1
    palette = style.get("palette", {})
    if not isinstance(palette, dict):
        errors.append(f"'palette' must be an object of color name to '#rrggbb', got {type(palette).__name__}")
        palette = {}
    for name, value in palette.items():
        if not (isinstance(value, str) and re.fullmatch(r"#[0-9a-fA-F]{6}", value)):
            errors.append(f"palette color {name!r} is not #rrggbb: {value!r}")
    if "pixels_per_unit" not in style:
        errors.append("style.json has no 'pixels_per_unit'")
    elif style.get("pixels_per_unit") != 32:
        errors.append(f"pixels_per_unit must be 32, got {style.get('pixels_per_unit')!r}")
    styles = style.get("styles", {})
    if not isinstance(styles, dict):
        errors.append(f"'styles' must be an object, got {type(styles).__name__}")
        styles = {}
    for wanted in ("world", "effects", "background"):
        if wanted not in styles:
            errors.append(f"style.json has no style {wanted!r}")
    for s, spec in styles.items():
        tag = f"style {s!r}: "
        if not isinstance(spec, dict):
            errors.append(f"{tag}must be an object, got {type(spec).__name__}")
            continue
        about = spec.get("about")
        if not (isinstance(about, str) and about.strip()):
            errors.append(f"{tag}'about' must be a non-empty string")
        for key in ("palette", "rules"):
            value = spec.get(key)
            if not (isinstance(value, list) and value):
                errors.append(f"{tag}'{key}' must be a non-empty list")
        names = spec.get("palette", [])
        if isinstance(names, list):
            for name in names:
                if name not in palette:
                    errors.append(f"style {s!r} uses unknown color {name!r}")

    def rules_text(s: str) -> str:
        spec = styles.get(s)
        if isinstance(spec, dict) and isinstance(spec.get("rules"), list):
            return " ".join(str(r) for r in spec["rules"]).lower()
        return ""

    for s, required in (("background", ["one layer per sprite", "multiple of 32"]),
                        ("effects", ["8 to 16 frames", "at most 16 colors"]),
                        ("world", ["at most 8 colors"])):
        text = rules_text(s)
        for phrase in required:
            if phrase not in text:
                errors.append(f"style {s!r} rule missing: {phrase!r}")

    for name in LEGACY_COLORS:
        if name not in palette:
            errors.append(f"palette lost the legacy color {name!r}")

    # Depth tiers (.agent/guides/layering.md): back to front, tints in 0..1, scales never above 1.
    depth = style.get("depth")
    if depth is not None:
        tiers = depth.get("tiers") if isinstance(depth, dict) else None
        if not (isinstance(tiers, list) and tiers):
            errors.append("'depth.tiers' must be a non-empty list")
            tiers = []
        if isinstance(depth, dict) and depth.get("toward") not in palette:
            errors.append(f"'depth.toward' is not a palette color: {depth.get('toward')!r}")
        last_order = None
        for t in tiers:
            name = t.get("name", "?") if isinstance(t, dict) else "?"
            tint = t.get("tint") if isinstance(t, dict) else None
            scale = t.get("scale") if isinstance(t, dict) else None
            order = t.get("sorting_order") if isinstance(t, dict) else None
            if not (isinstance(tint, list) and len(tint) == 3 and all(isinstance(v, (int, float)) and 0 <= v <= 1 for v in tint)):
                errors.append(f"depth tier {name!r}: 'tint' must be 3 numbers in 0..1")
            if not (isinstance(scale, list) and len(scale) == 2 and all(isinstance(v, (int, float)) and 0 < v <= 1 for v in scale)
                    and scale[0] <= scale[1]):
                errors.append(f"depth tier {name!r}: 'scale' must be [min, max] in 0..1 (never upscale)")
            if not isinstance(order, int):
                errors.append(f"depth tier {name!r}: 'sorting_order' must be an integer")
            elif last_order is not None and order <= last_order:
                errors.append(f"depth tier {name!r}: tiers must go back to front (sorting_order increasing)")
            else:
                last_order = order
    limits = style.get("effect_limits")
    if limits is not None:
        hdr = limits.get("max_hue_hdr") if isinstance(limits, dict) else None
        if not (isinstance(hdr, (int, float)) and 1 <= hdr <= 2):
            errors.append(f"'effect_limits.max_hue_hdr' must be a number in 1..2, got {hdr!r}")
    print("# Style check\n")
    for e in errors:
        print(f"- ERROR: {e}")
    if not errors:
        print("Style is valid.")
    return len(errors)


def ppu() -> int:
    """Pixels per Unity unit from style.json, falling back to 32 on any error."""
    try:
        value = load_style().get("pixels_per_unit", 32)
        return int(value) if isinstance(value, (int, float)) else 32
    except Exception:
        return 32


def comment(manifest_path: str, repo: str, ref: str, round_no: int) -> str:
    manifest = load_manifest(manifest_path)
    raw = f"https://github.com/{repo}/raw/{ref}"
    issue = manifest.get("issue", "?")
    lines = ["<!-- art-review -->", f"## Art for #{issue}, round {round_no}", "",
             "Generated from the art briefs in the spec. Each animation loops here so you can watch it; "
             "the ones marked *once* play a single time in the game.", ""]
    for a in manifest["assets"]:
        name = a["name"]
        tags = a.get("tags", [])
        lines.append(f"### {name}")
        size = f"{a['width']}x{a['height']} px ({a['width'] / ppu():g}x{a['height'] / ppu():g} units)"
        lines.append(f"`{a['path']}` · {size} · generator `{a['generator']}`")
        lines.append("")
        if tags:
            lines.append("| " + " | ".join(f"{t['name']} ({t['frames']} frames, {'loops' if t['loops'] else 'once'})"
                                           for t in tags) + " |")
            lines.append("|" + "---|" * len(tags))
            lines.append("| " + " | ".join(f"<img src=\"{raw}/art-src/previews/{name}/{t['name']}.gif\" "
                                           f"alt=\"{name} {t['name']}\">" for t in tags) + " |")
        else:
            lines.append(f"<img src=\"{raw}/art-src/previews/{name}/still.png\" alt=\"{name}\">")
        lines.append("")
        if tags:
            lines.append(f"<details><summary>All frames</summary>\n\n"
                         f"<img src=\"{raw}/art-src/previews/{name}/sheet.png\" alt=\"{name} frames\">\n\n</details>")
            lines.append("")
        if a.get("notes"):
            lines.append(a["notes"].strip())
            lines.append("")
    lines += ["---", "**Your turn:**",
              "- **Approve:** add the label `art-approved`. Planning starts with this art.",
              "- **Try again:** comment `/art-retry` and what to change. Start with an asset name to redo only "
              "that one, e.g. `/art-retry Slime: rounder body, darker outline, slower idle`.",
              "- **Use your own file for an asset:** attach a zip with an `.aseprite` file of the same name "
              "(e.g. `Slime.aseprite`), then approve. Your file replaces the generated one.",
              "- **Change the spec instead:** comment what to change, then `/refine`."]
    return "\n".join(lines) + "\n"


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    c = sub.add_parser("check")
    c.add_argument("manifest")
    sub.add_parser("style")
    m = sub.add_parser("comment")
    m.add_argument("manifest")
    m.add_argument("--repo", required=True)
    m.add_argument("--ref", required=True)
    m.add_argument("--round", type=int, default=1)
    p = sub.add_parser("preview")
    p.add_argument("file")
    a = ap.parse_args()
    if a.cmd == "check":
        sys.exit(1 if check(a.manifest) else 0)
    elif a.cmd == "style":
        sys.exit(1 if check_style() else 0)
    elif a.cmd == "comment":
        print(comment(a.manifest, a.repo, a.ref, a.round), end="")
    else:
        art = read_aseprite(Path(a.file).read_bytes())
        folder = render_previews(Path(a.file).stem, art["width"], art["height"], art["frames"], art["tags"])
        print(f"previews in {folder}")


if __name__ == "__main__":
    os.chdir(ROOT)
    main()
