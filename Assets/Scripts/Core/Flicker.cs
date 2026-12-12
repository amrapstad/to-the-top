using System;

namespace Game.Core
{
    /// <summary>
    /// Natural-looking flicker for fire and lantern light: smooth random noise, the same for the
    /// same seed and time (so tests and replays are deterministic).
    /// </summary>
    public static class Flicker
    {
        /// <summary>Smooth noise in [0, 1]: random values at whole numbers of t, eased in between.</summary>
        public static float Noise(float t, int seed)
        {
            var i = (int)Math.Floor(t);
            var f = t - i;
            var ease = f * f * (3f - 2f * f);
            var a = Hash(i, seed);
            var b = Hash(i + 1, seed);
            return a + (b - a) * ease;
        }

        /// <summary>
        /// baseValue varied by up to +-amount (a fraction, e.g. 0.15 = 15 %) at roughly `speed`
        /// changes per second. Two layers of noise: a slow swell plus a quick flutter.
        /// </summary>
        public static float Value(float time, int seed, float speed, float baseValue, float amount)
        {
            if (speed < 0f) throw new ArgumentOutOfRangeException(nameof(speed));
            if (amount < 0f || amount > 1f) throw new ArgumentOutOfRangeException(nameof(amount));
            var slow = Noise(time * speed * 0.35f, seed);
            var fast = Noise(time * speed, seed + 7919);
            var wave = (slow * 0.6f + fast * 0.4f) * 2f - 1f; // [-1, 1]
            return baseValue * (1f + amount * wave);
        }

        private static float Hash(int i, int seed)
        {
            unchecked
            {
                var n = (uint)(i * 374761393 + seed * 668265263);
                n = (n ^ (n >> 13)) * 1274126177u;
                n ^= n >> 16;
                return (n & 0xFFFF) / 65535f;
            }
        }
    }
}
