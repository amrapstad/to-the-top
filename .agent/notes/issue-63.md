# Implementation notes for #63


## Subtask 1: Rework TreePlacement and ForestLayout for the back strip
- TreePlacement: dropped nothing, added Scale (0.6..1.0) and Mirror alongside X/Y/Variant/Detail; Variant is now 0..2 (SwampTree/2/3) instead of 0..5.
- ForestLayout: VariantCount 6->3, MinY -5.2->0.8 (back strip only); deleted GetBandYRange and band logic; variant = i % VariantCount so all three always appear; added MinScale/MaxScale and ScaleAt(detail) = MinScale + (MaxScale-MinScale)*clamp(detail). Detail/IsClear untouched.
- Tests: removed Generate_Count60_AllSixVariantsAppear and Generate_VariantMatchesDetail; added Generate_ScaleAndDetailInRange, Generate_ScaleGrowsWithDetail, Generate_MixesVariantsAndMirror, Generate_StaysInBackStrip, Generate_TreesStayShorterThanSections; counts 40/60 -> 28. Could not run Unity/NUnit here; tests run in Unity.

## Subtask 2: Plant the swamp trees in BaseCampBuilder
(Builder subtask: done by Claude Code directly.)

- Subtask 2: BaseCampBuilder.BuildForest now plants 28 SwampTree/SwampTree2/SwampTree3 (by Variant) with t.Scale, flipX=t.Mirror and the Detail tint; same sort/shadow setup. Kept ForestSeed and ForestDark.
- Variant->file mapping is inline (0 -> "SwampTree", else Variant+1) to match the approved art file names; no CaveTree references remain in the builder.
