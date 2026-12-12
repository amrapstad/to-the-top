#!/usr/bin/env python3
"""Reads Aseprite art attached to an issue. Standard library only.

  art-info.py --issue N                 report on the art attached to issue N (body and comments)
  art-info.py --report FILE_OR_URL...   report on local files or URLs (.zip or .aseprite)
  art-info.py --fetch URL --member NAME --out PATH
                                        save one .aseprite file (from a .zip, or the URL itself) to PATH
  art-info.py --branch REF [--base REF] report on the art generated on a branch (e.g. origin/art/issue-14):
                                        the .aseprite files under Assets/Art it adds or changes

GitHub doesn't accept .aseprite attachments, so the owner zips them. Zip members are read in
memory and only written where --out says, so names inside the zip never decide a path.
Uses GH_TOKEN (if set) to read the issue and for attachments that need authentication.
"""
import argparse
import io
import json
import os
import re
import struct
import subprocess
import sys
import urllib.error
import urllib.request
import zipfile

MAX_BYTES = 30 * 1024 * 1024
ATTACHMENT = re.compile(
    r"https://github\.com/(?:user-attachments/files/\d+/[^\s)\"'<>]+|[\w.-]+/[\w.-]+/files/\d+/[^\s)\"'<>]+)")
ASEPRITE_EXT = (".aseprite", ".ase")
# Must match AnimationBuilderKit.DefaultPixelsPerUnit, so the units here are the units in the game.
PIXELS_PER_UNIT = 32
LFS_POINTER = b"version https://git-lfs.github.com/spec/"


# ---------------------------------------------------------------- download
class _NoAuthOnRedirect(urllib.request.HTTPRedirectHandler):
    """GitHub redirects attachments to signed storage URLs that reject an extra Authorization header."""

    def redirect_request(self, req, fp, code, msg, headers, newurl):
        new = super().redirect_request(req, fp, code, msg, headers, newurl)
        if new is not None and "github.com" not in newurl.split("/")[2]:
            new.headers.pop("Authorization", None)
            new.unredirected_hdrs.pop("Authorization", None)
        return new


def download(url: str) -> bytes:
    if not url.startswith("http"):
        with open(url, "rb") as fh:
            return fh.read(MAX_BYTES + 1)
    opener = urllib.request.build_opener(_NoAuthOnRedirect)
    attempts = [{}]
    if os.getenv("GH_TOKEN"):
        attempts.append({"Authorization": f"token {os.environ['GH_TOKEN']}"})
    last = None
    for headers in attempts:
        req = urllib.request.Request(url, headers={"User-Agent": "art-info", "Accept": "*/*", **headers})
        try:
            with opener.open(req, timeout=60) as r:
                data = r.read(MAX_BYTES + 1)
            if len(data) > MAX_BYTES:
                raise ValueError(f"{url} is larger than {MAX_BYTES // 2**20} MB")
            return data
        except urllib.error.HTTPError as err:
            last = err
    raise ValueError(f"could not download {url}: {last}")


def aseprite_files(url: str) -> dict:
    """{name: bytes} for every Aseprite file at the URL (a .zip, or a single file)."""
    data = download(url)
    name = url.rsplit("/", 1)[-1]
    if data[:4] == b"PK\x03\x04":
        out = {}
        with zipfile.ZipFile(io.BytesIO(data)) as z:
            for info in z.infolist():
                base = info.filename.replace("\\", "/").rsplit("/", 1)[-1]
                if info.is_dir() or base.startswith(".") or "__MACOSX" in info.filename:
                    continue
                if base.lower().endswith(ASEPRITE_EXT):
                    if info.file_size > MAX_BYTES:
                        raise ValueError(f"{base} in {name} is larger than {MAX_BYTES // 2**20} MB")
                    out[base] = z.read(info)
        return out
    return {name: data} if is_aseprite(data) else {}


