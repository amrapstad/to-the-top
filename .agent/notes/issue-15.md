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

## Subtask 3: Add AuthError, AuthResult, AuthMessages, AuthErrorMapper
- Created `AuthError` enum (None, InvalidCredentials, NameTaken, NoNetwork, Unknown) with no UnityEngine dependency.
- Created `AuthResult` sealed class with get-only properties (`Success`, `Error`, `PlayerName`), a private ctor, and static factory methods `Ok(string)` / `Fail(AuthError)`. PlayerName is null on failure.
- Created `AuthMessages` static class with `For(AuthError)` mapping each error to the exact player-facing message from the spec (None -> "").
- Created `AuthErrorMapper` with `Map(string, bool)`: network flag short-circuits to NoNetwork; otherwise does lowercase-invariant substring matching for known UGS error keywords. Null input treated as empty string.
- Created `AuthMessagesTests` with all 11 required tests covering AuthMessages.For, AuthResult.Ok/Fail, and AuthErrorMapper.Map (including null).

## Subtask 4: Add IAuthService, LoginState and LoginModel
- Created `IAuthService` interface in Core with `SignUpAsync`, `SignInAsync`, `TryRestoreSessionAsync`, `SignOut`, `IsSignedIn`, `PlayerName`. Placed in Core (not Services) because Services references Core, so the dependency direction is correct.
- Created `LoginState` enum: Idle, Busy, SignedIn, Error — matches the state machine flow described in the spec.
- Created `LoginModel` sealed class with injected `IAuthService` (throws ArgumentNullException on null). Initial state is Idle, ErrorMessage is "", PlayerName is null. `Changed` event raised after every state transition. `CanSubmit` is true except when Busy. `RunAsync` private method: validates username first, then password (full validation for sign-up; only null/empty check for sign-in), returns early on validation error WITHOUT calling the service. On success sets SignedIn with PlayerName; on failure sets Error with message from `AuthMessages.For`. Catches exceptions during service calls and maps to `AuthError.Unknown`. Busy-state double-submit returns immediately without touching the service (returns a non-awaited empty state).
- Created `FakeAuthService` test helper implementing `IAuthService`: defaults to `NextResult = AuthResult.Ok("bob")`, supports async injection via `TaskCompletionSource<AuthResult> Pending`, tracks call counts and last-received params.
- Created `LoginModelTests` with all 13 specified tests: initial state, success, busy/ignore, wrong password, name taken, no network, bad username (no service call), weak password (no service call), empty password (no service call), restore success, restore failure, Changed event raised.
