using System;

namespace SiegeBreaker.Core
{
    /// <summary>
    /// 결정적 RNG. 같은 seed → 같은 시퀀스. UnityEngine.Random 사용 금지 (PROJECT_CONTEXT.md 9).
    /// </summary>
    public static class GameRandom
    {
        private static Random _rng = new Random(0);

        public static void Reseed(int seed) => _rng = new Random(seed);

        /// <summary>[minInclusive, maxExclusive). Unity Random.Range(int,int) 컨벤션.</summary>
        public static int Range(int minInclusive, int maxExclusive) => _rng.Next(minInclusive, maxExclusive);

        /// <summary>[0.0, 1.0).</summary>
        public static float NextFloat() => (float)_rng.NextDouble();
    }
}
