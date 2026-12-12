# Implementation notes for #51


## Subtask 1: Add GlowPulse core logic
- Added `Game.Core.GlowPulse.Intensity(time, period, phase, min, max)`: sine wave mapped to [min,max]; `period` in seconds, `phase` offset in cycles. Throws `ArgumentOutOfRangeException` when period <= 0.
- Chose `Math.Clamp(result, Min(min,max), Max(min,max))` over trusting the sine range, to guard float error at the endpoints (spec required it).
- Wrote `GlowPulseTests` with the 9 tests from the plan verbatim (values taken from the spec, not derived from the code); cross-checked all expected values in Python since Unity can't be run here.
