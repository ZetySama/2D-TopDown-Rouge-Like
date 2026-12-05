using System;
using System.Collections.Generic;

namespace EmberWick.Roguelite.Core
{
    /// <summary>Serializable snapshot of a <see cref="RunRandom"/> (stored as signed longs so JsonUtility handles it).</summary>
    [Serializable]
    public struct RunRandomState
    {
        public long S0;
        public long S1;
    }

    /// <summary>
    /// Seeded xorshift128+ generator. Deterministic across platforms; the only RNG allowed in gameplay.
    /// </summary>
    public sealed class RunRandom
    {
        private const ulong GoldenGamma = 0x9E3779B97F4A7C15UL;
        private const ulong MixMul1 = 0xBF58476D1CE4E5B9UL;
        private const ulong MixMul2 = 0x94D049BB133111EBUL;
        private const int FloatShift = 40;
        private const float FloatScale = 1f / (1 << 24);
        private const int Shift23 = 23;
        private const int Shift18 = 18;
        private const int Shift5 = 5;

        private ulong _s0;
        private ulong _s1;

        public RunRandom() : this(0) { }
        public RunRandom(int seed) { Seed(seed); }

        public void Seed(int seed) => SeedWide((ulong)(uint)seed);

        /// <summary>Seeds from a 64-bit value expanded with splitmix64.</summary>
        public void SeedWide(ulong seed)
        {
            ulong x = seed;
            _s0 = SplitMix(ref x);
            _s1 = SplitMix(ref x);
            if (_s0 == 0UL && _s1 == 0UL) _s1 = GoldenGamma;
        }

        public RunRandomState GetState() => new RunRandomState { S0 = unchecked((long)_s0), S1 = unchecked((long)_s1) };

        public void SetState(RunRandomState state)
        {
            _s0 = unchecked((ulong)state.S0);
            _s1 = unchecked((ulong)state.S1);
            if (_s0 == 0UL && _s1 == 0UL) _s1 = GoldenGamma;
        }

        public ulong NextULong()
        {
            ulong x = _s0;
            ulong y = _s1;
            _s0 = y;
            x ^= x << Shift23;
            _s1 = x ^ y ^ (x >> Shift18) ^ (y >> Shift5);
            return _s1 + y;
        }

        /// <summary>Uniform float in [0, 1).</summary>
        public float NextFloat() => (NextULong() >> FloatShift) * FloatScale;

        /// <summary>Integer in [min, max). Returns min when max &lt;= min.</summary>
        public int Range(int min, int max)
        {
            if (max <= min) return min;
            ulong span = (ulong)((long)max - min);
            return (int)(min + (long)(NextULong() % span));
        }

        /// <summary>Float in [min, max).</summary>
        public float Range(float min, float max) => min + (max - min) * NextFloat();

        public bool Chance(float probability) => NextFloat() < probability;

        /// <summary>Picks an index proportionally to weights. Returns -1 when empty or all weights are non-positive.</summary>
        public int WeightedIndex(IReadOnlyList<float> weights)
        {
            float total = 0f;
            for (int i = 0; i < weights.Count; i++) if (weights[i] > 0f) total += weights[i];
            if (total <= 0f) return -1;
            float roll = NextFloat() * total;
            int lastValid = -1;
            for (int i = 0; i < weights.Count; i++)
            {
                float w = weights[i];
                if (w <= 0f) continue;
                lastValid = i;
                if (roll < w) return i;
                roll -= w;
            }
            return lastValid;
        }

        /// <summary>Fisher-Yates in-place shuffle.</summary>
        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private static ulong SplitMix(ref ulong x)
        {
            x += GoldenGamma;
            ulong z = x;
            z = (z ^ (z >> 30)) * MixMul1;
            z = (z ^ (z >> 27)) * MixMul2;
            return z ^ (z >> 31);
        }
    }
}
