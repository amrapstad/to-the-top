# Implementation notes for #28


## Subtask 1: Hide the Heading outside the Slots state
- Added `private GameObject _heading;` field (line 10) to cache the root-level "Heading" child.
- In Awake() (line 29), added `_heading = transform.Find("Heading").gameObject;` right after the other panel finds, so the reference is resolved once at start-up instead of every refresh.
- In Refresh() (line 90), added `_heading.SetActive(state == RunSelectState.Slots);` so the heading is only visible when showing saved-run slots. It hides during Create, ConfirmDelete and Starting states, fixing the bug where "Choose your run" stayed on screen after clicking an empty slot.
- No changes to RunSelectBuilder or Core logic. Line count increased by ~4 lines (from 121 to 125).
