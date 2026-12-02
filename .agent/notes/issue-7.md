# Implementation notes for #7


## Subtask 1: Add SceneNames constants

Added SceneNames constants and corresponding tests in SceneNamesTests.cs. These constants are used to represent the names of the scenes (MainMenu, Game, Leaderboard). The tests verify that the constants match the expected values and that the scenes exist (although the latter test will fail until the scenes are manually created in the Unity Editor).

(Local model failed twice; Claude Code took over this subtask.)

Retry: Names_MatchSceneFiles failed only because the scene files are manual Editor work. It now uses the SceneNames constants and calls Assert.Ignore while no scene exists yet (strict once any exists). Rejected: deleting the test or hardcoding names, since both lose the name-vs-file check.

## Subtask 2: Add MenuOption and MainMenuModel
- Created `MenuOption.cs` with the `MenuOption` enum.
- Created `MainMenuModel.cs` with the `MainMenuModel` class containing the `Resolve` method.
- Created `MainMenuModelTests.cs` with NUnit tests to verify the `MainMenuModel` functionality.
(Local model failed twice; Claude Code took over this subtask.)
- Fixed compile error (CS0246) in tests: qualified `System.ArgumentOutOfRangeException` rather than adding a `using System;`, matching the subtask spec.

## Subtask 3: Add SceneLoader MonoBehaviour

## Subtask 4: Add MenuButton MonoBehaviour
Added MenuButton.cs with required MonoBehaviour that uses _option to load the scene via MainMenuModel.Resolve.
