# Implementation notes for #15


## Subtask 1: Add SceneNames.Login
- Added `public const string Login = "Login"` to `SceneNames` (Core) so builders and models can reference the Login scene by name.
- Added `Assert.AreEqual("Login", SceneNames.Login)` to `SceneNamesTests.Names_AreExpected`.
- Did **not** add Login to `Names_MatchSceneFiles` per the instructions, since it has no matching `.unity` file yet (the builder will create it later).

## Subtask 2: Add CredentialValidator
- Created `CredentialValidator` (static class in Core) with `ValidateUsername` and `ValidatePassword`. Each returns null when valid, otherwise a descriptive error string.
- Validation order matches the spec exactly: null/empty first, then length, then character-class checks for password (upper, lower, digit, symbol). Username uses a loop checking each char against allowed set.
- No passwords are stored or hashed; validation is purely syntactic, matching UGS rules.
- Created `CredentialValidatorTests` with all specified tests: 8 username tests, 5 password tests (using TestCase for the grouped missing-class cases), totaling 13 test methods.
