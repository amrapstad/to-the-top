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
