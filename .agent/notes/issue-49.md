# Implementation notes for #49


## Subtask 1: Remove parallax, palisade and move Climb button in BaseCampBuilder

- `BaseCampBuilder.cs`: `NewLayer` is now `Transform NewLayer(string name)` returning a plain
  `new GameObject(name).transform`, and the five Populate calls drop their depth argument. Why: the
  spec drops mouse parallax, so the layer objects stay as plain parents. Kept the names, because
  `CampScreen` finds UI children by exact name.
- Deleted the private `SetFloat(Object, string, float)` helper: its only caller was `NewLayer`.
  Left the identical SerializedObject usage in `AddSection` alone (sets `_section`/`_outline`),
  which the spec does not ask to touch.
- Removed the `AddSprite(mid, "Palisade", ...)` line; `Palisade.aseprite` stays on disk unused, per spec.
- Moved `ClimbButton` to `(700f, -480f)` (bottom right); BackButton `(-780f, 480f)` untouched.
  Accepted the overlap with the Barracks section (#50 re-lays the ground).
- Did NOT delete `ParallaxLayer.cs`/`ParallaxMath.cs`/`ParallaxMathTests.cs` (subtask 2 does that),
  and did not touch `CampSky.aseprite`, any scene or `.meta`.
