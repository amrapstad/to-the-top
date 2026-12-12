using System;

namespace Game.Core
{
    /// <summary>Pure math for mouse parallax. Clamped here so Core never touches UnityEngine.</summary>
    public static class ParallaxMath
    {
        public static float Offset(float mouseNormalized, float depth, float maxShift)
        {
            float clamped = Math.Max(-1f, Math.Min(1f, mouseNormalized));
            return -clamped * depth * maxShift;
        }
    }
}