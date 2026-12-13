using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public class SortingOrdersTests
    {
        // Back to front, as in .agent/guides/layering.md.
        private static readonly int[] Stack =
        {
            SortingOrders.Void, SortingOrders.DeepTrees, SortingOrders.DeepSmoke, SortingOrders.FarTrees,
            SortingOrders.FogLayer, SortingOrders.BackPillars, SortingOrders.MiddleTrees,
            SortingOrders.MiddleSmoke, SortingOrders.FrontPillars, SortingOrders.BackWisps,
            SortingOrders.CaveGlows, SortingOrders.Floor, SortingOrders.Props, SortingOrders.GroundMist,
            SortingOrders.FrontSmoke, SortingOrders.SideWisps, SortingOrders.Sparks, SortingOrders.Bursts
        };

        [Test]
        public void Stack_IsStrictlyBackToFront()
        {
            for (var i = 1; i < Stack.Length; i++)
                Assert.Less(Stack[i - 1], Stack[i], $"slot {i - 1} must be behind slot {i}");
        }

        [Test]
        public void Stack_MatchesTheGuide()
        {
            CollectionAssert.AreEqual(
                new[] { -14, -13, -12, -11, -10, -9, -8, -7, -6, -5, -4, 0, 1, 3, 4, 5, 6, 10 }, Stack);
        }

        [Test]
        public void EverythingBehindTheFloor_IsNegative()
        {
            Assert.Less(SortingOrders.CaveGlows, SortingOrders.Floor);
            Assert.AreEqual(0, SortingOrders.Floor);
            Assert.Greater(SortingOrders.Props, SortingOrders.Floor);
        }

        [Test]
        public void StyleJsonDepthTiers_UseTheSameOrders()
        {
            // art-src/style.json "depth.tiers" (deep, far, middle, floor) must match the constants.
            var text = File.ReadAllText("art-src/style.json");
            var orders = Regex.Matches(text, "\"sorting_order\"\\s*:\\s*(-?\\d+)")
                              .Cast<Match>().Select(m => int.Parse(m.Groups[1].Value)).ToArray();
            CollectionAssert.AreEqual(
                new[] { SortingOrders.DeepTrees, SortingOrders.FarTrees, SortingOrders.MiddleTrees, SortingOrders.Props },
                orders);
        }

        [Test]
        public void GroupOutline_IsBehindGroupArt()
        {
            Assert.Less(SortingOrders.GroupOutline, SortingOrders.GroupArt);
        }
    }
}
