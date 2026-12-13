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
