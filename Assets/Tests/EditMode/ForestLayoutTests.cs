using System;
using System.Collections.Generic;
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

        [Test]
        public void Generate_ReturnsExactCount()
        {
            Assert.AreEqual(40, ForestLayout.Generate(7, 40).Count);
            Assert.AreEqual(0, ForestLayout.Generate(7, 0).Count);
            Assert.AreEqual(1, ForestLayout.Generate(7, 1).Count);
        }

        [Test]
        public void Generate_NegativeCount_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ForestLayout.Generate(7, -1));
        }

        [Test]
        public void Generate_SameSeed_Identical()
        {
            var first = ForestLayout.Generate(7, 40);
            var second = ForestLayout.Generate(7, 40);
            Assert.AreEqual(first.Count, second.Count);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].X, second[i].X, $"X of tree {i}");
                Assert.AreEqual(first[i].Y, second[i].Y, $"Y of tree {i}");
                Assert.AreEqual(first[i].Variant, second[i].Variant, $"Variant of tree {i}");
                Assert.AreEqual(first[i].Detail, second[i].Detail, $"Detail of tree {i}");
            }
        }

        [Test]
        public void Generate_DifferentSeeds_Differ()
        {
            var first = ForestLayout.Generate(7, 40);
            var second = ForestLayout.Generate(8, 40);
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
        public void Generate_VariantsAndDetailInRange()
        {
            var trees = ForestLayout.Generate(7, 60);
            Assert.AreEqual(60, trees.Count);
            foreach (var tree in trees)
            {
                Assert.GreaterOrEqual(tree.Variant, 0);
                Assert.LessOrEqual(tree.Variant, 5);
                Assert.GreaterOrEqual(tree.Detail, 0f);
                Assert.LessOrEqual(tree.Detail, 1f);
            }
        }

        [Test]
        public void Generate_Count60_AllSixVariantsAppear()
        {
            for (int seed = 1; seed <= 5; seed++)
            {
                var seen = new HashSet<int>();
                foreach (var tree in ForestLayout.Generate(seed, 60))
                {
                    seen.Add(tree.Variant);
                }

                Assert.AreEqual(6, seen.Count, $"seed {seed}");
                for (int variant = 0; variant < ForestLayout.VariantCount; variant++)
                {
                    Assert.IsTrue(seen.Contains(variant), $"seed {seed} missing variant {variant}");
                }
            }
        }

        [Test]
        public void Generate_DetailIsClampedLinearInY()
        {
            foreach (var tree in ForestLayout.Generate(7, 60))
            {
                float expected = Math.Max(0f, Math.Min(1f, (3.5f - tree.Y) / 4.5f));
                Assert.AreEqual(expected, tree.Detail, 1e-5f, $"Y {tree.Y}");
            }
        }

        [Test]
        public void Generate_DetailNonIncreasingInY()
        {
            var trees = new List<TreePlacement>(ForestLayout.Generate(7, 60));
            trees.Sort((a, b) => a.Y.CompareTo(b.Y));
            for (int i = 1; i < trees.Count; i++)
            {
                Assert.LessOrEqual(trees[i].Detail, trees[i - 1].Detail + 1e-6f, $"Y {trees[i].Y}");
            }
        }

        [Test]
        public void Generate_VariantMatchesDetail()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                foreach (var tree in ForestLayout.Generate(seed, 40))
                {
                    if (tree.Variant == 0 || tree.Variant == 1)
                    {
                        Assert.Less(tree.Detail, 0.4f, $"seed {seed} far variant {tree.Variant}");
                    }
                    else if (tree.Variant == 2 || tree.Variant == 3)
                    {
                        Assert.GreaterOrEqual(tree.Detail, 0.3f, $"seed {seed} mid variant {tree.Variant}");
                        Assert.LessOrEqual(tree.Detail, 0.7f, $"seed {seed} mid variant {tree.Variant}");
                    }
                    else
                    {
                        Assert.GreaterOrEqual(tree.Detail, 0.6f, $"seed {seed} near variant {tree.Variant}");
                    }
                }
            }
        }

        [Test]
        public void Generate_StaysInsideTheView()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                foreach (var tree in ForestLayout.Generate(seed, 40))
                {
                    Assert.GreaterOrEqual(tree.X, -10f, $"seed {seed}");
                    Assert.LessOrEqual(tree.X, 10f, $"seed {seed}");
                    Assert.GreaterOrEqual(tree.Y, -5.5f, $"seed {seed}");
                    Assert.LessOrEqual(tree.Y, 3.5f, $"seed {seed}");
                }
            }
        }

        [Test]
        public void Generate_AvoidsExclusionZones()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var trees = ForestLayout.Generate(seed, 40);
                for (int i = 0; i < trees.Count; i++)
                {
                    var tree = trees[i];
                    string where = $"seed {seed}, tree {i} at ({tree.X}, {tree.Y})";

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