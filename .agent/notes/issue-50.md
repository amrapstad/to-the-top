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
