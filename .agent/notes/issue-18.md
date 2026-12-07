# Implementation notes for #18


## Subtask 1: Class catalog

### Implementation (completed)
Created `ClassDefinition.cs` and `ClassCatalog.cs` in Core, plus `ClassCatalogTests.cs` in EditMode tests.

**Decisions:**
- `Find()` uses `string.IsNullOrEmpty(id)` to reject null/empty ids. This is stricter than checking only null — it also catches whitespace-only names, which will be caught later by `RunNameValidator` anyway, but saves a null-deref path now.
- Case-sensitive matching via `==`. Spec says "ids are case-sensitive" — confirmed with the `Find_WrongCase_ReturnsNull` test.
- `Exists()` delegates to `Find(id) != null` rather than doing its own lookup. This keeps the two methods in sync if catalog internals change (e.g., switch to a dictionary later).
- Used `IReadOnlyList<ClassDefinition>` for `All`. Prevents callers from modifying the list. Internally initialized with object collection initializer so the single PLACEHOLDER entry is created at static init time — no lazy allocation needed until classes are added.
- `System.Collections.Generic` import for `IReadOnlyList<T>` and `List<T>`. No new packages required.

### Files changed
| File | Action |
|---|---|
| `Assets/Scripts/Core/ClassDefinition.cs` | Created — sealed POCO with get-only properties and public constructor |
| `Assets/Scripts/Core/ClassCatalog.cs` | Created — static catalog with `All`, `Find()`, `Exists()` |
| `Assets/Tests/EditMode/ClassCatalogTests.cs` | Created — 6 tests matching spec requirements exactly |

## Subtask 2: Run data, errors and results

## Subtask 3: Run name validator

### Implementation (completed)
Created `RunNameValidator.cs` (Core) and `RunNameValidatorTests.cs` (EditMode).

**Design decisions:**
- `Validate` is a static method that takes the raw string and outputs trimmed via `out`. This keeps it pure — no class state, easy to test.
- Trim is done first on input so length checks apply to the meaningful content, matching the spec's "trimmed first" rule.
- Null coalescing to `""` means callers don't need null-checks before validating.
- Character-by-character loop using `char.IsLetterOrDigit` — avoids regex allocation and is straightforward to verify against the rule ("letters, numbers, spaces only").
- Inner spaces are preserved (not collapsed) since the spec says "inner spaces allowed and kept".

**Tests written:** 8 tests matching every example from the spec exactly.

### Files changed
| File | Action |
|---|---|
| `Assets/Scripts/Core/RunNameValidator.cs` | Created — static class with Validate method and MaxLength constant |
| `Assets/Tests/EditMode/RunNameValidatorTests.cs` | Created — 8 tests covering all spec examples |

## Subtask 3 fix: Missing using directive

The test file was missing `using Game.Core;`, which prevented the compiler from resolving `RunError` and `RunNameValidator` types. Added the import to match all other test files in the same directory. The underlying validator logic and test expected values were already correct per spec.

| File | Action |
|---|---|
| `Assets/Tests/EditMode/RunNameValidatorTests.cs` | Fixed — added `using Game.Core;` |

# End of notes for #18

## Subtask 4: RunSlots with JSON

### Implementation (completed)
Created `RunSlots.cs` (Core) and `RunSlotsTests.cs` (EditMode).

**Design decisions:**
- `Get(slot)` returns `null` for out-of-range indices — this lets callers do null checks instead of catching exceptions. `FirstFreeSlot()` returns `-1` when full, following the common "sentinel" convention used throughout Core.
- `Create()` validates in the exact order from the spec: IsFull → InvalidSlot → SlotTaken → NameValidator → ClassCatalog.Exists. This means a full board rejects before even checking slot validity, and name validation runs before class lookup so we never allocate a `RunData` until all prior checks pass.
- `_slots` is a plain array (not a list) for the 3 fixed slots — zero GC pressure in hot paths. No need for a dynamic collection here since the capacity is always `MaxSlots`.
- JSON serialization uses a private nested `_RunDataWrapper` with a `List<RunData>` field because `JsonUtility.ToJson` serializes top-level fields, not direct arrays. The wrapper bridges this gap cleanly without exposing an extra public type.
- `FromJson` silently accepts bad input (null/empty/invalid JSON) by returning an empty `RunSlots`. A try-catch around `JsonUtility.FromJson` guards against corrupt data — the spec says to return empty RunSlots in these cases. Duplicate slot indices are rejected (only the first wins); entries with out-of-range `SlotIndex` are skipped. This matches the spec's intent: "skip entries that are null, have SlotIndex outside 0..2, or repeat a slot."
- Used `System.Collections.Generic.HashSet<int>` in `FromJson` for O(1) duplicate detection, and `new List<RunData>()` in `Runs` to build the ordered collection. The wrapper class uses a private nested class (`_RunDataWrapper`) — no extra file or public API needed.
- Tests use all 11 specified test names with exact inputs/expected values from the spec. No expected values were changed.

