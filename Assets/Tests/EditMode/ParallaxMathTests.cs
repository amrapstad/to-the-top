using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public class ParallaxMathTests
    {
        private const float Delta = 0.00001f;

        [Test]
        public void Offset_Centered_IsZero()
        {
            Assert.AreEqual(0f, ParallaxMath.Offset(0f, 1f, 0.3f), Delta);
        }

        [Test]
        public void Offset_MouseRight_ShiftsOpposite()
        {
            Assert.AreEqual(-0.3f, ParallaxMath.Offset(1f, 1f, 0.3f), Delta);
        }

        [Test]
        public void Offset_MouseLeft_ShiftsPositive()
        {
            Assert.AreEqual(0.3f, ParallaxMath.Offset(-1f, 1f, 0.3f), Delta);
        }

        [Test]
        public void Offset_HalfDepth()
        {
            Assert.AreEqual(-0.15f, ParallaxMath.Offset(1f, 0.5f, 0.3f), Delta);
        }

        [Test]
        public void Offset_HalfMouse()
        {
            Assert.AreEqual(-0.15f, ParallaxMath.Offset(0.5f, 1f, 0.3f), Delta);
        }

        [Test]
        public void Offset_ClampsHigh()
        {
            Assert.AreEqual(-0.3f, ParallaxMath.Offset(5f, 1f, 0.3f), Delta);
        }

        [Test]
        public void Offset_ClampsLow()
        {
            Assert.AreEqual(0.3f, ParallaxMath.Offset(-5f, 1f, 0.3f), Delta);
        }

        [Test]
        public void Offset_ZeroDepth_IsZero()
        {
            Assert.AreEqual(0f, ParallaxMath.Offset(1f, 0f, 0.3f), Delta);
        }
    }
}