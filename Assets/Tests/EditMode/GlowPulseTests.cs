using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public class GlowPulseTests
    {
        [Test]
        public void Intensity_AtTimeZero_IsMidpoint()
        {
            Assert.AreEqual(2f, GlowPulse.Intensity(0f, 2f, 0f, 1f, 3f), 1e-4f);
        }

        [Test]
        public void Intensity_AtQuarterPeriod_IsMax()
        {
            Assert.AreEqual(3f, GlowPulse.Intensity(0.5f, 2f, 0f, 1f, 3f), 1e-4f);
        }

        [Test]
        public void Intensity_AtThreeQuarterPeriod_IsMin()
        {
            Assert.AreEqual(1f, GlowPulse.Intensity(1.5f, 2f, 0f, 1f, 3f), 1e-4f);
        }

        [Test]
        public void Intensity_RepeatsEveryPeriod()
        {
            var expected = GlowPulse.Intensity(0.3f, 2f, 0f, 1f, 3f);
            Assert.AreEqual(expected, GlowPulse.Intensity(2.3f, 2f, 0f, 1f, 3f), 1e-3f);
            Assert.AreEqual(expected, GlowPulse.Intensity(4.3f, 2f, 0f, 1f, 3f), 1e-3f);
        }

        [Test]
        public void Intensity_PhaseOffset_ShiftsWave()
        {
            Assert.AreEqual(3f, GlowPulse.Intensity(0f, 2f, 0.25f, 1f, 3f), 1e-4f);
        }

        [Test]
        public void Intensity_PhaseOffset_DiffersFromNoPhase()
        {
            Assert.AreEqual(1f, GlowPulse.Intensity(0.5f, 2f, 0.5f, 1f, 3f), 1e-4f);
        }

        [Test]
        public void Intensity_StaysWithinBounds()
        {
            for (var i = 0; i <= 100; i++)
            {
                var t = i * 0.1f;
                var value = GlowPulse.Intensity(t, 1.7f, 0.3f, 0.2f, 0.8f);
                Assert.GreaterOrEqual(value, 0.2f);
                Assert.LessOrEqual(value, 0.8f);
            }
        }

        [Test]
        public void Intensity_MinEqualsMax_IsConstant()
        {
            Assert.AreEqual(5f, GlowPulse.Intensity(1.234f, 2f, 0.1f, 5f, 5f), 1e-4f);
        }

        [Test]
        public void Intensity_ZeroPeriod_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GlowPulse.Intensity(0f, 0f, 0f, 0f, 1f));
        }
    }
}