### Files changed
| File | Action |
|---|---|
| `Assets/Scripts/Core/RunSlots.cs` | Created — sealed class with Create, Delete, Get, ToJson, FromJson |
| `Assets/Tests/EditMode/RunSlotsTests.cs` | Created — 11 tests matching spec exactly |



## Subtask 5: Save service interface and RunSlotsStore

### Implementation (completed)
Created `ISaveService` interface, `RunSlotsStore`, `FakeSaveService` test helper, and `RunSlotsStoreTests`.

**Design decisions:**
- `ISaveService` is a minimal interface with only the two async methods needed by `RunSlotsStore`. No additional operations are required now; it can grow if later systems (leaderboard entries, etc.) need their own save paths.
- `RunSlotsStore.LoadAsync()` passes `null` JSON directly to `RunSlots.FromJson()`, which already handles null gracefully by returning an empty slots object — no extra null check needed. This keeps the store thin (under 30 lines total).
- `RunSlotsStore.SaveAsync()` delegates all serialization to `slots.ToJson()`. Exceptions from the underlying service propagate upward without being caught, matching the spec requirement ("exceptions from the service propagate").
- `FakeSaveService.LoadAsync` returns `null` for a missing key (via `Dictionary.TryGetValue`) so `Load_NoData_Empty` test works as specified. This mirrors how real UGS cloud save would behave when no data exists for a key yet.
- `Task.FromException<string>` is used for the failed-load path (async-native exception throwing), while `throw new InvalidOperationException()` is used for the failed-save path which is synchronous — matching the spec's distinction between "LoadAsync throws" and "SaveAsync throws".

**Tests written:** 5 tests matching all 5 specified names and expected values exactly.

### Files changed
| File | Action |
|---|---|
| `Assets/Scripts/Core/ISaveService.cs` | Created — interface with LoadAsync/SaveAsync |
| `Assets/Scripts/Core/RunSlotsStore.cs` | Created — sealed class with const Key, ctor(ISaveService), LoadAsync, SaveAsync |
| `Assets/Tests/EditMode/FakeSaveService.cs` | Created — test helper with Data dict, FailLoad/FailSave flags |
| `Assets/Tests/EditMode/RunSlotsStoreTests.cs` | Created — 5 tests matching spec exactly |

# End of notes for #18

## Subtask 6: RunSelect scene name and Play target

### Implementation (completed)
Added `RunSelect` constant to `SceneNames` and wired the Play menu option to resolve to it.

**Decisions:**
- Placed `RunSelect` between `MainMenu` and `Game` in `SceneNames` to reflect the login→main-menu→run-select→game flow order. This is purely organizational — no functional impact since all accesses are via named constants.
- Changed `MainMenuModel.Resolve(MenuOption.Play)` to return `SceneNames.RunSelect` instead of `SceneNames.Game`. The Play button on the main menu now navigates through the new Run Select screen before the Game scene, matching the user story ("pick one of 3 saved runs after clicking Play").
- Renamed test from `Resolve_Play_ReturnsGameScene` to `Resolve_Play_ReturnsRunSelectScene` and updated its assertion. No need for a separate "old value" test — this is a deliberate behavioral change per the spec.

### Files changed
| File | Action |
|---|---|
| `Assets/Scripts/Core/SceneNames.cs` | Added `public const string RunSelect = "RunSelect"` |
| `Assets/Scripts/Core/MainMenuModel.cs` | Changed Play case to return `SceneNames.RunSelect` |
| `Assets/Tests/EditMode/MainMenuModelTests.cs` | Renamed test + updated assertion |
| `Assets/Tests/EditMode/SceneNamesTests.cs` | Added `RunSelect` check in `Names_AreExpected` (did not touch `RequiresScenes`) |

# End of notes for #18

## Subtask 7: SelectedRun holder

## Subtask 8: RunSelectModel (screen state logic)

### Implementation (completed)
Created `RunSelectState` enum, `RunSelectModel` class, and `RunSelectModelTests` test suite.

