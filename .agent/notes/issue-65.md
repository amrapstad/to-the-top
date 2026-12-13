# Implementation notes for #65


## Subtask 1: Add the forest tier table
- Added `TreeTier` enum (Deep, Far, Middle, Near) and `ForestTiers` (TierSpec struct + Get + TotalCount/MinX/MaxX + NearX/NearY/NearVariant/NearMirror) in Game.Core. WHY: the tier table is the single source for counts, feet-y, size ranges, tall scale, SortingOrders slot and tint, so ForestLayout and the builder can't drift apart; orders reference SortingOrders constants only, per layering.md.
- Near spots use the spec's default x {-9.4,-8.5,8.4,9.3} with variants {Tall, base, Short, base}; rejected reordering them, the spec keeps the earlier #63 x spots and the 15% neighbour rule holds for the given order.
- Wrote ForestTiersTests with the planned test names; no dotnet here, so values were cross-checked against art-src/style.json and the guide table instead. Unity runs the tests after the merge.
