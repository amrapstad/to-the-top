# Implementation notes for #50


## Subtask 1: CampLayout (ground patch)
- Added `Assets/Scripts/Core/CampLayout.cs`: plain C# (no UnityEngine), const patch bounds MinX/MaxX/MinY/MaxY = ±7.5/±3.5 ground units, plus `SectionHalfWidth=1`, `SectionHalfDepth=0.5`.
- Two `Contains` overloads; edges inclusive (spec AC1). The footprint overload just tests the 4 corners with the point overload — rejected an interval version as no clearer; corners make the inclusive-edge rule a single rule.
- `Assets/Tests/EditMode/CampLayoutTests.cs` mirrors the 8 cases from the plan; the four section positions are the plan's exact values, all inside.
- Bounds are an estimate from the spec, not measured from `CampBackground`; the owner tunes the consts after the first playtest (only place they live).

## Subtask 2: Add Billboard MonoBehaviour
## Subtask 2: Add Billboard MonoBehaviour
- Added `Assets/Scripts/Unity/Billboard.cs`: `[DisallowMultipleComponent]`, caches `Camera.main` lazily (re-fetch if null, so an inactive-at-start camera is picked up), copies camera rotation in `LateUpdate`.
- `LateUpdate` so it runs after the camera has moved; no scale changes (spec AC4 "never squashed"). No tests per subtask plan (MonoBehaviour).

## Subtask 3: Rebuild BaseCamp with perspective ground
(Builder subtask: done by Claude Code directly.)

- Subtask 3: edited BaseCampBuilder in place. Perspective camera (fov 40, (0,7,-10), tilt 30), PhysicsRaycaster, Ground root rotated +60 on X (top edge farther; flip to -60 if it looks wrong), Floor child, props and sections as ground children with BottomCenter pivots and Billboard.
- Sorting = 10 + round(-y*10), so farther is lower; outline is one below. The builder logs an error if a prop or section is outside CampLayout.
- Sky and forest are plain sprites at z about 30, scale 4 (a guess; #51 replaces them). Rejected a separate V2 builder, since the spec defaulted to editing in place.
