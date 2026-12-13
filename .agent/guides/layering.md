# Layering guide

Read this before you place art, a scene object or an effect. Use it so new things line up with
what is already in the game. The numbers come from the cave camp (BaseCamp, #48, #63, #65).
Particles have their own guide: `particles.md`.

## 1. The depth stack

The game has one sorting layer (`Default`). Depth is the **sorting order**, back to front. Every
order is a named constant in `Assets/Scripts/Core/SortingOrders.cs` (`Game.Core.SortingOrders`).
Builders, layouts and kits use those names and never loose numbers. If you need a slot that
doesn't exist, add a constant there and a row here, in the same change.

| Order | Constant | What belongs there | Material |
|---|---|---|---|
| -14 | `Void` | the opaque cave void (`CaveLayer1Void`), nothing else | lit |
| -13 | `DeepTrees` | the deep tier: smallest, darkest objects | lit |
| -12 | `DeepSmoke` | smoke band veiling the deep tier's feet | lit |
| -11 | `FarTrees` | the far tier | lit |
| -10 | `FogLayer` | the cave's misty glow (`CaveLayer2Fog`) | lit |
| -9 | `BackPillars` | far pillars and ceiling (`CaveLayer3BackPillars`) | lit |
| -8 | `MiddleTrees` | the middle tier | lit |
| -7 | `MiddleSmoke` | smoke band over the middle tier's roots | lit |
| -6 | `FrontPillars` | near pillars, ceiling, ledges (`CaveLayer4FrontPillars`) | lit |
| -5 | `BackWisps` | magic wisps in front of the pillars | unlit |
| -4 | `CaveGlows` | cave glow sprites (`FxGlow`), their spores, stalactite drips and splashes | unlit |
| 0 | `Floor` | the ground sprite (`CampCaveFloor`) | lit |
| 1 | `Props` | everything standing on the floor: props, sections, near trees, characters, enemies, pickups. **Y-sorted** by the pivot at the feet | lit |
| 3 | `GroundMist` | low mist drifting over the floor | lit |
| 4 | `FrontSmoke` | fire smoke, dust motes in the light | lit |
| 5 | `SideWisps` | wisps at the screen's sides, in front of props | unlit |
| 6 | `Sparks` | fire embers and sparks | unlit |
| 10 | `Bursts` | one-shot burst effects spawned in play (`BuildBurstEffectIfMissing`) | (kit) |
| UI | | Screen Space Overlay canvas (`SceneBuilderKit.AddCanvas`): always on top, no order needed | |

Inside a `SortingGroup` (a camp section with its hover outline), the children use
`GroupOutline` (0) behind `GroupArt` (1); the group itself sits at `Props`.

**Y-sorting:** `BaseCampBuilder.SortByYAxis` sets Renderer2D to sort along Y. Within one order, a
sprite whose pivot is lower on screen is drawn in front. Floor-tier objects use
`spriteSortPoint = Pivot` with the pivot at the feet. Depth tiers behind the floor get their
depth from the order, so Y-sorting only breaks ties inside a tier.

The other scenes (Login, MainMenu, RunSelect) are UI only. A new world scene uses the same stack
and leaves out the slots it doesn't need.

## 2. Depth looks

Each tier behind the floor is smaller, darker and bluer (multiplied toward the cave's `navy`),
and its feet are veiled. The values are also in `art-src/style.json` under `depth`.

| Tier | Order | Tint (SpriteRenderer.color) | Size vs the floor-tier art | Feet at y (BaseCamp) | Veiled by |
|---|---|---|---|---|---|
| Deep | `DeepTrees` | (0.28, 0.31, 0.52) | 25-43 %, tall ones up to 60 % | -0.05 to 0.25 | `DeepSmoke` band |
| Far | `FarTrees` | (0.40, 0.43, 0.66) | 38-58 %, tall up to 78 % | -0.6 to -0.25 | `FogLayer` art |
| Middle | `MiddleTrees` | (0.60, 0.62, 0.80) | 58-80 %, tall up to 100 % | -1.3 to -1.1 | `MiddleSmoke` band, front pillars, ground shadow 0.35 |
| Floor | `Props` | white (full colour) | 100 % (scale 1) | -5.5 to -1.5 (`CampLayout`) | ground shadow 0.6, `ShadowCaster2D` |

- About 1 in 5 objects in a tier is a "tall" one, so the tops never form a flat row.
- Detail drops with depth: the tint does most of it. Don't draw separate low-detail art for a
  tier unless the spec asks for it.
- Spread a tier evenly across x, with seeded jitter (no gaps, no clumps). Put layout maths in
  Core with an injected seed (see `ForestLayout`).

## 3. Grounding

Something sits on its layer, it doesn't float:

1. **Pivot at the feet.** Import with `AnimationBuilderKit.ImportStaticSprite(path,
   SpriteAlignment.BottomCenter)`. The feet are on the bottom row of the art.
2. **Base drawn into the art:** roots, a rock, moss or a patch of ground under the object, so the
   bottom edge isn't a straight cut.
3. **Ground shadow** where it stands on a visible floor:
   `AtmosphereKit.AddGroundShadow(renderer, FxSoft, width, alpha)`. Use alpha 0.6 on the floor
   tier and 0.35 in the middle tier. The deep and far tiers get none.
4. **Far tiers:** the feet disappear into a smoke band, the fog layer or behind a ledge. Never
   leave a bare base line in mid-air.

## 4. Pixel-perfect sizes

- 32 px per unit (`AtmosphereKit.Pixel` = 1/32). The camera shows 640 x 360 art pixels
  (`orthographicSize` 5.625), at 3x on a 1080p screen.
- **Draw art at the size it is shown on the floor tier**, and show it at scale 1. If something
  must look bigger or smaller on the floor, draw it at that size (art stage). Don't scale it.
- Non-integer scaling is allowed **only for downscaling in the tinted tiers behind the floor**
  (deep, far, middle), where the tint and fog hide the uneven pixels. Never upscale, and never
  scale floor-tier objects. Mirroring (`flipX`) is always fine.
- Positions of floor-tier objects: whole pixels (multiples of 1/32) where you can, so outlines
  don't shimmer.
- Placeholders (`AddPlaceholderVisual`) scale a 1-unit square. That's fine because they get
  replaced by art.

## 5. Lighting

- **Lit** (`Sprite-Lit-Default`, the SpriteRenderer default) for every world object: backdrops,
  tiers, floor, props, smoke, mist and dust.
- **Unlit** (`Sprite-Unlit-Default`) only for things that glow by themselves: glow sprites,
  wisps, spores, embers, sparks and drips. They show on the dark wall and feed the bloom.
- **Lights reach every lit sprite in their radius, whatever its order.** The game has one
  sorting layer, and the Light2D target is all layers. So back tiers get their depth from tint,
  not from the lights. BaseCamp has the global `CaveLight` (0.42, 0.42, 0.72) at 0.34, so the
  cave is never black. The campfire light has intensity 2.3 and radius 8.5, and it reaches the
  middle tier. The lanterns are 1.4 with radius 3.8. The six `CaveGlow` lights are 0.8 with
  radius 3.6.
- **`ShadowCaster2D` only on floor-tier objects** (`AtmosphereKit.AddShadowCaster`): props,
  sections and near trees. Back tiers never cast shadows on the camp. Only the fire and the
  lanterns cast shadows (`AtmosphereKit.CastShadows`).
- A new light is for a visible source (fire, lamp, glow) that has its own sprite or particles.
  Don't add lights just to brighten something. Use the tint or the art for that.
- Post-processing (`AtmosphereKit.AddPostProcessing`): bloom threshold 0.85. Any unlit colour
  above about 0.85 blooms. See `particles.md` for the HDR limits.

## 6. Checklist for a spec or plan

- Every visible element names its slot (constant), material (lit or unlit) and tier tint.
- Floor-tier objects: scale 1, pivot at the feet, ground shadow, `ShadowCaster2D`.
- No new sorting number without a `SortingOrders` constant and a row in this table.
- A builder change to an existing scene needs Tools > Rebuild Scene > `<Name>`.
