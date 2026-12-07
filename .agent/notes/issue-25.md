# Implementation notes for #25


## Subtask 1: Add Loading-state guard test for RunSelectModel
Added `Constructor_StateIsLoading_BeforeLoadAsync` to assert initial state is `Loading` with no data. This is the Core guard that keeps `Refresh()` safe to call before `LoadAsync()`. No other tests or production code were changed.

## Subtask 2: Refresh RunSelectScreen once before loading
Added `Refresh()` call in `RunSelectScreen.Start()` between listener registrations and `_model.LoadAsync()`. This hides SlotsPanel, CreatePanel and ConfirmPanel while the model is in Loading state, preventing the clamped UI that occurred when every panel was visible until the cloud-save round trip completed. Refresh was already safe because State defaults to Loading and RunSlots.Get returns null for empty slots.
