using System;
using UnityEngine;

namespace EmberWick.Roguelite.Core
{
    /// <summary>Easing curve ids (tweening itself is done by DOTween; this is the shared pure-math set).</summary>
    public enum EaseType
    {
        Linear, InQuad, OutQuad, InOutQuad, InCubic, OutCubic, InOutCubic,
        OutBack, InBack, OutElastic, OutBounce, InExpo, OutExpo
    }

    /// <summary>Pure easing functions. Every curve maps 0 to 0 and 1 to 1.</summary>
    public static class Easing
    {
        private const float BackC1 = 1.70158f;
        private const float BackC3 = BackC1 + 1f;
        private const float ElasticC4 = 2f * Mathf.PI / 3f;
        private const float ElasticFreq = 10f;
        private const float ElasticPhase = 0.75f;
        private const float ExpoBase = 10f;
        private const float BounceN1 = 7.5625f;
        private const float BounceD1 = 2.75f;
        private const float Half = 0.5f;

        public static float Evaluate(EaseType ease, float t)
        {
            t = Mathf.Clamp01(t);
            switch (ease)
            {
                case EaseType.Linear: return t;
                case EaseType.InQuad: return t * t;
                case EaseType.OutQuad: return 1f - (1f - t) * (1f - t);
                case EaseType.InOutQuad: return t < Half ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * Half;
                case EaseType.InCubic: return t * t * t;
                case EaseType.OutCubic: return 1f - Mathf.Pow(1f - t, 3f);
                case EaseType.InOutCubic: return t < Half ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * Half;
                case EaseType.OutBack: { float u = t - 1f; return 1f + BackC3 * u * u * u + BackC1 * u * u; }
                case EaseType.InBack: return BackC3 * t * t * t - BackC1 * t * t;
                case EaseType.OutElastic:
                    if (t <= 0f) return 0f;
                    if (t >= 1f) return 1f;
                    return Mathf.Pow(2f, -ElasticFreq * t) * Mathf.Sin((t * ElasticFreq - ElasticPhase) * ElasticC4) + 1f;
                case EaseType.OutBounce: return OutBounce(t);
                case EaseType.InExpo: return t <= 0f ? 0f : Mathf.Pow(2f, ExpoBase * t - ExpoBase);
                case EaseType.OutExpo: return t >= 1f ? 1f : 1f - Mathf.Pow(2f, -ExpoBase * t);
                default: throw new ArgumentOutOfRangeException(nameof(ease), ease, null);
            }
        }

        private static float OutBounce(float t)
        {
            if (t < 1f / BounceD1) return BounceN1 * t * t;
            if (t < 2f / BounceD1) { t -= 1.5f / BounceD1; return BounceN1 * t * t + 0.75f; }
            if (t < 2.5f / BounceD1) { t -= 2.25f / BounceD1; return BounceN1 * t * t + 0.9375f; }
            t -= 2.625f / BounceD1;
            return BounceN1 * t * t + 0.984375f;
        }
    }
}
