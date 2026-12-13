# Implementation notes for #52


## Subtask 1: Add lantern constants to CampLayout

- Added `FireRadius = 1.0f`, `LanternY = -2.3f`, `LanternLeftX = -2.2f`, `LanternRightX = 2.2f`,
  `LanternRadius = 0.5f` to `Game.Core.CampLayout` next to FireX/FireY, exactly the spec's values.
  WHY: step 2's ForestLayout rejection sampling needs the fire and lantern exclusion zones without
  depending on the Unity builder; keeping them as Core constants is the shared source of truth.
- Added 3 tests to the existing CampLayoutTests (lanterns on patch, mirrored, radii). WHY: AC4's
  "no tree overlaps a lantern" needs the lantern feet position to actually be ground, so it is pinned.
- No toolchain in this environment (no dotnet/mcs), so nothing was compiled or run here; Unity runs the
  tests. Lantern values are inside the patch (x -7.5..7.5, y -5.5..-1.5) by inspection.

## Subtask 2: ForestLayout: seeded tree placements

- Added `TreePlacement` (readonly struct, auto-properties set in the ctor) and `ForestLayout.Generate`
  with the spec's constants, `DetailAt(y)` (clamp written as Math.Min/Math.Max; Unity's C# may lack
  Math.Clamp for floats), public `IsClear(x, y)` and 11 EditMode tests.
- Trees only reject against the camp's exclusion zones (`IsClear`); they may overlap each other, which
  AC4 does not forbid and which reads fine in a dense forest. WHY: a per-tree occupancy grid would have
  been extra state and more failure modes for a look the spec leaves open; tune after the playtest.
- Variants come from `band = i % 3` and `(i / 3) % 2` exactly as the plan says, so all 6 variants appear
  with count 60 for every seed; Detail is a function of Y only, so AC3's non-increasing rule holds by
  construction rather than by sorting in the generator.
- The exclusion geometry is duplicated on purpose in `ForestLayoutTests` (independent helpers) so the
  tests do not just re-run `IsClear`; a bug in the production geometry cannot hide behind itself.
- No C# compiler in this environment, so nothing was compiled here; Unity runs the tests.

## Subtask 3: BaseCampBuilder: plant the forest
(Builder subtask: done by Claude Code directly.)

- Subtask 3: BaseCampBuilder.BuildForest places ForestLayout.Generate(7, 40) trees as bottom-pivot sprites (order PropOrder, tint Lerp(ForestDark, white, Detail), shadow caster after the SpriteRenderer) under Ground/Forest. Lanterns now read CampLayout constants so builder and layout cannot drift. No colliders, so hover/click are untouched.
