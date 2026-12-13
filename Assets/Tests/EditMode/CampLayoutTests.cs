using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public class CampLayoutTests
    {
        private static readonly CampSection[] Buildings =
            { CampSection.Blacksmith, CampSection.Storage, CampSection.Kitchen, CampSection.Barracks };

        [Test]
        public void Contains_Inside_True()
        {
            Assert.IsTrue(CampLayout.Contains(0f, -3.5f));
            Assert.IsTrue(CampLayout.Contains(CampLayout.FireX, CampLayout.FireY));
        }

        [Test]
        public void Contains_Corners_True()
        {
            Assert.IsTrue(CampLayout.Contains(-7.5f, -5.5f));
            Assert.IsTrue(CampLayout.Contains(7.5f, -1.5f));
        }

        [Test]
        public void Contains_JustOutside_False()
        {
            Assert.IsFalse(CampLayout.Contains(7.51f, -3f));
            Assert.IsFalse(CampLayout.Contains(-7.51f, -3f));
            Assert.IsFalse(CampLayout.Contains(0f, -1.49f));
            Assert.IsFalse(CampLayout.Contains(0f, -5.51f));
        }

        [Test]
        public void Contains_UpperScreen_False()
        {
            // The cave wall above the floor is not ground.
            Assert.IsFalse(CampLayout.Contains(0f, 0f));
            Assert.IsFalse(CampLayout.Contains(0f, 4f));
        }

        [Test]
        public void ContainsFootprint_TouchingEdge_True()
        {
            Assert.IsTrue(CampLayout.Contains(6.5f, -2.0f, 1f, 0.5f));
        }

        [Test]
        public void ContainsFootprint_PokingOut_False()
        {
            Assert.IsFalse(CampLayout.Contains(6.6f, -3f, 1f, 0.5f));
            Assert.IsFalse(CampLayout.Contains(0f, -1.9f, 1f, 0.5f));
        }

        [Test]
        public void ContainsFootprint_ZeroHalfSizes_SameAsPoint()
        {
            Assert.IsTrue(CampLayout.Contains(7.5f, -1.5f, 0f, 0f));
            Assert.IsFalse(CampLayout.Contains(7.6f, -3f, 0f, 0f));
        }

        [Test]
        public void SectionPositions_ExactValues()
        {
            Assert.AreEqual((-4.5f, -2.0f), CampLayout.SectionPosition(CampSection.Blacksmith));
            Assert.AreEqual((4.5f, -2.0f), CampLayout.SectionPosition(CampSection.Storage));
            Assert.AreEqual((-2.5f, -4.6875f), CampLayout.SectionPosition(CampSection.Kitchen));
            Assert.AreEqual((2.5f, -4.6875f), CampLayout.SectionPosition(CampSection.Barracks));
        }

        [Test]
        public void Sections_AllInsidePatch()
        {
            foreach (var s in Buildings)
            {
                var (x, y) = CampLayout.SectionPosition(s);
                Assert.IsTrue(CampLayout.Contains(x, y, CampLayout.SectionHalfWidth, CampLayout.SectionHalfDepth), s.ToString());
            }
        }

        [Test]
        public void Sections_DontOverlapEachOtherOrTheFire()
        {
            for (var i = 0; i < Buildings.Length; i++)
            {
                var (x, y) = CampLayout.SectionPosition(Buildings[i]);
                Assert.IsTrue(Math.Abs(x - CampLayout.FireX) >= 2 * CampLayout.SectionHalfWidth
                              || Math.Abs(y - CampLayout.FireY) >= 2 * CampLayout.SectionHalfDepth, Buildings[i] + " vs fire");
                for (var j = i + 1; j < Buildings.Length; j++)
                {
                    var (x2, y2) = CampLayout.SectionPosition(Buildings[j]);
                    Assert.IsTrue(Math.Abs(x - x2) >= 2 * CampLayout.SectionHalfWidth
                                  || Math.Abs(y - y2) >= 2 * CampLayout.SectionHalfDepth, Buildings[i] + " vs " + Buildings[j]);
                }
            }
        }

        [Test]
        public void Barracks_ClearOfClimbButton()
        {
            // Climb button: 400 x 100 at (700, -480) on the 1920 x 1080 canvas = x 5.17..9.33 units.
            var (x, _) = CampLayout.SectionPosition(CampSection.Barracks);
            Assert.Less(x + 1.25f, 5.17f); // 80 px wide building = 2.5 units
        }

        [Test]
        public void Lanterns_StandOnThePatch()
        {
            Assert.IsTrue(CampLayout.Contains(CampLayout.LanternLeftX, CampLayout.LanternY));
            Assert.IsTrue(CampLayout.Contains(CampLayout.LanternRightX, CampLayout.LanternY));
        }

        [Test]
        public void Lanterns_AreMirrored()
        {
            Assert.AreEqual(CampLayout.LanternLeftX, -CampLayout.LanternRightX);
        }

        [Test]
        public void FireAndLanternRadii()
        {
            Assert.AreEqual(1.0f, CampLayout.FireRadius);
            Assert.AreEqual(0.5f, CampLayout.LanternRadius);
        }

        [Test]
        public void SectionPosition_ClimbTower_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CampLayout.SectionPosition(CampSection.ClimbTower));
        }
    }
}
