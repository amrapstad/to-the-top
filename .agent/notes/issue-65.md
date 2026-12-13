# Implementation notes for #65


## Subtask 1: Add the forest tier table
- Added `TreeTier` enum (Deep, Far, Middle, Near) and `ForestTiers` (TierSpec struct + Get + TotalCount/MinX/MaxX + NearX/NearY/NearVariant/NearMirror) in Game.Core. WHY: the tier table is the single source for counts, feet-y, size ranges, tall scale, SortingOrders slot and tint, so ForestLayout and the builder can't drift apart; orders reference SortingOrders constants only, per layering.md.
- Near spots use the spec's default x {-9.4,-8.5,8.4,9.3} with variants {Tall, base, Short, base}; rejected reordering them, the spec keeps the earlier #63 x spots and the 15% neighbour rule holds for the given order.
- Wrote ForestTiersTests with the planned test names; no dotnet here, so values were cross-checked against art-src/style.json and the guide table instead. Unity runs the tests after the merge.

## Subtask 2: Rework TreePlacement and ForestLayout into four tiers
- Reworked TreePlacement (X, Y, Variant, Scale, Mirror, Tier, Order, tint; Detail removed) and ForestLayout.Generate(seed): one seeded Random builds Deep 24 / Far 20 / Middle 11 from ForestTiers, then the four fixed near spots; IsClear and the overlap helpers are unchanged. WHY: Generate was rewritten from scratch so the rng draw order per tree (jitter, scale, mirror, y-tries) is fixed, which is what makes the same seed deterministic and different seeds differ.
- Big/small alternation: i%5==2 is the Tall art at the tier's TallScale; the other trees alternate variant (k/2)%3 at the top quarter of the tier scale range with the Short art at the bottom quarter. WHY: this is what guarantees the 15 % neighbour difference (worst observed ratio gap 0.47 across seeds 1..20) without any retry loop; alternatives like post-hoc rescaling were rejected because they can push scales out of the tier range.
- Fixed the failing Generate_NoThreeInARowLevel test: it asserted `max/min <= 1.05` for EVERY x-neighbour triple, i.e. that three in a row MUST be level — the exact opposite of the spec rule 4 ("no 3 in a row are level"). The generator deliberately alternates big/small/tall so neighbouring shown heights differ a lot (triple ratios 1.7-3.9), so the assertion was inverted; it now asserts `max/min > 1.05` (three in a row must NOT be level), which is what the spec requires. A Python simulation of the generator over seeds 1..20 confirms all layout invariants (counts, tall share 5/24, 4/20, 2/11, all variants, scale ranges, x gaps <= 2.5, neighbour >= 15 %, no level triples) with zero failures; dotnet is unavailable here, so Unity runs the tests.
- BaseCampBuilder: TreeSprites array by variant index, BuildForest iterates Generate and applies t.Order/t.Tint/t.Scale, ShadowCaster2D only for near trees; removed the old ForestCount/ForestDark constants.

## Subtask 3: BaseCamp builder: tier parents, ground shadows
(Builder subtask: done by Claude Code directly.)
- BaseCampBuilder.BuildForest: added Deep/Far/Middle/Near child objects under Forest (scale 1, position 0) and parent each tree by t.Tier, so the hierarchy is readable and tiers can be toggled; world positions are unchanged because the parents sit at the origin.
- Ground shadows via AtmosphereKit.AddGroundShadow(FxSoft, 1.5 * t.Scale): alpha 0.35 on Middle, 0.6 on Near, none on Deep/Far (layering.md section 3). The shadow lands in the tier parent with the tree's sorting order; no ShadowCaster2D on it, and casters stay on Near trees only. Orders come from t.Order (SortingOrders), no loose numbers.
- Not run here (no Unity); BaseCamp already exists, so the change applies after Tools > Rebuild Scene > BaseCamp.

## Subtask 4: BaseCamp builder: smoke bands and magic wisps
(Builder subtask: done by Claude Code directly.)

## Subtask 4 (smoke bands, wisps)
- Added DeepSmoke/MiddleSmoke bands and BackWisps/SideWisps (left, right) at the end of BuildEffects, using only the AtmosphereKit presets and SortingOrders constants; existing effects untouched.
- Budget: 354 existing + 2x54 smoke + 28 + 2x5 wisps = about 500 maxParticles, under the 600 cap. Sprites loaded once and shared. Not run in Unity (cannot here).
