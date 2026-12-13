# Art direction

The world art is calm, cozy, muted and warm, so the game feels safe and settled. Effects are
vibrant, saturated and glowing, so they pop against the dim world and read instantly.

Art is drawn at 32 px per unit.

## Which style?

| Style | Used for |
|---|---|
| `world` | characters, enemies, props, UI, tiles |
| `effects` | ability effects, pickups' glow, environment atmosphere (fireflies, magic, weather) |

## World style

- Muted, warm, lowish-saturation colors only; no pure black, no neon.
- At most 8 colors per sprite, plus the outline (background layers: up to 10, no outline).
- Every sprite gets a 1 px outline in `bark` (a dark warm tone, never black, never `night`).
- Two shade steps, light from the top-left; small texture details and small dithered or banded
  gradients (3-4 palette tones) are fine; silhouettes have more shape: varied, tapered, irregular,
  never flat blobs.
- Palette: `cream #e8d8b0`, `sand #d4b483`, `clay #b86f50`, `rust #8c4a3a`,
  `moss #7a8f4e`, `sage #a3a57a`, `stone #8a8070`, `dusk #5b5470`, `bark #3a2a2e`,
  `deep-dusk #3b3550`, `dusk-blue #6e7ba0`, `soft-sky #9fbfd6`, `peach #e8b98f`,
  `pale-stone #b9ae9a`, `pine #3f5f3f`, `leaf #5f8a4a`, `fern #86ad5c`.

## Effects style

- Saturated bright colors; keep effects brighter than any world color so they stay readable
  against the dim world.
- No outline, ever.
- More frames than world sprites: 8 to 16 frames per animation, with glow and sparkle details
  (a bright `glow-white` core, a softer ring).
- At most 16 colors per animation.
- Palette: `magenta #ff2fa0`, `electric-cyan #19f0ff`, `sun #ffe81a`, `neon-lime #9dff1a`,
  `violet #9b3dff`, `hot-orange #ff6a00`, `glow-white #ffffff`, `night #1a1c2c`.

## Background layers

- One layer per sprite: sky, far mountains, near trees, ground — each its own asset.
- Transparent except the sky layer.
- All layers have the same height; the width is a multiple of 32 px so the layer tiles and scrolls.
- At most 10 colors per layer, no outline.
- World palette only, small dithered or banded gradients allowed; always duller than effects.

## Do / Don't

- Do: a slime drawn in `moss` + `sage` with a 1 px `bark` outline.
- Do: a sparkle in `electric-cyan` with a `glow-white` core.
- Do: fireflies as `neon-lime` glow with no outline.
- Don't: use a black (`night`) outline on a world sprite.
- Don't: use `neon-lime` inside a world sprite.
- Don't: outline a spark, glow or other effects sprite.

## Checking

After editing `art-src/style.json`, run `python3 scripts/pixelart.py style` to verify it.
## Depth and grounding

Art is drawn once, at the size it is shown on the floor tier, where the game shows it at scale 1.
The tiers behind the floor (deep, far, middle) show the same art smaller and tinted toward `navy`
(`depth` in `style.json`, `.agent/guides/layering.md`). So:

- Draw at the shown size. If it must look bigger or smaller up front, that's a new asset size,
  not a scale.
- Draw the base into the art: roots, a rock, moss or a bit of ground, with the feet on the bottom
  row. Nothing should end in a straight cut that floats.
- Effect sprites (`Assets/Art/Effects`) stay small and soft. The particle system sizes, tints
  and mirrors them. It never rotates them (`.agent/guides/particles.md`).
