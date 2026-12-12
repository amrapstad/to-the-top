# Implementation notes for #40


## Subtask 1: Add CampSection, CampModel and SceneNames.BaseCamp
# Issue 40 - Subtask 1: Core camp model
- Added CampSection enum (Blacksmith, Storage, Kitchen, Barracks, ClimbTower), CampModel.Resolve/Name (both switch with explicit cases, default throws ArgumentOutOfRangeException, mirroring MainMenuModel style), and SceneNames.BaseCamp after Game.
- Tests: new CampModelTests.cs with the plan's test names/values; added BaseCamp assertion to SceneNamesTests.Names_AreExpected.
- Decision: kept Name's ClimbTower display as "Climb tower" (two words) per spec; Resolve shares one ComingSoon const so panels can't drift. No new packages.
