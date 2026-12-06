# art-src

Sources for **generated** art (the art stage, see the main README's "Generated art").

- `style.json`: the palette (named colors) and style rules every generated asset follows. Edit it
  freely; assets generated afterwards follow it.
- `generators/<Name>.py`: one script per generated asset. It draws every pixel with
  `scripts/pixelart.py` and writes `Assets/Art/<Category>/<Name>.aseprite` plus previews in
  `previews/<Name>/`. Rerun it from the project folder: `python3 art-src/generators/<Name>.py`.
- `issue-N.json`: the assets issue N generated (path, size, tags), checked with
  `python3 scripts/pixelart.py check art-src/issue-N.json`.
- `previews/`: only on the `art/issue-N` branches, for the review comments.

If you repaint a generated asset in Aseprite, don't rerun its generator: it would overwrite your edits.
