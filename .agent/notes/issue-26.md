# Implementation notes for #26


## Subtask 1: Center RunSelect slot rows and create panel
(Builder subtask: done by Claude Code directly.)

## Subtask 1: center RunSelect rows
- RunSelectBuilder.cs: Slot x -80 -> -110, Delete x 420 -> 360 (row spans -460..460, 20 gap); ClassPortrait x 500 -> 600 (create group spans -700..700).
- Why: group centers were +45 and -50 vs. heading at 0. Kept widths and the NameField/ClassList positions, so only three numbers change.
- Rejected: a Core/EditMode test (`Populate` is private; not exposing it for this). RunSelect.unity must be regenerated manually (delete scene, rerun Build()).
