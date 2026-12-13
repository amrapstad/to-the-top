using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public class ForestLayoutTests
    {
        private const float TreeHalfWidth = 0.6f;
        private const float TreeHalfDepth = 0.3f;

        private static readonly CampSection[] Buildings =
            { CampSection.Blacksmith, CampSection.Storage, CampSection.Kitchen, CampSection.Barracks };

        private static readonly TreeTier[] DepthTiers = { TreeTier.Deep, TreeTier.Far, TreeTier.Middle };

        /// <summary>The trees of one tier, as Generate returns them (Deep, Far, Middle are already in x order).</summary>
        private static List<TreePlacement> Tier(IReadOnlyList<TreePlacement> all, TreeTier tier)
        {
            return new List<TreePlacement>(all.Where(t => t.Tier == tier));
        }

        /// <summary>The shown height in units: the art height times the scale. The heights match
        /// ForestTiers' size ranges (Deep 25-43 %, tall 60 %; Far 38-58 %, tall 78 %; Middle 58-80 %, tall 100 %).</summary>
        private static float Height(TreePlacement tree)
        {
            return ArtHeight(tree.Variant) * tree.Scale;
        }

        private static float ArtHeight(int variant)
        {
            if (variant == 3) return 2.5f;
            if (variant == 4) return 1.5f;
            return 2.0f;
        }

        [Test]
        public void Generate_ReturnsTierCounts()
        {
            var trees = ForestLayout.Generate(7);
            Assert.AreEqual(59, trees.Count);
            Assert.AreEqual(ForestTiers.TotalCount, trees.Count);
            Assert.AreEqual(24, Tier(trees, TreeTier.Deep).Count);
            Assert.AreEqual(20, Tier(trees, TreeTier.Far).Count);
            Assert.AreEqual(11, Tier(trees, TreeTier.Middle).Count);
            Assert.AreEqual(4, Tier(trees, TreeTier.Near).Count);
            Assert.AreEqual(new[] { TreeTier.Deep, TreeTier.Far, TreeTier.Middle, TreeTier.Near },
                GroupedTiers(trees));
        }

        [Test]
        public void Generate_SameSeed_Identical()
        {
            var first = ForestLayout.Generate(7);
            var second = ForestLayout.Generate(7);
            Assert.AreEqual(first.Count, second.Count);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].X, second[i].X, $"X of tree {i}");
                Assert.AreEqual(first[i].Y, second[i].Y, $"Y of tree {i}");
                Assert.AreEqual(first[i].Variant, second[i].Variant, $"Variant of tree {i}");
                Assert.AreEqual(first[i].Scale, second[i].Scale, $"Scale of tree {i}");
                Assert.AreEqual(first[i].Mirror, second[i].Mirror, $"Mirror of tree {i}");
                Assert.AreEqual(first[i].Tier, second[i].Tier, $"Tier of tree {i}");
                Assert.AreEqual(first[i].Order, second[i].Order, $"Order of tree {i}");
                Assert.AreEqual(first[i].TintR, second[i].TintR, $"TintR of tree {i}");
                Assert.AreEqual(first[i].TintG, second[i].TintG, $"TintG of tree {i}");
                Assert.AreEqual(first[i].TintB, second[i].TintB, $"TintB of tree {i}");
            }
        }

        [Test]
        public void Generate_DifferentSeeds_Differ()
        {
            var first = ForestLayout.Generate(7);
            var second = ForestLayout.Generate(8);
            Assert.AreEqual(first.Count, second.Count);
            bool differs = false;
            for (int i = 0; i < first.Count; i++)
            {
                if (first[i].X != second[i].X || first[i].Y != second[i].Y)
                {
                    differs = true;
                    break;
                }
            }

            Assert.IsTrue(differs, "different seeds gave identical positions");
        }

        [Test]
        public void Generate_FeetYInTierRange()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var trees = ForestLayout.Generate(seed);
                foreach (var tier in DepthTiers)
                {
                    var spec = ForestTiers.Get(tier);
                    foreach (var tree in Tier(trees, tier))
                    {
                        Assert.GreaterOrEqual(tree.Y, spec.MinY - 1e-5f, $"seed {seed}, {tier}");
                        Assert.LessOrEqual(tree.Y, spec.MaxY + 1e-5f, $"seed {seed}, {tier}");
                    }
                }
            }
        }

        [Test]
        public void Generate_OrderAndTintMatchTier()
        {
            var trees = ForestLayout.Generate(7);
            AssertTint(Tier(trees, TreeTier.Deep), SortingOrders.DeepTrees, 0.28f, 0.31f, 0.52f);
            AssertTint(Tier(trees, TreeTier.Far), SortingOrders.FarTrees, 0.40f, 0.43f, 0.66f);
            AssertTint(Tier(trees, TreeTier.Middle), SortingOrders.MiddleTrees, 0.60f, 0.62f, 0.80f);
            AssertTint(Tier(trees, TreeTier.Near), SortingOrders.Props, 1f, 1f, 1f);
        }

        private static void AssertTint(List<TreePlacement> trees, int order, float r, float g, float b)
        {
            Assert.IsNotEmpty(trees);
            foreach (var tree in trees)
            {
                Assert.AreEqual(order, tree.Order);
                Assert.AreEqual(r, tree.TintR, 1e-5f);
                Assert.AreEqual(g, tree.TintG, 1e-5f);
                Assert.AreEqual(b, tree.TintB, 1e-5f);
            }
        }

        [Test]
        public void Generate_ScaleInTierRange_NeverUpscaled()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var trees = ForestLayout.Generate(seed);
                foreach (var tier in DepthTiers)
                {
                    var spec = ForestTiers.Get(tier);
                    foreach (var tree in Tier(trees, tier))
                    {
                        if (tree.Variant == ForestLayout.TallVariant)
                        {
                            Assert.AreEqual(spec.TallScale, tree.Scale, 1e-5f, $"seed {seed}, {tier}");
                        }
                        else
                        {
                            Assert.GreaterOrEqual(tree.Scale, spec.MinScale - 1e-5f, $"seed {seed}, {tier}");
                            Assert.LessOrEqual(tree.Scale, spec.MaxScale + 1e-5f, $"seed {seed}, {tier}");
                        }

                        Assert.LessOrEqual(tree.Scale, 1f, $"seed {seed}, {tier}: upscaled");
                    }
                }
            }
        }

        [Test]
        public void Generate_TallShare()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var trees = ForestLayout.Generate(seed);
                foreach (var tier in DepthTiers)
                {
                    var group = Tier(trees, tier);
                    int tall = group.Count(t => t.Variant == ForestLayout.TallVariant);
                    float share = (float)tall / group.Count;
                    Assert.GreaterOrEqual(share, 0.15f, $"seed {seed}, {tier}");
                    Assert.LessOrEqual(share, 0.25f, $"seed {seed}, {tier}");
                }
            }
        }

        [Test]
        public void Generate_EveryTierUsesAllVariants()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var trees = ForestLayout.Generate(seed);
                foreach (var tier in DepthTiers)
                {
                    var group = Tier(trees, tier);
                    var seen = new HashSet<int>();
                    bool sawMirror = false;
                    bool sawNoMirror = false;
                    foreach (var tree in group)
                    {
                        seen.Add(tree.Variant);
                        if (tree.Mirror) sawMirror = true;
                        else sawNoMirror = true;
                    }

                    Assert.AreEqual(ForestLayout.VariantCount, seen.Count, $"seed {seed}, {tier}");
                    for (int variant = 0; variant < ForestLayout.VariantCount; variant++)
                    {
                        Assert.IsTrue(seen.Contains(variant), $"seed {seed}, {tier} missing variant {variant}");
                    }

                    Assert.IsTrue(sawMirror, $"seed {seed}, {tier} never mirrored");
                    Assert.IsTrue(sawNoMirror, $"seed {seed}, {tier} always mirrored");
                }
            }
        }

        [Test]
        public void Generate_NeighboursDifferByFifteenPercent()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var trees = ForestLayout.Generate(seed);
                foreach (var tier in new[] { TreeTier.Deep, TreeTier.Far, TreeTier.Middle, TreeTier.Near })
                {
                    var group = SortedByX(Tier(trees, tier));
                    for (int i = 1; i < group.Count; i++)
                    {
                        float h1 = Height(group[i - 1]);
                        float h2 = Height(group[i]);
                        float diff = Math.Abs(h1 - h2) / Math.Max(h1, h2);
                        Assert.GreaterOrEqual(diff, 0.15f, $"seed {seed}, {tier}, x {group[i].X}");
                    }
                }
            }
        }

        [Test]
        public void Generate_NoThreeInARowLevel()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var trees = ForestLayout.Generate(seed);
                foreach (var tier in new[] { TreeTier.Deep, TreeTier.Far, TreeTier.Middle, TreeTier.Near })
                {
                    var group = SortedByX(Tier(trees, tier));
                    for (int i = 0; i + 2 < group.Count; i++)
                    {
                        float[] heights = { Height(group[i]), Height(group[i + 1]), Height(group[i + 2]) };
                        float max = heights.Max();
                        float min = heights.Min();
                        Assert.Greater(max / min, 1.05f, $"seed {seed}, {tier}: three in a row level");
                    }
                }
            }
        }

        [Test]
        public void Generate_XSpreadHasNoWideGaps()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var trees = ForestLayout.Generate(seed);
                foreach (var tier in DepthTiers)
                {
                    var xs = SortedByX(Tier(trees, tier)).Select(t => t.X).ToList();
                    Assert.LessOrEqual(xs.First(), -9.0f, $"seed {seed}, {tier}");
                    Assert.GreaterOrEqual(xs.Last(), 9.0f, $"seed {seed}, {tier}");
                    foreach (float x in xs)
                    {
                        Assert.GreaterOrEqual(x, -9.8f - 1e-5f, $"seed {seed}, {tier}");
                        Assert.LessOrEqual(x, 9.8f + 1e-5f, $"seed {seed}, {tier}");
                    }

                    for (int i = 1; i < xs.Count; i++)
                    {
                        Assert.LessOrEqual(xs[i] - xs[i - 1], 2.5f + 1e-5f, $"seed {seed}, {tier}");
                    }
                }
            }
        }

        [Test]
        public void Generate_NearTreesAtFixedSpots()
        {
            var near = Tier(ForestLayout.Generate(7), TreeTier.Near);
            Assert.AreEqual(4, near.Count);
            float[] expectedX = { -9.4f, -8.5f, 8.4f, 9.3f };
            float[] expectedY = { -3.2f, -1.9f, -3.0f, -1.8f };
            int[] expectedVariant = { 3, 0, 4, 1 };
            bool[] expectedMirror = { false, true, false, true };
            for (int i = 0; i < near.Count; i++)
            {
                Assert.AreEqual(expectedX[i], near[i].X, 1e-5f, $"near tree {i}");
                Assert.AreEqual(expectedY[i], near[i].Y, 1e-5f, $"near tree {i}");
                Assert.AreEqual(expectedVariant[i], near[i].Variant, $"near tree {i}");
                Assert.AreEqual(1f, near[i].Scale, 1e-5f, $"near tree {i}");
                Assert.AreEqual(expectedMirror[i], near[i].Mirror, $"near tree {i}");
            }
        }

        [Test]
        public void Generate_AvoidsExclusionZones()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var trees = ForestLayout.Generate(seed);
                foreach (var tier in DepthTiers)
                {
                    foreach (var tree in Tier(trees, tier))
                    {
                        string where = $"seed {seed}, {tier} tree at ({tree.X}, {tree.Y})";

                        foreach (var section in Buildings)
                        {
                            var (sx, sy) = CampLayout.SectionPosition(section);
                            Assert.IsFalse(RectOverlapsRect(tree.X, tree.Y, TreeHalfWidth, TreeHalfDepth,
                                sx - CampLayout.SectionHalfWidth, sx + CampLayout.SectionHalfWidth,
                                sy - CampLayout.SectionHalfDepth, sy + CampLayout.SectionHalfDepth),
                                $"{where} overlaps {section}");
                        }

                        Assert.IsFalse(RectOverlapsCircle(tree.X, tree.Y, TreeHalfWidth, TreeHalfDepth,
                            CampLayout.FireX, CampLayout.FireY, CampLayout.FireRadius), $"{where} overlaps the fire");

                        Assert.IsFalse(RectOverlapsCircle(tree.X, tree.Y, TreeHalfWidth, TreeHalfDepth,
                            CampLayout.LanternLeftX, CampLayout.LanternY, CampLayout.LanternRadius), $"{where} overlaps the left lantern");

                        Assert.IsFalse(RectOverlapsCircle(tree.X, tree.Y, TreeHalfWidth, TreeHalfDepth,
                            CampLayout.LanternRightX, CampLayout.LanternY, CampLayout.LanternRadius), $"{where} overlaps the right lantern");

                        Assert.IsFalse(RectOverlapsRect(tree.X, tree.Y, TreeHalfWidth, TreeHalfDepth, 6f, 10f, -5.6f, -4f),
                            $"{where} overlaps the Climb button");

                        Assert.IsFalse(RectOverlapsRect(tree.X, tree.Y, TreeHalfWidth, TreeHalfDepth, -10f, -6f, 4.6f, 5.6f),
                            $"{where} overlaps the Back button");
                    }
                }
            }
        }

        [Test]
        public void ArtHeight_Values()
        {
            Assert.AreEqual(2.0f, ForestLayout.ArtHeight(0), 1e-5f);
            Assert.AreEqual(2.0f, ForestLayout.ArtHeight(1), 1e-5f);
            Assert.AreEqual(2.0f, ForestLayout.ArtHeight(2), 1e-5f);
            Assert.AreEqual(2.5f, ForestLayout.ArtHeight(ForestLayout.TallVariant), 1e-5f);
            Assert.AreEqual(1.5f, ForestLayout.ArtHeight(ForestLayout.ShortVariant), 1e-5f);
            Assert.AreEqual(5, ForestLayout.VariantCount);
            Assert.Throws<ArgumentOutOfRangeException>(() => ForestLayout.ArtHeight(5));
            Assert.Throws<ArgumentOutOfRangeException>(() => ForestLayout.ArtHeight(-1));
        }

        private static List<TreePlacement> SortedByX(List<TreePlacement> trees)
        {
            var sorted = new List<TreePlacement>(trees);
            sorted.Sort((a, b) => a.X.CompareTo(b.X));
            return sorted;
        }

        private static TreeTier[] GroupedTiers(IReadOnlyList<TreePlacement> trees)
        {
            var tiers = new List<TreeTier>();
            foreach (var tree in trees)
            {
                if (tiers.Count == 0 || tiers[tiers.Count - 1] != tree.Tier)
                    tiers.Add(tree.Tier);
            }

            return tiers.ToArray();
        }

        private static bool RectOverlapsRect(float cx, float cy, float hw, float hd, float minX, float maxX, float minY, float maxY)
        {
            return cx + hw > minX && cx - hw < maxX && cy + hd > minY && cy - hd < maxY;
        }

        private static bool RectOverlapsCircle(float cx, float cy, float hw, float hd, float circleX, float circleY, float radius)
        {
            float nearestX = Math.Max(cx - hw, Math.Min(circleX, cx + hw));
            float nearestY = Math.Max(cy - hd, Math.Min(circleY, cy + hd));
            float dx = circleX - nearestX;
            float dy = circleY - nearestY;
            return Math.Sqrt(dx * dx + dy * dy) < radius;
        }
    }
}
