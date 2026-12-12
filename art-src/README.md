# art-src

Sources for **generated** art (the art stage, see the main README's "Generated art").

- `style.json`: the palette (named colors), the shared style rules, and `styles` (`world`,
  `effects` and `background`), each with its own palette and rules. Edit it freely; assets
  generated afterwards follow it. Check it with `python3 scripts/pixelart.py style`.
- `ART-DIRECTION.md`: the one-page art direction (the styles, do/don't examples). Read it before
  drawing; it is the human-readable version of `styles`.
- `generators/<Name>.py`: one script per generated asset. It draws every pixel with
  `scripts/pixelart.py` and writes `Assets/Art/<Category>/<Name>.aseprite` plus previews in
  `previews/<Name>/`. Rerun it from the project folder: `python3 art-src/generators/<Name>.py`.
- `issue-N.json`: the assets issue N generated (path, size, tags), checked with
  `python3 scripts/pixelart.py check art-src/issue-N.json`.
- `previews/`: only on the `art/issue-N` branches, for the review comments.

If you repaint a generated asset in Aseprite, don't rerun its generator: it would overwrite your edits.
