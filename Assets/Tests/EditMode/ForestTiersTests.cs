using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public class ForestTiersTests
    {
        [Test]
        public void Get_Deep()
        {
            var tier = ForestTiers.Get(TreeTier.Deep);
            Assert.AreEqual(24, tier.Count);
            Assert.AreEqual(-0.05f, tier.MinY);
            Assert.AreEqual(0.25f, tier.MaxY);
            Assert.AreEqual(0.25f, tier.MinScale);
            Assert.AreEqual(0.43f, tier.MaxScale);
            Assert.AreEqual(0.60f, tier.TallScale);
            Assert.AreEqual(SortingOrders.DeepTrees, tier.Order);
            Assert.AreEqual(-13, tier.Order);
            Assert.AreEqual(0.28f, tier.TintR);
            Assert.AreEqual(0.31f, tier.TintG);
            Assert.AreEqual(0.52f, tier.TintB);
        }

        [Test]
        public void Get_Far()
        {
            var tier = ForestTiers.Get(TreeTier.Far);
            Assert.AreEqual(20, tier.Count);
            Assert.AreEqual(-0.6f, tier.MinY);
            Assert.AreEqual(-0.25f, tier.MaxY);
            Assert.AreEqual(0.38f, tier.MinScale);
            Assert.AreEqual(0.58f, tier.MaxScale);
            Assert.AreEqual(0.78f, tier.TallScale);
            Assert.AreEqual(SortingOrders.FarTrees, tier.Order);
            Assert.AreEqual(-11, tier.Order);
            Assert.AreEqual(0.40f, tier.TintR);
            Assert.AreEqual(0.43f, tier.TintG);
            Assert.AreEqual(0.66f, tier.TintB);
        }

        [Test]
        public void Get_Middle()
        {
            var tier = ForestTiers.Get(TreeTier.Middle);
            Assert.AreEqual(11, tier.Count);
            Assert.AreEqual(-1.3f, tier.MinY);
            Assert.AreEqual(-1.1f, tier.MaxY);
            Assert.AreEqual(0.58f, tier.MinScale);
            Assert.AreEqual(0.80f, tier.MaxScale);
            Assert.AreEqual(1.0f, tier.TallScale);
            Assert.AreEqual(SortingOrders.MiddleTrees, tier.Order);
            Assert.AreEqual(-8, tier.Order);
            Assert.AreEqual(0.60f, tier.TintR);
            Assert.AreEqual(0.62f, tier.TintG);
            Assert.AreEqual(0.80f, tier.TintB);
        }

        [Test]
        public void Get_Near()
        {
            var tier = ForestTiers.Get(TreeTier.Near);
            Assert.AreEqual(4, tier.Count);
            Assert.AreEqual(-3.2f, tier.MinY);
            Assert.AreEqual(-1.8f, tier.MaxY);
            Assert.AreEqual(1f, tier.MinScale);
            Assert.AreEqual(1f, tier.MaxScale);
            Assert.AreEqual(1f, tier.TallScale);
            Assert.AreEqual(SortingOrders.Props, tier.Order);
            Assert.AreEqual(1, tier.Order);
            Assert.AreEqual(1f, tier.TintR);
            Assert.AreEqual(1f, tier.TintG);
            Assert.AreEqual(1f, tier.TintB);
        }

        [Test]
        public void TotalCount_IsSumOfTiers()
        {
            int sum = 0;
            foreach (TreeTier tier in new[] { TreeTier.Deep, TreeTier.Far, TreeTier.Middle, TreeTier.Near })
            {
                sum += ForestTiers.Get(tier).Count;
            }
            Assert.AreEqual(59, sum);
            Assert.AreEqual(ForestTiers.TotalCount, sum);
        }

        [Test]
        public void NearSpots()
        {
            CollectionAssert.AreEqual(new[] { -9.4f, -8.5f, 8.4f, 9.3f }, ForestTiers.NearX);
            CollectionAssert.AreEqual(new[] { -3.2f, -1.9f, -3.0f, -1.8f }, ForestTiers.NearY);
            CollectionAssert.AreEqual(new[] { 3, 0, 4, 1 }, ForestTiers.NearVariant);
            CollectionAssert.AreEqual(new[] { false, true, false, true }, ForestTiers.NearMirror);
        }

        [Test]
        public void Get_InvalidTier_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ForestTiers.Get((TreeTier)99));
        }
    }
}