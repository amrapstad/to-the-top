# Implementation notes for #7

## Subtask 1: Add SceneNames constants
Added `Game.Core.SceneNames` (MainMenu, Game, Leaderboard) and `SceneNamesTests`.
`Names_MatchSceneFiles` checks that each name has a scene file in `Assets/Scenes/`. Scenes are manual Editor work, so the test calls `Assert.Ignore` while none exist and becomes strict once any exists. Rejected: deleting the test or hardcoding names, since both lose the name-vs-file check.
(Local model failed twice; Claude Code took over this subtask.)

## Subtask 2: Add MenuOption and MainMenuModel
Added the `MenuOption` enum (Play, Leaderboard), `MainMenuModel.Resolve` (Play -> Game scene, Leaderboard -> Leaderboard scene, unknown -> `ArgumentOutOfRangeException`) and `MainMenuModelTests`.
Fixed a CS0246 compile error in the tests by qualifying `System.ArgumentOutOfRangeException`, matching the spec.
(Local model failed twice; Claude Code took over this subtask.)

## Subtask 3: Add SceneLoader MonoBehaviour
Added `Game.Unity.SceneLoader` with `LoadScene(string)` and `LoadMenu()`. Back buttons in the Game and Leaderboard scenes call `LoadMenu` through their OnClick event.

## Subtask 4: Add MenuButton MonoBehaviour
Added `Game.Unity.MenuButton` (requires a `Button`). It adds its click listener in `Awake`, loads `MainMenuModel.Resolve(_option)` on click, and removes the listener in `OnDestroy`. `UnityEngine.UI` resolved without editing `Game.Unity.asmdef`.

## Subtask 5: Write implementation notes
No packages were added.
Manual steps for the owner: create the `MainMenu`, `Game` and `Leaderboard` scenes in the Editor, set up the Canvases, buttons and EventSystem, and add the scenes to Build Settings with MainMenu at index 0. Once the scenes exist, `SceneNamesTests.Names_MatchSceneFiles` stops being ignored.
(The orchestrator wrongly marked this subtask failed: its no-changes check ignored `.agent/` files, the only file this subtask touches. These notes were tidied by hand.)

## Subtask 6: Build the main menu scenes (builder, added by hand)
(Builder subtask: done by Claude Code directly.)
Added `MainMenuScenesBuilder` (Assets/Editor/SceneBuilders), run in Unity batch mode. It created MainMenu (title, Play and Leaderboard buttons with `MenuButton` options Play/Leaderboard), Game and Leaderboard (heading, "Coming soon" on Leaderboard, Back button wired to `SceneLoader.LoadMenu`), each with a camera, canvas and Input System EventSystem. Build Settings: MainMenu 0, Game 1, Leaderboard 2; SampleScene left in the project at index 3 rather than deleted.
Unity also wrote `ProjectSettings/SceneTemplateSettings.json` when creating the scenes. With the scenes present, `SceneNamesTests.Names_MatchSceneFiles` now runs and passes (9/9 tests).
Left for the owner: visual polish (layout, art, fonts) in the Editor; the builder skips existing scenes, so polish is never overwritten.
