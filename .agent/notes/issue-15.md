# Implementation notes for #15


## Subtask 1: Add SceneNames.Login
- Added `public const string Login = "Login"` to `SceneNames` (Core) so builders and models can reference the Login scene by name.
- Added `Assert.AreEqual("Login", SceneNames.Login)` to `SceneNamesTests.Names_AreExpected`.
- Did **not** add Login to `Names_MatchSceneFiles` per the instructions, since it has no matching `.unity` file yet (the builder will create it later).
