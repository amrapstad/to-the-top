using System;

namespace Game.Core
{
    public static class GlowPulse
    {
        public static float Intensity(float time, float period, float phase, float min, float max)
        {
            if (period <= 0f)
                throw new ArgumentOutOfRangeException(nameof(period));

            var wave = 0.5f + 0.5f * (float)Math.Sin(2.0 * Math.PI * (time / period + phase));
            var result = min + (max - min) * wave;

            return Math.Clamp(result, Math.Min(min, max), Math.Max(min, max));
        }
    }
}