using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Pure helpers for game-feel curves and accessibility scaling. No Unity object state, safe for EditMode tests.</summary>
    public static class FeelMath
    {
        public const float MillisecondsToSeconds = 0.001f;
        private const float HalfCycle = 0.5f;

        /// <summary>Applies a 0..1 accessibility multiplier to a feedback intensity. Negative inputs clamp to zero.</summary>
        public static float ApplyMultiplier(float value, float multiplier)
        {
            return Mathf.Max(0f, value) * Mathf.Clamp01(multiplier);
        }

        /// <summary>Converts hitstop milliseconds into seconds, scaled by the hit's HitstopScale (0 or less means "unset" = 1).</summary>
        public static float HitstopSeconds(float milliseconds, float hitstopScale)
        {
            float scale = hitstopScale > 0f ? hitstopScale : 1f;
            return Mathf.Max(0f, milliseconds) * MillisecondsToSeconds * scale;
        }

        public static float EaseOutCubic(float t)
        {
            float u = 1f - Mathf.Clamp01(t);
            return 1f - u * u * u;
        }

        public static float EaseOutQuad(float t)
        {
            float u = 1f - Mathf.Clamp01(t);
            return 1f - u * u;
        }

        /// <summary>Fraction (0..1) of a fade that is still visible: 1 until the fade window starts, then linear to 0 at lifetime.</summary>
        public static float FadeAlpha(float age, float lifetime, float fadeDuration)
        {
            if (lifetime <= 0f) return 0f;
            float fadeStart = lifetime - Mathf.Max(0f, fadeDuration);
            if (age <= fadeStart) return 1f;
            float span = lifetime - fadeStart;
            if (span <= 0f) return 0f;
            return Mathf.Clamp01(1f - (age - fadeStart) / span);
        }

        /// <summary>Square-wave blink: returns true while the sprite should be in its dim phase.</summary>
        public static bool IsBlinkDim(float elapsed, float frequencyHz)
        {
            if (frequencyHz <= 0f) return false;
            float phase = elapsed * frequencyHz;
            return (phase - Mathf.Floor(phase)) >= HalfCycle;
        }

        /// <summary>Sine pulse in 0..1 at the given frequency (used for the low-health vignette heartbeat).</summary>
        public static float Pulse01(float time, float frequencyHz)
        {
            return HalfCycle + HalfCycle * Mathf.Sin(time * frequencyHz * Mathf.PI * 2f);
        }
    }

    /// <summary>Tiny deterministic xorshift RNG for purely cosmetic jitter (keeps gameplay RNG streams untouched).</summary>
    public struct FeelRng
    {
        private uint _state;
        private const uint DefaultSeed = 2463534242u;
        private const float InvMax = 1f / 4294967296f;

        public FeelRng(uint seed) { _state = seed == 0u ? DefaultSeed : seed; }

        public float NextFloat01()
        {
            if (_state == 0u) _state = DefaultSeed;
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return _state * InvMax;
        }

        /// <summary>Uniform value in [-1, 1].</summary>
        public float NextSigned() => NextFloat01() * 2f - 1f;
    }
}