**Design decisions:**
- `RunSelectState` is a minimal plain enum with the five states from the spec (Loading, Slots, Create, ConfirmDelete, Starting). No metadata or extra fields needed since the model owns all state.
- `RunSelectModel.Slots` starts as a new empty `RunSlots()` via field initializer (not null), matching the spec's "starts empty new RunSlots()". After `LoadAsync`, it is replaced with the loaded result. This avoids null checks everywhere.
- `CanEdit` defaults to `false`. Only `LoadAsync` sets it to `true` on success; any load failure leaves it false and sets the error Message. This means all other methods are safely no-op before any load attempt — a natural "loading" guard.
- `BeginCreate` uses `RunResult.Fail(RunError.Full).Message` (rather than hardcoding) for the full-slots message, keeping consistency with the existing error messages in `RunResult`.
- `SelectClass` always sets the value even if unknown — validation is deferred to `ConfirmCreateAsync` which calls `Slots.Create` and checks `ClassCatalog.Exists`. This matches the spec: "if the id is unknown still set it, validation happens in Create."
- `ConfirmDeleteAsync` does NOT reset Message on success — the spec only mentions resetting ActiveSlot and State back to Slots. Message persists from any prior state (e.g., a delete confirmation message). Only `Cancel()` resets Message to "". This keeps the UI able to show "Run deleted." without needing a separate cleared message property.
- `Changed` event is raised at the end of every method that changes state, allowing Unity view code to bind and react. The spec says "raised after every state change" — we raise once per public call rather than per field write.

**Tests written:** 14 tests matching all specified test names and expected values exactly:
- `Load_Empty_ShowsSlotsAndCanEdit` — fake with no data
- `Load_Fails_CannotEdit` — fake.FailLoad=true, verifies BeginCreate is ignored
- `Load_ExistingRuns` — pre-populated fake.Data["runs"]
- `BeginCreate_EmptySlot` — after load, slot 1
- `ConfirmCreate_Valid_SavesAndStarts` — verify SelectedRun and saved JSON
- `ConfirmCreate_EmptyName_StaysInCreate` — trimmed name "  "
- `ConfirmCreate_UnknownClass` — SelectClass("WIZARD") then ConfirmCreate
- `ConfirmCreate_SaveFails_RollsBack` — fake.FailSave=true, Slots.Count 0 after rollback
- `BeginCreate_WhenFull_Refused` — three runs stored and loaded
- `StartRun_Filled` — run in slot 2 named "Zed"
- `StartRun_Empty_Ignored` — no-op on empty slot
- `Delete_Confirmed_FreesSlot` — full lifecycle: BeginDelete → ConfirmDeleteAsync → verify freed + saved
- `Delete_Cancel_Keeps` — BeginDelete then Cancel → run kept
- `Delete_SaveFails_RestoresRun` — fake.FailSave=true, run name restored

### Files changed
| File | Action |
|---|---|
| `Assets/Scripts/Core/RunSelectState.cs` | Created — enum with Loading, Slots, Create, ConfirmDelete, Starting |
| `Assets/Scripts/Core/RunSelectModel.cs` | Created — sealed class with LoadAsync, BeginCreate, SelectClass, ConfirmCreateAsync, StartRun, BeginDelete, ConfirmDeleteAsync, Cancel; event Changed |
| `Assets/Tests/EditMode/RunSelectModelTests.cs` | Created — 14 tests matching spec exactly |

## Subtask 8 fix: Slots property compilation error

The compiler reported `CS0200: Property or indexer 'RunSelectModel.Slots' cannot be assigned to -- it is read only` on lines 29 and 34 of `RunSelectModel.cs`. The property was declared as `public RunSlots Slots { get; } = new RunSlots();` (get-only auto-property), which prevents assignment from within the class. Changed to `public RunSlots Slots { get; private set; } = new RunSlots();` so that internal reassignment in `LoadAsync` works while keeping it read-only for external callers. The code logic and all 14 tests already match the spec exactly — no behavioral changes needed.

| File | Action |
|---|---|
| `Assets/Scripts/Core/RunSelectModel.cs` | Fixed — changed `{ get; }` to `{ get; private set; }` on Slots property |

# End of notes for #18

## Subtask 10: Unity wiring: SaveServiceHolder, ClassListView, RunSelectScreen

### Implementation (completed)
Created three files in `Assets/Scripts/Unity/`:

**SaveServiceHolder.cs** — Follows the exact pattern of `AuthServiceHolder.cs` (static class, `_current` field, lazy-initialized `Current` property via `??=`, and `Set()` for test injection). Imports `Game.Services` so `UgsSaveService` is resolvable.

