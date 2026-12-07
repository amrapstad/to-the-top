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
