# Implementation notes for #43


## Subtask 1: Update art-src/style.json (PPU, palette, rules, background)

- Subtask 1: rewrote art-src/style.json in place: pixels_per_unit 16->32, added 8 palette shades (deep-dusk, dusk-blue, soft-sky, peach, pale-stone, pine, leaf, fern) keeping all legacy names, world style now allows 8 colors + two shade steps + dithered/banded gradients with more-shaped silhouettes, effects now 8-16 frames / max 16 colors, added styles.background (one layer per sprite, width multiple of 32 px, transparent except sky). WHY: mirrors the approved spec Now/After table; kept all old palette entries so existing generators keep working. check_style exits 0 and JSON parses.

## Subtask 2: Extend check_style() and fix the hard-coded 16 in pixelart.py

- Subtask 2: check_style() now also errors when pixels_per_unit != 32, when the styles.background style is missing, and when required rule phrases are missing (background: "one layer per sprite"/"multiple of 32"; effects: "8 to 16 frames"/"at most 16 colors"; world: "at most 8 colors"). Phrases are matched lowercased in the joined rules text, guarded by isinstance checks so malformed style.json reports errors instead of crashing. WHY: the spec's test-update section requires these checks; phrase matching on joined text is lenient to rewording while still catching deletions.
- Subtask 2: added module-level ppu() (reads pixels_per_unit from style.json via load_style, falls back to 32 on any error) and replaced the two hard-coded `/ 16` divisions in comment() with it, so review-comment sizes show units at the style's PPU. Also fixed the docstring comment "16 px = 1 Unity unit" -> 32. `python3 scripts/pixelart.py style` exits 0.

## Subtask 3: Mirror the new rules in the art docs and pipeline prompts

## Subtask 3: Mirror the new rules in the art docs and pipeline prompts

- Subtask 3: ART-DIRECTION.md now says "Art is drawn at 32 px per unit", world allows 8 colors per sprite (10 per background layer, no outline) with two shade steps + dithered/banded gradients and more-shaped silhouettes, the 8 new palette names are listed with hex, effects state 8-16 frames and at most 16 colors, and a new "## Background layers" section precedes Do/Don't. WHY: the doc is the human-readable mirror of styles; a separate Background layers section (rather than extra world bullets) because background rules differ (no outline, tiling width).
- Subtask 3: art.yml prompt now says "8 colors, 10 per background layer; two shade steps, small gradients" and "8-16 frames, up to 16 colors"; refine.yml says 32 px = 1 unit with the doubled size ranges. Also listed `background` in art-src/README.md's style.json bullet. WHY: kept prose minimal and structure intact so the generator prompt and spec prompt match style.json instead of contradicting it.
- Subtask 3: verified `python3 scripts/pixelart.py style` exits 0, `grep -rn '4-5 colors\|16 px = 1' art-src .github/workflows` is empty, and both workflow YAMLs still parse. Left README.md (root) and CLAUDE.md untouched: not in this subtask's file list.

## Subtask 4: Set AnimationBuilderKit default pixels per unit to 32
- Subtask 4: AnimationBuilderKit.DefaultPixelsPerUnit changed 16 -> 32. WHY: matches style.json pixels_per_unit 32; PlaceholderSprite already derives its size from this constant (`const int size = DefaultPixelsPerUnit`), so the placeholder PNG stays a 1-unit square at 32x32 px with no code change.
- Subtask 4: updated three comments mentioning 16 (DefaultPixelsPerUnit has no doc comment; PlaceholderSprite doc says "32x32 square"; BurstSpec.Size doc now "At 32 pixels per unit, 0.125 is a 4-pixel square"). Left the BurstSpec default Size=0.125 as-is: the subtask scope was PPU only, and halving it would silently change existing builder callers.
