# Art direction

The world art is calm, cozy, muted and warm, so the game feels safe and settled. Effects are
vibrant, saturated and glowing, so they pop against the dim world and read instantly.

## Which style?

| Style | Used for |
|---|---|
| `world` | characters, enemies, props, UI, tiles |
| `effects` | ability effects, pickups' glow, environment atmosphere (fireflies, magic, weather) |

## World style

- Muted, warm, lowish-saturation colors only; no pure black, no neon.
- At most 4-5 colors per sprite, plus the outline.
- Every sprite gets a 1 px outline in `bark` (a dark warm tone, never black, never `night`).
- Simple shapes and soft shading: one shade step, light from the top-left.
- Palette: `cream #e8d8b0`, `sand #d4b483`, `clay #b86f50`, `rust #8c4a3a`,
  `moss #7a8f4e`, `sage #a3a57a`, `stone #8a8070`, `dusk #5b5470`, `bark #3a2a2e`.

## Effects style

- Saturated bright colors; keep effects brighter than any world color so they stay readable
  against the dim world.
- No outline, ever.
- More frames than world sprites: at least 4 for loops, with glow and sparkle details
  (a bright `glow-white` core, a softer ring).
- Palette: `magenta #ff2fa0`, `electric-cyan #19f0ff`, `sun #ffe81a`, `neon-lime #9dff1a`,
  `violet #9b3dff`, `hot-orange #ff6a00`, `glow-white #ffffff`, `night #1a1c2c`.

## Do / Don't

- Do: a slime drawn in `moss` + `sage` with a 1 px `bark` outline.
- Do: a sparkle in `electric-cyan` with a `glow-white` core.
- Do: fireflies as `neon-lime` glow with no outline.
- Don't: use a black (`night`) outline on a world sprite.
- Don't: use `neon-lime` inside a world sprite.
- Don't: outline a spark, glow or other effects sprite.

## Checking

After editing `art-src/style.json`, run `python3 scripts/pixelart.py style` to verify it.