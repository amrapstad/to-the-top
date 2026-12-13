using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Seeded placement of the cave forest: five swamp tree designs in four depth tiers behind the camp
    /// floor (Deep 24, Far 20, Middle 11, Near 4). Sizes, feet heights, orders and tints come from
    /// ForestTiers (.agent/guides/layering.md section 2); every candidate for a back tier must clear the
    /// camp's exclusion zones.
    /// </summary>
    public static class ForestLayout
    {
        public const int VariantCount = 5;

        /// <summary>The tall, thin SwampTreeTall art (2.5 units): the 1-in-5 trees of a back tier.</summary>
        public const int TallVariant = 3;
        /// <summary>The short, stout SwampTreeShort art (1.5 units).</summary>
        public const int ShortVariant = 4;

        public const float TreeHalfWidth = 0.6f;
        public const float TreeHalfDepth = 0.3f;

        private static readonly TreeTier[] DepthTiers = { TreeTier.Deep, TreeTier.Far, TreeTier.Middle };

        /// <summary>59 trees, ordered Deep, Far, Middle, Near. The same seed always gives the same list.</summary>
        public static IReadOnlyList<TreePlacement> Generate(int seed)
        {
            var rng = new Random(seed);
            var placements = new List<TreePlacement>(ForestTiers.TotalCount);
            foreach (var tier in DepthTiers)
                placements.AddRange(GenerateTier(tier, rng));
            placements.AddRange(GenerateNear());
            return placements;
        }

        /// <summary>Height in units of one unit of art for a variant: the base designs are 2.0, the tall
        /// one 2.5 and the short one 1.5. A tree's shown height is ArtHeight(Variant) * Scale.</summary>
        public static float ArtHeight(int variant)
        {
            switch (variant)
            {
                case 0:
                case 1:
                case 2:
                    return 2.0f;
                case TallVariant:
                    return 2.5f;
                case ShortVariant:
                    return 1.5f;
                default:
                    throw new ArgumentOutOfRangeException(nameof(variant), variant, "unknown tree variant");
            }
        }

        /// <summary>One back tier: even x with seeded jitter, 1-in-5 tall trees, and neighbours that always
        /// differ by more than 15 % in shown height because big and small designs alternate.</summary>
        private static List<TreePlacement> GenerateTier(TreeTier tier, Random rng)
        {
            var spec = ForestTiers.Get(tier);
            int n = spec.Count;
            float spacing = (ForestTiers.MaxX - ForestTiers.MinX) / (n - 1);
            var trees = new List<TreePlacement>(n);
            int k = 0; // non-tall trees so far: big (base art) and small (Short) alternate
            for (int i = 0; i < n; i++)
            {
                float u1 = (float)rng.NextDouble();
                float u2 = (float)rng.NextDouble();
                rng.Next(2); // the mirror draw, kept in the same fixed order for every tree

                float x = ForestTiers.MinX + i * spacing + (u1 * 2f - 1f) * 0.1f * spacing;
                x = Math.Min(ForestTiers.MaxX, Math.Max(ForestTiers.MinX, x));

                int variant;
                float scale;
                if (i % 5 == 2)
                {
                    variant = TallVariant;
                    scale = spec.TallScale;
                }
                else if (k % 2 == 0)
                {
                    variant = (k / 2) % 3;
                    scale = spec.MinScale + (spec.MaxScale - spec.MinScale) * (0.75f + 0.25f * u2);
                    k++;
                }
                else
                {
                    variant = ShortVariant;
                    scale = spec.MinScale + (spec.MaxScale - spec.MinScale) * (0.25f * u2);
                    k++;
                }

                bool mirror = i == 0 ? false : i == 1 ? true : rng.Next(2) == 1;
                float y = spec.MaxY;
                for (int tries = 0; tries < 20; tries++)
                {
                    float candidate = spec.MinY + (spec.MaxY - spec.MinY) * (float)rng.NextDouble();
                    if (IsClear(x, candidate))
                    {
                        y = candidate;
                        break;
                    }
                }

                trees.Add(new TreePlacement(x, y, variant, scale, mirror, tier,
                    spec.Order, spec.TintR, spec.TintG, spec.TintB));
            }
            return trees;
        }

        /// <summary>Four floor-tier trees at their fixed spots, at scale 1, Y-sorted at SortingOrders.Props.</summary>
        private static List<TreePlacement> GenerateNear()
        {
            var spec = ForestTiers.Get(TreeTier.Near);
            var trees = new List<TreePlacement>(ForestTiers.NearX.Length);
            for (int i = 0; i < ForestTiers.NearX.Length; i++)
            {
                trees.Add(new TreePlacement(ForestTiers.NearX[i], ForestTiers.NearY[i], ForestTiers.NearVariant[i],
                    1f, ForestTiers.NearMirror[i], TreeTier.Near, spec.Order, spec.TintR, spec.TintG, spec.TintB));
            }
            return trees;
        }

        /// <summary>False when the tree's footprint overlaps a section, the fire, a lantern or a button.</summary>
        public static bool IsClear(float x, float y)
        {
            foreach (CampSection section in new[] { CampSection.Blacksmith, CampSection.Storage, CampSection.Kitchen, CampSection.Barracks })
            {
                var (sx, sy) = CampLayout.SectionPosition(section);
                if (RectOverlapsRect(x, y, TreeHalfWidth, TreeHalfDepth,
                        sx - CampLayout.SectionHalfWidth, sx + CampLayout.SectionHalfWidth,
                        sy - CampLayout.SectionHalfDepth, sy + CampLayout.SectionHalfDepth))
                {
                    return false;
                }
            }

            if (RectOverlapsCircle(x, y, TreeHalfWidth, TreeHalfDepth, CampLayout.FireX, CampLayout.FireY, CampLayout.FireRadius))
            {
                return false;
            }

            if (RectOverlapsCircle(x, y, TreeHalfWidth, TreeHalfDepth, CampLayout.LanternLeftX, CampLayout.LanternY, CampLayout.LanternRadius))
            {
                return false;
            }

            if (RectOverlapsCircle(x, y, TreeHalfWidth, TreeHalfDepth, CampLayout.LanternRightX, CampLayout.LanternY, CampLayout.LanternRadius))
            {
                return false;
            }

            if (RectOverlapsRect(x, y, TreeHalfWidth, TreeHalfDepth, 6f, 10f, -5.6f, -4f))
            {
                return false;
            }

            if (RectOverlapsRect(x, y, TreeHalfWidth, TreeHalfDepth, -10f, -6f, 4.6f, 5.6f))
            {
                return false;
            }

            return true;
        }

        private static bool RectOverlapsRect(float cx, float cy, float hw, float hd, float minX, float maxX, float minY, float maxY)
        {
            return Math.Abs(cx - (minX + maxX) * 0.5f) < hw + (maxX - minX) * 0.5f
                && Math.Abs(cy - (minY + maxY) * 0.5f) < hd + (maxY - minY) * 0.5f;
        }

        private static bool RectOverlapsCircle(float cx, float cy, float hw, float hd, float circleX, float circleY, float radius)
        {
            float nearestX = Math.Max(cx - hw, Math.Min(circleX, cx + hw));
            float nearestY = Math.Max(cy - hd, Math.Min(circleY, cy + hd));
            float dx = circleX - nearestX;
            float dy = circleY - nearestY;
            return dx * dx + dy * dy < radius * radius;
        }
    }
}