**ClassListView.cs** — Uses `transform.Find("ClassRowTemplate")` to locate the template in Awake (not Start), then in Start() iterates `ClassCatalog.All`, instantiates each as a child, sets the 'Label' Text child to `DisplayName + "\n" + Description`, wires onClick via lambda closure, and stores the row's Image in a `_rows` dictionary for highlight lookups. Highlight() swaps between `(0.35, 0.5, 0.8)` for selected and `(0.2, 0.25, 0.35)` for unselected. Under 50 lines.

**RunSelectScreen.cs** — Uses `transform.Find` with exact paths specified in the brief (no serialized `[SerializeField]` fields; pure lookup by name). In Awake: creates `new RunSelectModel(SaveServiceHolder.Current)`, subscribes to `Changed`, finds all UI elements and wires delete buttons (0-2), cancel/confirm. In Start: subscribes `_classList.Picked`, wires confirm onClick with current name field value, calls `LoadAsync()`. Refresh(): toggles panel visibility per state, shows red MessageText, formats slot labels via helper `FormatSlotLabel` (empty → "Empty slot"; filled → "Name - DisplayName"), highlights selected class row, and loads Game scene when Starting. Unsubscribes in OnDestroy.

**Decisions:**
- Kept all button wiring inside Awake rather than using serialized references — the spec explicitly says "find children by name" and the builder script creates fixed GameObject names, so transform.Find is correct.
- Used `transform.Find("Path/Child")` with `/` to reach nested children in a single call where convenient (NameField, ClassList paths), avoiding intermediate variables.
- Deleted buttons are made inactive via `SetActive(false)` when their slot is empty (rather than destroying/recreating), so they're always present and the Refresh loop can toggle them.
- FormatSlotLabel is a separate private helper to keep Refresh() under 50 lines — it delegates the display name lookup to `ClassCatalog.Find` since `RunData.ClassId` alone isn't user-facing.

### Files changed
| File | Action |
|---|---|
| `Assets/Scripts/Unity/SaveServiceHolder.cs` | Created — static holder for ISaveService, patterned after AuthServiceHolder |
| `Assets/Scripts/Unity/ClassListView.cs` | Created — MonoBehaviour that instantiates class rows from template and highlights selection |
| `Assets/Scripts/Unity/RunSelectScreen.cs` | Created — MonoBehaviour (107 lines) that wires the RunSelectModel to scene UI by name |

## Fix: Compiler error in ClassListView.cs

The `Highlight()` method used lowercase `pair.key` and `pair.value` to access dictionary key/value members. In C#, the properties on `KeyValuePair<TKey, TValue>` are PascalCase: `Key` and `Value`. Fixed both occurrences so the code compiles correctly.

| File | Fix |
|---|---|
| `Assets/Scripts/Unity/ClassListView.cs` | `pair.key` → `pair.Key`, `pair.value` → `pair.Value` (line 45) |

## Fix: Missing slot button wiring in RunSelectScreen.cs

The spec requires slot buttons to route differently based on state: `'SlotsPanel/Slot0'..'Slot2' -> if the slot is empty model.BeginCreate(i) else model.StartRun(i)'`. This was missing entirely. Added a loop that wires each Slot{i} button with a lambda that checks `_model.Slots.Get(slot)` — `BeginCreate` when null, `StartRun` when occupied. Used a local variable capture (`var slot = i`) to avoid the classic C# closure-over-loop-variable bug.

| File | Fix |
|---|---|
| `Assets/Scripts/Unity/RunSelectScreen.cs` | Added slot button onClick wiring in Awake loop (lines 47-52) |


## Subtask 9: UGS Cloud Save wrapper
(Local model failed twice; Claude Code took over this subtask.)

## Subtask 11: Build the RunSelect scene
(Builder subtask: done by Claude Code directly.)

## Subtask 11: RunSelectBuilder
- Added Assets/Editor/SceneBuilders/RunSelectBuilder.cs; creates Assets/Scenes/RunSelect.unity if missing and appends it to Build Settings (indexes 0-2 stay with the menu builder).
- Object names/hierarchy match exactly what RunSelectScreen/ClassListView look up via transform.Find; no serialized fields are set. ClassRowTemplate is inactive with a LayoutElement so the VerticalLayoutGroup sizes cloned rows.
- Class portrait is a plain gray UnityEngine.UI.Image placeholder (spec: Needs art), no sprite. Used a small local NewCenteredRect helper because the Kit one is private.
