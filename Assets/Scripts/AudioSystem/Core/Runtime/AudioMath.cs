using UnityEngine;

namespace RD42.Audio
{
    public static class AudioMath
    {
        public const float MinDb = -80f;
        private const float MinLinear = 0.0001f;

        public static float LinearToDb(float linear)
            => linear <= MinLinear ? MinDb : 20f * Mathf.Log10(linear);

        public static float DbToLinear(float db)
            => db <= MinDb ? 0f : Mathf.Pow(10f, db / 20f);

        /// <summary>base ± a uniform random amount up to variance. Not clamped: callers clamp.</summary>
        public static float Vary(float baseValue, float variance, System.Random rng)
        {
            if (variance <= 0f) return baseValue;
            return baseValue + (float)(rng.NextDouble() * 2.0 - 1.0) * variance;
        }
    }
}
