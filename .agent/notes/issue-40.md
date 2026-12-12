# Implementation notes for #40


## Subtask 1: Add CampSection, CampModel and SceneNames.BaseCamp
# Issue 40 - Subtask 1: Core camp model
- Added CampSection enum (Blacksmith, Storage, Kitchen, Barracks, ClimbTower), CampModel.Resolve/Name (both switch with explicit cases, default throws ArgumentOutOfRangeException, mirroring MainMenuModel style), and SceneNames.BaseCamp after Game.
- Tests: new CampModelTests.cs with the plan's test names/values; added BaseCamp assertion to SceneNamesTests.Names_AreExpected.
- Decision: kept Name's ClimbTower display as "Climb tower" (two words) per spec; Resolve shares one ComingSoon const so panels can't drift. No new packages.

## Subtask 2: Add ParallaxMath

## Subtask 2: Add ParallaxMath (done)
- Added Assets/Scripts/Core/ParallaxMath.cs: Offset clamps mouse with Math.Max/Min to -1..1 then returns -clamped*depth*maxShift. Used System.Math only, no UnityEngine, per Core rules.
- Tests: Assets/Tests/EditMode/ParallaxMathTests.cs with the plan's eight names/values.
- Decision: plain arithmetic instead of Mathf.Clamp so Core stays engine-free and tests run without a UnityEngine dependency; depth 0 returns 0f naturally (no special case).

## Subtask 3: RunSelectScreen loads BaseCamp
- #40 subtask 3: RunSelectScreen.Refresh now loads SceneNames.BaseCamp instead of SceneNames.Game (line 112).
  Why: spec says Play on a run slot enters the new BaseCamp scene; Game scene stays on disk, unused, per spec open question.
  No other changes; SceneNames.BaseCamp already existed in Core.

## Subtask 4: Add ParallaxLayer MonoBehaviour
- Added ParallaxLayer.cs (Game.Unity): SerializeField _depth/_maxShift, caches start pos in Awake, applies ParallaxMath.Offset per axis in LateUpdate.
- Added "Unity.InputSystem" to Game.Unity.asmdef references (existing package, no new package).
- Decision: Mouse.current from the Input System only (no UnityEngine.Input, per project rules); LateUpdate so layers don't fight order-of-update; mouse==null guard for editor/missing device.

## Subtask 5: Add SectionHover MonoBehaviour
- Added SectionHover.cs (Game.Unity): implements IPointerEnter/Exit/ClickHandler; hover toggles the _outline object and scales to 1.05x, restores on exit; Clicked event carries the serialized CampSection.
  Why: handlers fire because the camera gets a Physics2DRaycaster and sections have BoxCollider2D (builder adds them); guarded _outline null so the component works without an outline; scale is relative to the prefab's localScale captured in Awake so builder-set scales are preserved.

## Subtask 6: Add CampScreen MonoBehaviour
- Added Assets/Scripts/Unity/CampScreen.cs (Game.Unity), ~48 lines, on the BaseCamp Canvas.
  Awake wires InfoPanel children by exact name (same style as RunSelectScreen): CloseButton hides the panel,
  ClimbButton calls Show(CampSection.ClimbTower). Start subscribes every SectionHover.Clicked in the scene
  to Show; OnDestroy unsubscribes via a tracked List<SectionHover>.
  Why keep the list instead of FindObjectsByType in OnDestroy: FindObjects returns a fresh array and
  destroyed objects can be null, so a tracked list avoids relying on find-at-destroy and skips nulls safely.
- Decision: Show writes CampModel.Name + Resolve into NameText/SoonText (legacy UnityEngine.UI Text,
  matching RunSelectScreen and the com.unity.ugui package, not TMP). Back button is deliberately not wired here;
  the scene builder connects it to SceneLoader.LoadMenu per the plan.

## Subtask 7: Build the BaseCamp scene
(Builder subtask: done by Claude Code directly.)
Added BaseCampBuilder (copies RunSelectBuilder structure). Five ParallaxLayer objects hold all sprites, so hit areas
move with what is drawn; _depth set through SerializedObject. Physics2DRaycaster on the camera lets SectionHover's
pointer interfaces work with the Input System. Section collider = sprite.bounds.size on the scaled root; InfoPanel is
created last and inactive so it draws on top. Enum set by enumValueIndex = (int)CampSection (assumes enum order
Blacksmith, Storage, Kitchen, Barracks, ClimbTower with no explicit values). Could not run Unity here.
