using Game.Core;
using Game.EditorTools.SceneBuilding;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>The AtmosphereKit presets follow .agent/guides/particles.md.</summary>
    [TestFixture]
    public class AtmosphereKitPresetTests
    {
        private GameObject _root;
        private Texture2D _texture;
        private Sprite _sprite;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("PresetTestRoot");
            _texture = new Texture2D(4, 4);
            _sprite = Sprite.Create(_texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 32f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_sprite);
            Object.DestroyImmediate(_texture);
        }

        [Test]
        public void SmokeBand_IsCrispLitAndWithinBudget()
        {
            var ps = AtmosphereKit.SmokeBand(_root.transform, "DeepSmoke", -0.05f, SortingOrders.DeepSmoke,
                                             _sprite, new Color(0.5f, 0.55f, 0.85f), 0.22f);
            var main = ps.main;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            Assert.AreEqual(54, main.maxParticles);
            Assert.AreEqual(3.6f, ps.emission.rateOverTime.constant, 1e-4f);
            Assert.AreEqual(0f, main.startRotation.constant, "never rotated");
            Assert.IsFalse(ps.rotationOverLifetime.enabled, "never rotated");
            Assert.AreEqual(0.5f, renderer.flip.x, 1e-4f, "half mirrored");
            Assert.AreEqual(ParticleSystemSimulationSpace.World, main.simulationSpace);
            Assert.AreEqual(SortingOrders.DeepSmoke, renderer.sortingOrder);
            StringAssert.Contains("Lit", renderer.sharedMaterial.name);
            StringAssert.DoesNotContain("Unlit", renderer.sharedMaterial.name);
            Assert.AreEqual(new Vector3(24f, 0.5f, 0f), ps.shape.scale);
        }

        [Test]
        public void SmokeBand_DensityScalesWithWidth()
        {
            var ps = AtmosphereKit.SmokeBand(_root.transform, "Half", 0f, SortingOrders.MiddleSmoke,
                                             _sprite, Color.white, 0.2f, width: 12f);
            Assert.AreEqual(27, ps.main.maxParticles);
            Assert.AreEqual(1.8f, ps.emission.rateOverTime.constant, 1e-4f);
        }

        [Test]
        public void Wisps_AreUnlitWholePixelsAndKeepTheirHue()
        {
            var ps = AtmosphereKit.Wisps(_root.transform, "BackWisps", new Vector2(0f, 0.2f), new Vector2(19f, 2.4f),
                                         28, SortingOrders.BackWisps, _sprite);
            var main = ps.main;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            Assert.AreEqual(28, main.maxParticles);
            Assert.AreEqual(4f / 32f, main.startSize.constantMin, 1e-5f);
            Assert.AreEqual(8f / 32f, main.startSize.constantMax, 1e-5f);
            Assert.AreEqual(0f, main.startRotation.constant);
            Assert.AreEqual(ParticleSystemGradientMode.RandomColor, main.startColor.mode);
            StringAssert.Contains("Unlit", renderer.sharedMaterial.name);
            Assert.AreEqual(SortingOrders.BackWisps, renderer.sortingOrder);
        }

        [Test]
        public void WispColours_MixAndHdrLimit()
        {
            var keys = AtmosphereKit.WispColours().colorKeys;
            Assert.AreEqual(3, keys.Length);
            Assert.AreEqual(0.6f, keys[0].time, 1e-4f, "teal 60 %");
            Assert.AreEqual(0.9f, keys[1].time, 1e-4f, "violet 30 %");
            Assert.AreEqual(1.0f, keys[2].time, 1e-4f, "green 10 %");
            foreach (var k in keys)
                Assert.LessOrEqual(k.color.maxColorComponent, AtmosphereKit.MaxHueHdr + 1e-4f);
        }

        [Test]
        public void GroundShadow_SitsJustBehindItsOwner()
        {
            var tree = new GameObject("Tree");
            tree.transform.SetParent(_root.transform, false);
            tree.transform.position = new Vector3(2f, -1.2f, 0f);
            var owner = tree.AddComponent<SpriteRenderer>();
            owner.sortingOrder = SortingOrders.MiddleTrees;

            var shadow = AtmosphereKit.AddGroundShadow(owner, _sprite, 1.0f, 0.35f);
            Assert.AreEqual(SortingOrders.MiddleTrees, shadow.sortingOrder);
            Assert.Greater(shadow.transform.position.y, tree.transform.position.y, "drawn behind (Y-sort)");
            Assert.AreEqual(0.35f, shadow.color.a, 1e-4f);
            Assert.AreEqual(1.0f, shadow.bounds.size.x, 1e-3f);
        }
    }
}
