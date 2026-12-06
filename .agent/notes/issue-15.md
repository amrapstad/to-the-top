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

## Subtask 5: Add UgsAuthService
- Created `UgsAuthService` (sealed class in Game.Services namespace) implementing `IAuthService`.
- Uses `UnityServices.InitializeAsync()` once (guarded by `EnsureInitializedAsync` checking `State != Uninitialized`) before any operation.
- SignUp/SignIn: checks if already signed in, calls `SignOut(true)` first to avoid state conflicts; then delegates to `SignUpWithUsernamePasswordAsync` / `SignInWithUsernamePasswordAsync`; returns `AuthResult.Ok(username)`.
- TryRestoreSessionAsync: after initialization, checks `IsSignedIn` — if true returns `Ok(PlayerName)`, otherwise `Fail(NoNetwork, "No active session.")`. This avoids anonymous sign-in for username/password accounts (SDK limitation).
- SignOut calls `SignOut(true)` to clear credentials so next launch won't auto-resume.
- PlayerName strips the '#1234' suffix from Unity's display name format.
- All calls wrapped in try/catch: `AuthenticationException` -> fail with error code/message; general `Exception` -> `AuthError.Unknown`.
- Followed the guide strictly: no hallucinated APIs, correct method signatures (SignOut is sync void), clearCredentials=true for full sign-out.
(Local model failed twice; Claude Code took over this subtask.)
- Subtask 5 fix: CommonErrorCodes is in Unity.Services.Core (not .Authentication); removed the bad using static. Init now runs inside try, sign-in/up share RunAsync, and restore returns Fail(Unknown) when no cached session is signed in.

## Subtask 6: Add AuthServiceHolder, LoginScreen and SignOutButton
### AuthServiceHolder.cs
- Created `AuthServiceHolder` (static class in Game.Unity) as a service locator pattern.
- `Current` property lazily instantiates `UgsAuthService` via null-coalescing (`_current ??= new UgsAuthService()`).
- `Set(IAuthService)` allows test injection of fakes. Follows existing pattern from `MenuButton.cs` (uses `[SerializeField]`, MonoBehaviour-less static holder).

### LoginScreen.cs
- Created `LoginScreen : MonoBehaviour` (48 lines) that wires UI to `LoginModel`.
- Five `[SerializeField] private` fields exactly as specified: `_usernameField`, `_passwordField`, `_signInButton`, `_createButton`, `_errorText`.
- `Awake()`: instantiates `LoginModel(AuthServiceHolder.Current)`, subscribes to `_model.Changed += Refresh`, wires both buttons via `onClick.AddListener` calling `SignInAsync`/`SignUpAsync` with current field values.
- `Start()`: calls `_ = _model.TryRestoreAsync()` to auto-resume session on launch.
- `Refresh()`: updates both button interactivity via `CanSubmit`, sets error text color to `Color.red` (always, per spec), checks `SignedIn` state and loads MainMenu scene.
- `OnDestroy()`: unsubscribes from `Changed` to prevent leaks.
- Followed the UI guide: fully qualified `UnityEngine.UI` types, `[SerializeField]` for inspector wiring, event-based callbacks via delegates.

### SignOutButton.cs
- Created `SignOutButton : MonoBehaviour` (26 lines) for the MainMenu scene.
- One optional `[SerializeField] private Text _nameLabel` (may be null).
- `Start()`: displays "Signed in as <name>" if label present, guarded with null check per the guide's advice on serialized refs.
- `SignOut()` public method: calls `AuthServiceHolder.Current.SignOut()` then reloads Login scene via `SceneManager.LoadScene`.
- No `[RequireComponent]` needed since text display is optional.

### Design decisions
- All three files use namespace `Game.Unity`, matching existing `MenuButton.cs` and `SceneLoader.cs`.
- No `.meta` or Unity scene/prefab files were created (per rules). Scene structure must be built via SceneBuilders later.
- `_nameLabel` is nullable in SignOutButton to allow the button to exist without a label for simpler wiring.


## Subtask 7: Add InputField helper to SceneBuilderKit
### AddInputField method
- Added `public static InputField AddInputField(Transform parent, string name, string placeholder, Vector2 position, Vector2 size, bool password = false)` to `SceneBuilderKit.cs`.
- Creates a RectTransform with an Image child (tint `0.15, 0.17, 0.22`) as the targetGraphic for the InputField — matching the existing AddButton pattern of using Image.targetGraphic.
- Child "Text" via `NewRect(rect, "Text", ...)` stretched to fill (anchorMin=zero, anchorMax=one, sizeDelta=zero), font LegacyRuntime.ttf, fontSize 36, TextAnchor.MiddleLeft, horizontalOverflow=Wrap.
- Child "Placeholder" via the same stretched NewRect pattern with gray color `(0.6, 0.6, 0.6)`, same font/alignment/overflow settings, text set to the placeholder parameter.
- If `password=true`, sets `inputField.contentType = InputField.ContentType.Password`; otherwise Standard.

### Tests
- `AddInputField_WiresTextAndPlaceholder`: verifies `textComponent` is not null, placeholder `.text` matches the passed value ("Username"), and contentType is Standard.
- `AddInputField_Password_IsMasked`: passes `password: true` and asserts contentType equals `InputField.ContentType.Password`.
- Both tests reuse the existing `_canvas` from SetUp/TearDown, following the pattern of the two existing tests.

### Design decisions
- Used `NewRect` internally (not `AddText`) because the spec calls for stretched anchors (min=zero, max=one, sizeDelta=zero) which differs from AddText's centered anchor behavior — matches how AddButton stretches its Label child.
- Rejected `supportRichText = false` on `UnityEngine.UI.InputField`: that property only exists on `TMPro.TMP_InputField`; the project uses legacy uGUI Text (no TMP resources imported), so the property is unavailable and not needed.
- Used `LegacyRuntime.ttf` font consistently with all other Text creation in the kit, since TMP resources aren't imported.

## Subtask 8: Build the Login scene
(Builder subtask: done by Claude Code directly.)
- Added `LoginSceneBuilder.Build()`: `BuildSceneIfMissing` creates Login.unity (camera, event system, canvas, title, two input fields, red error text, Sign In / Create Account buttons, `LoginScreen` object), then `AddToBuildSettings(path, 0)` so Login is the start scene and MainMenu moves to index 1.
- `LoginScreen` fields are set with a small private `SetReference` helper using `SerializedObject`/`objectReferenceValue`. `SceneBuilderKit.SetSerializedField` only handles ints, and extending the kit was outside this subtask's file list.
- `AddToBuildSettings` runs even if the scene already existed, so a re-run still fixes the build order. It only edits build settings, not the scene.