# ---------------------------------------------------------------- Aseprite parsing
def units(info: dict) -> str:
    """Size in game units, as AnimationBuilderKit imports the file."""
    return (f"{info['width'] / PIXELS_PER_UNIT:g}x{info['height'] / PIXELS_PER_UNIT:g} units "
            f"at {PIXELS_PER_UNIT} px/unit")


def is_aseprite(data: bytes) -> bool:
    return len(data) >= 128 and struct.unpack_from("<H", data, 4)[0] == 0xA5E0


def read_string(data, pos):
    n = struct.unpack_from("<H", data, pos)[0]
    return data[pos + 2:pos + 2 + n].decode("utf-8", "replace"), pos + 2 + n


def parse(data: bytes) -> dict:
    """Canvas size, frames, layer names and tags (with frame ranges and loop/once)."""
    if not is_aseprite(data):
        raise ValueError("not an Aseprite file")
    _, _, frames, width, height, depth = struct.unpack_from("<IHHHHH", data, 0)
    pos, layers, tags, durations = 128, [], [], []
    for _ in range(frames):
        size, magic, old_chunks, duration = struct.unpack_from("<IHHH", data, pos)
        if magic != 0xF1FA:
            raise ValueError("broken frame header")
        new_chunks = struct.unpack_from("<I", data, pos + 12)[0]
        count = new_chunks or old_chunks
        durations.append(duration)
        cpos = pos + 16
        for _ in range(count):
            csize, ctype = struct.unpack_from("<IH", data, cpos)
            body = cpos + 6
            if ctype == 0x2004:                                      # layer
                flags, ltype = struct.unpack_from("<HH", data, body)
                name, _ = read_string(data, body + 16)
                if ltype != 1:                                       # skip groups
                    layers.append(name)
            elif ctype == 0x2018:                                    # tags
                n = struct.unpack_from("<H", data, body)[0]
                tpos = body + 10
                for _ in range(n):
                    frm, to, direction, repeat = struct.unpack_from("<HHBH", data, tpos)
                    name, tpos = read_string(data, tpos + 17)
                    tags.append({"name": name, "from": frm, "to": to, "frames": to - frm + 1,
                                 "loops": repeat == 0,
                                 "ms": None})
            cpos += csize
        pos += size
    for t in tags:
        t["ms"] = sum(durations[t["from"]:t["to"] + 1])
    return {"width": width, "height": height, "frames": frames, "color_depth": depth,
            "layers": layers, "tags": tags}


# ---------------------------------------------------------------- issue scanning and reports
def issue_urls(number: str, follow_epic: int = 2) -> list:
    """Attachment URLs in the issue's body and comments. For a part of a split idea (body starts
    with <!-- epic: P -->), the art attached to the epic P (and to P's epic) counts too."""
    out = subprocess.run(["gh", "issue", "view", number, "--json", "body,comments"],
                         capture_output=True, text=True, check=True).stdout
    issue = json.loads(out)
    texts = [issue.get("body") or ""] + [c.get("body") or "" for c in issue.get("comments", [])]
    urls = []
    epic = re.search(r"<!--\s*epic:\s*(\d+)\s*-->", issue.get("body") or "")
    if follow_epic and epic:
        urls += issue_urls(epic.group(1), follow_epic=follow_epic - 1)
    for text in texts:
        for url in ATTACHMENT.findall(text):
            url = url.rstrip(".,")
            if url.lower().endswith((".zip",) + ASEPRITE_EXT) and url not in urls:
                urls.append(url)
    return urls


