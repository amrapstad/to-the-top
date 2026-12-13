# Particles and effects guide

Read this before you add or change an effect. The values were tested in the cave camp (BaseCamp,
#50, #65). Sorting slots come from `layering.md`.

## 1. Built-in only

- Effects are Unity particle systems built in code. Looping atmosphere uses
  `AtmosphereKit.NewParticles` and its helpers (`Box`, `ConeUp`, `Velocity`, `Wander`,
  `FadeInOut`, `Grow`, `RandomFlip`) in a scene builder. One-shot bursts in play use
  `AnimationBuilderKit.BuildBurstEffectIfMissing` (a prefab).
- Use the existing effect sprites in `Assets/Art/Effects`, loaded with
  `ImportStaticSprite(path, SpriteAlignment.Center)`:

  | Sprite | Size | Use |
  |---|---|---|
  | `FxPixel` | 1x1 px | sparks, dust, spores, drips, splashes |
  | `FxSoft` | 4x4 px soft dot | embers, wisps, ground shadows |
  | `FxSmoke` | 12x12 px puff | fire smoke, smoke bands |
  | `FxMist` | 48x16 px wisp | low ground mist |
  | `FxGlow` | 64x64 px dithered disc | glow sprites behind a light (a SpriteRenderer, not particles) |

- A new effect sprite only comes from the art stage (a Generate row in the spec, `effects` style).
  Never draw textures in code.

## 2. Crisp pixels

- **Never rotate pixel sprites** (`startRotation` stays 0, no rotation over lifetime). For variety,
  use `AtmosphereKit.RandomFlip(ps)`, which mirrors half the particles.
- **Sizes in whole pixels:** `startSize` is a multiple of `AtmosphereKit.Pixel`, and of the
  sprite's own size where you can (FxSoft: 4 or 8 px). Soft, blurry sprites (`FxSmoke`, `FxMist`)
  may have any size and may `Grow`, because they have no hard pixel edges to break.
  `FxPixel` and `FxGlow` never grow.
- **World simulation space** (`NewParticles` sets it). Particles stay where they were born when
  the emitter moves.
- Billboard render mode, one sprite per system (the texture sheet holds the sprite).

## 3. Colour and bloom

- Bloom threshold is 0.85 (`AddPostProcessing`). A colour channel above that glows, and a very
  high one washes out to white.
- **Keep HDR values at or below `AtmosphereKit.MaxHueHdr` (1.4)** for anything whose hue must
  read: wisps, spores, glows, water. The hue then survives the bloom.
- **Exception:** white-hot fire may go higher. Embers use (3, 1.9, 0.8) and sparks use
  (4, 3, 1.4). Don't use these values for anything else.
- Take hues from the palette (`art-src/style.json`). Use the `effects` colours for glowing
  things and the cave's blues and violets for smoke and fog. Existing colours: teal glow
  (0.3, 0.8, 0.85), violet glow (0.58, 0.42, 0.95), wisps teal (0.25, 1.25, 1.1), violet
  (0.95, 0.5, 1.4), green (0.6, 1.35, 0.4), water (0.84, 1.02, 1.2), smoke (0.62, 0.58, 0.66),
  mist (0.72, 0.72, 0.88). Spores are their glow colour x 1.6, which puts the violet ones at 1.52
  on blue: that's the upper edge, don't go beyond it.
- Fade in and out (`FadeInOut`). Nothing pops in at full opacity.

## 4. Lit or unlit

| Lit (only where 2D lights reach) | Unlit (glows by itself) |
|---|---|
| fog and smoke bands, fire smoke, mist, dust | wisps, spores, embers, sparks, drips and splashes, glow sprites |

The test: does it give off light? Then it's unlit. Does it only catch light? Then it's lit.

## 5. Density budgets

The screen is 20 x 11.25 units. Stay inside these budgets. If an effect needs more, the spec says
so and why.

| Kind | Rate | Most alive | Peak opacity | Lifetime | Size |
|---|---|---|---|---|---|
| Smoke band (per 24 units of width) | 3.6 / s | 54 | 0.2-0.25 | 12-18 s | 1.0-1.9 units, grows 1.5x |
| Low ground mist (22 x 1.2 band) | 0.9 / s | 24 | 0.3 | 14-20 s | 3-5 units |
| Fire smoke (per fire) | 2.5 / s | 30 | 0.6 | 4.5-6.5 s | 0.35-0.55, grows 0.6-2.2x |
| Dust motes (15 x 4 box) | 5 / s | 80 | 0.9 | 8-13 s | 1 px |
| Wisps, whole screen | about max / 7 per s | about 30 (back 28 + sides 2 x 5) | 1 (fades) | 5-9 s | 4-8 px |
| Spores (per glow) | 0.6 / s | 12 | 0.9 | 6-10 s | 1 px |
| Embers (per fire) | 10 / s | 60 | 1 (fades) | 1.2-2.6 s | 1-2 px |
| Sparks (per fire) | bursts of 5-10 every 3.7 s | 40 | 1 | 0.4-0.9 s | 1 px |

- Rare colours are about 10 % of a mix (the green wisps).
- **The sum of all `maxParticles` caps in a scene stays under about 600** (WebGL). BaseCamp
  today: 354. With the #65 fog bands and wisps: about 500.
- `maxParticles` is a cap, not a target. Set the rate so the cap is rarely hit
  (rate x average lifetime ≈ max).

## 6. Where effects go

Use the slots from `layering.md`:

| Effect | Slot |
|---|---|
| smoke band veiling deep / middle tier | `DeepSmoke` / `MiddleSmoke` |
| wisps across the back / at the sides | `BackWisps` / `SideWisps` |
| spores, drips, splashes near the cave wall | `CaveGlows` |
| low mist over the floor | `GroundMist` |
| fire smoke, dust in the light | `FrontSmoke` |
| embers, sparks | `Sparks` |
| one-shot bursts in play | `Bursts` |

## 7. Presets: reuse them

`AtmosphereKit` has the tested looks. Call them instead of copying numbers:

- `SmokeBand(parent, name, y, sortingOrder, FxSmoke, tint, peakAlpha, width = 24)`: a lit band
  at the given depth. Use the deep band at `DeepSmoke` with (0.5, 0.55, 0.85) and peak 0.22, and
  the middle band at `MiddleSmoke` with (0.55, 0.6, 0.85) and peak 0.2. The density scales with
  the width.
- `Wisps(parent, name, centre, box, maxParticles, sortingOrder, FxSoft, minPx = 4, maxPx = 8)`:
  unlit magic motes in the `WispColours()` mix (teal 60 %, violet 30 %, green 10 %).
- `AddGroundShadow(renderer, FxSoft, width, alpha)`: grounding for tier and floor objects.
- `RandomFlip(ps)`: variety without rotation.

When you tune a new effect and the owner approves it, add it here as a preset with its numbers in
the summary comment, and a row in the budget table.
