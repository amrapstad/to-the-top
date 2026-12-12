# Implementation notes for #51


## Subtask 1: Add GlowPulse core logic
- Added `Game.Core.GlowPulse.Intensity(time, period, phase, min, max)`: sine wave mapped to [min,max]; `period` in seconds, `phase` offset in cycles. Throws `ArgumentOutOfRangeException` when period <= 0.
- Chose `Math.Clamp(result, Min(min,max), Max(min,max))` over trusting the sine range, to guard float error at the endpoints (spec required it).
- Wrote `GlowPulseTests` with the 9 tests from the plan verbatim (values taken from the spec, not derived from the code); cross-checked all expected values in Python since Unity can't be run here.

## Subtask 2: Add GlowPulseBehaviour MonoBehaviour
- Added `Game.Unity.GlowPulseBehaviour`: serialized `_halo/_period/_phase/_min/_max/_scaleBoost`; Awake falls back to own `SpriteRenderer` and caches base scale/color; Update sets halo alpha from `GlowPulse.Intensity(Time.time, ...)` and scales by `1 + _scaleBoost * i`. Kept under 50 lines, no Random; Core math tested by `GlowPulseTests`.
- `Time.time` is acceptable here since this only affects visuals, not game logic determinism.