def report(urls: list) -> str:
    lines = ["# Attached art", ""]
    if not urls:
        return "# Attached art\n\nNo .zip or .aseprite attachments on this issue.\n"
    for url in urls:
        lines.append(f"## {url.rsplit('/', 1)[-1]}")
        lines.append(f"URL: {url}")
        try:
            files = aseprite_files(url)
        except (ValueError, zipfile.BadZipFile, OSError) as err:
            lines += [f"ERROR: {err}", ""]
            continue
        if not files:
            lines += ["ERROR: no .aseprite file in it", ""]
            continue
        for name, data in sorted(files.items()):
            try:
                info = parse(data)
            except (ValueError, struct.error) as err:
                lines += [f"- `{name}`: ERROR: {err}"]
                continue
            tags = ", ".join(f"`{t['name']}` ({t['frames']} frames, {t['ms']} ms, {'loops' if t['loops'] else 'once'})"
                             for t in info["tags"]) or "NONE (the whole file becomes one clip)"
            lines.append(f"- `{name}`: {info['width']}x{info['height']} px "
                         f"({units(info)}), "
                         f"{info['frames']} frames, layers {', '.join(info['layers']) or '-'}")
            lines.append(f"  - tags: {tags}")
        lines.append("")
    return "\n".join(lines) + "\n"


def branch_report(ref: str, base: str) -> str:
    """The generated art on an art/issue-N branch: every .aseprite file it adds or changes under Assets/Art."""
    def git(*args):
        return subprocess.run(["git", *args], capture_output=True, check=True).stdout
    name = ref.split("/", 1)[1] if ref.startswith("origin/") else ref
    lines = ["# Generated art", "", f"Branch: {name}", ""]
    try:
        paths = [p for p in git("diff", "--name-only", "--diff-filter=AM", f"{base}...{ref}", "--", "Assets/Art")
                 .decode().split("\n") if p.lower().endswith(ASEPRITE_EXT)]
    except subprocess.CalledProcessError as err:
        return "\n".join(lines + [f"ERROR: cannot read {ref}: {err.stderr.decode().strip()}"]) + "\n"
    if not paths:
        return "\n".join(lines + ["No generated .aseprite files on this branch."]) + "\n"
    for path in paths:
        try:
            data = git("show", f"{ref}:{path}")
            if data.startswith(LFS_POINTER):
                # Art is stored in Git LFS, so git show gives the pointer; smudge fetches the real file.
                data = subprocess.run(["git", "lfs", "smudge", path], input=data,
                                      capture_output=True, check=True).stdout
            info = parse(data)
        except subprocess.CalledProcessError as err:
            lines.append(f"- `{path}`: ERROR: {err.stderr.decode().strip() or err}")
            continue
        except (ValueError, struct.error) as err:
            lines.append(f"- `{path}`: ERROR: {err}")
            continue
        tags = ", ".join(f"`{t['name']}` ({t['frames']} frames, {t['ms']} ms, {'loops' if t['loops'] else 'once'})"
                         for t in info["tags"]) or "none (a still image)"
        lines.append(f"- `{path}`: {info['width']}x{info['height']} px "
                     f"({units(info)}), {info['frames']} frames")
        lines.append(f"  - tags: {tags}")
    return "\n".join(lines) + "\n"


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--issue")
    ap.add_argument("--report", nargs="+")
    ap.add_argument("--fetch")
    ap.add_argument("--member")
    ap.add_argument("--out")
    ap.add_argument("--branch")
    ap.add_argument("--base", default="origin/main")
    a = ap.parse_args()
    if a.fetch:
        if not (a.member and a.out):
            sys.exit("--fetch needs --member and --out")
        if not a.out.startswith("Assets/Art/") or ".." in a.out or not a.out.lower().endswith(ASEPRITE_EXT):
            sys.exit(f"refusing to write {a.out}: art goes under Assets/Art/ as .aseprite")
        files = aseprite_files(a.fetch)
        if a.member not in files:
            sys.exit(f"{a.member} not found at {a.fetch}. Aseprite files there: {', '.join(files) or 'none'}")
        parse(files[a.member])                                       # must be a readable Aseprite file
        os.makedirs(os.path.dirname(a.out), exist_ok=True)
        with open(a.out, "wb") as fh:
            fh.write(files[a.member])
        print(f"saved {a.member} to {a.out}")
    elif a.branch:
        print(branch_report(a.branch, a.base), end="")
    elif a.issue:
        print(report(issue_urls(a.issue)), end="")
    elif a.report:
        print(report(a.report), end="")
    else:
        ap.print_help()


if __name__ == "__main__":
    main()
