using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public class CampLayoutTests
    {
        [Test]
        public void Contains_Center_True()
        {
            Assert.IsTrue(CampLayout.Contains(0f, 0f));
        }

        [Test]
        public void Contains_Corners_True()
        {
            Assert.IsTrue(CampLayout.Contains(-7.5f, -3.5f));
            Assert.IsTrue(CampLayout.Contains(7.5f, 3.5f));
        }

        [Test]
        public void Contains_JustOutsideX_False()
        {
            Assert.IsFalse(CampLayout.Contains(7.51f, 0f));
            Assert.IsFalse(CampLayout.Contains(-7.51f, 0f));
        }

        [Test]
        public void Contains_JustOutsideY_False()
        {
            Assert.IsFalse(CampLayout.Contains(0f, 3.51f));
            Assert.IsFalse(CampLayout.Contains(0f, -3.51f));
        }

        [Test]
        public void ContainsFootprint_TouchingEdge_True()
        {
            Assert.IsTrue(CampLayout.Contains(6.5f, 2.5f, 1f, 1f));
        }

        [Test]
        public void ContainsFootprint_PokingOut_False()
        {
            Assert.IsFalse(CampLayout.Contains(6.6f, 0f, 1f, 0.5f));
        }

        [Test]
        public void ContainsFootprint_ZeroHalfSizes_SameAsPoint()
        {
            Assert.IsTrue(CampLayout.Contains(7.5f, 3.5f, 0f, 0f));
            Assert.IsFalse(CampLayout.Contains(7.6f, 0f, 0f, 0f));
        }

        [Test]
        public void Sections_AllInsidePatch()
        {
            Assert.IsTrue(CampLayout.Contains(-5f, 1.8f, CampLayout.SectionHalfWidth, CampLayout.SectionHalfDepth));
            Assert.IsTrue(CampLayout.Contains(5f, 1.8f, CampLayout.SectionHalfWidth, CampLayout.SectionHalfDepth));
            Assert.IsTrue(CampLayout.Contains(-1.5f, -2.2f, CampLayout.SectionHalfWidth, CampLayout.SectionHalfDepth));
            Assert.IsTrue(CampLayout.Contains(2.5f, -2.2f, CampLayout.SectionHalfWidth, CampLayout.SectionHalfDepth));
        }
    }
}