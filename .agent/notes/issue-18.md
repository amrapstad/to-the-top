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
