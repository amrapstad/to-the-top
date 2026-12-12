using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public class FlickerTests
    {
        [Test]
        public void Noise_StaysWithinZeroAndOne()
        {
            for (var k = -500; k < 2000; k++)
            {
                var n = Flicker.Noise(k * 0.037f, 3);
                Assert.That(n, Is.InRange(0f, 1f), "t=" + k * 0.037f);
            }
        }

        [Test]
        public void Noise_SameSeedAndTime_SameValue()
        {
            Assert.AreEqual(Flicker.Noise(12.34f, 5), Flicker.Noise(12.34f, 5));
        }

        [Test]
        public void Noise_DifferentSeeds_Differ()
        {
            var same = 0;
            for (var k = 0; k < 50; k++)
                if (Math.Abs(Flicker.Noise(k + 0.5f, 1) - Flicker.Noise(k + 0.5f, 2)) < 1e-6f) same++;
            Assert.Less(same, 3);
        }

        [Test]
        public void Noise_IsSmooth()
        {
            // A step of 0.01 never jumps by more than 0.02: no pops in the light.
            for (var k = 0; k < 1000; k++)
            {
                var t = k * 0.01f;
                Assert.Less(Math.Abs(Flicker.Noise(t + 0.01f, 9) - Flicker.Noise(t, 9)), 0.02f, "t=" + t);
            }
        }

        [Test]
        public void Noise_ActuallyVaries()
        {
            float min = 1f, max = 0f;
            for (var k = 0; k < 200; k++)
            {
                var n = Flicker.Noise(k * 0.25f, 4);
                min = Math.Min(min, n);
                max = Math.Max(max, n);
            }
            Assert.Greater(max - min, 0.5f);
        }

        [Test]
        public void Value_StaysWithinAmount()
        {
            for (var k = 0; k < 3000; k++)
            {
                var v = Flicker.Value(k * 0.013f, 11, 6f, 1.8f, 0.2f);
                Assert.That(v, Is.InRange(1.8f * 0.8f - 1e-4f, 1.8f * 1.2f + 1e-4f));
            }
        }

        [Test]
        public void Value_ZeroAmount_IsConstant()
        {
            Assert.AreEqual(1.8f, Flicker.Value(3.7f, 11, 6f, 1.8f, 0f), 1e-6f);
            Assert.AreEqual(1.8f, Flicker.Value(99f, 2, 6f, 1.8f, 0f), 1e-6f);
        }

        [Test]
        public void Value_ZeroSpeed_IsConstantOverTime()
        {
            Assert.AreEqual(Flicker.Value(0f, 4, 0f, 1f, 0.3f), Flicker.Value(50f, 4, 0f, 1f, 0.3f), 1e-6f);
        }

        [Test]
        public void Value_BadArguments_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Flicker.Value(0f, 1, -1f, 1f, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => Flicker.Value(0f, 1, 1f, 1f, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => Flicker.Value(0f, 1, 1f, 1f, 1.5f));
        }
    }
}
