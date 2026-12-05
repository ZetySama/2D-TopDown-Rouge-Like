using UnityEngine;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Letterbox bar sizing: each bar covers <c>ratio</c> of the screen height at full progress.</summary>
    public static class LetterboxMath
    {
        /// <summary>Fraction of the screen height one bar covers at progress t (0..1).</summary>
        public static float BarFraction(float ratio, float t)
        {
            float r = ratio < 0f ? 0f : (ratio > 0.5f ? 0.5f : ratio);
            float p = t < 0f ? 0f : (t > 1f ? 1f : t);
            return r * p;
        }

        /// <summary>Bar height in canvas units for a given canvas height.</summary>
        public static float BarHeight(float canvasHeight, float ratio, float t) => canvasHeight * BarFraction(ratio, t);
    }

    /// <summary>Boss bar math: normalized HP and phase notch positions.</summary>
    public static class BossBarMath
    {
        public static float Normalize(float current, float max)
        {
            if (max <= 0f) return 0f;
            float v = current / max;
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }

        /// <summary>True when a threshold deserves a notch (strictly inside the bar).</summary>
        public static bool IsValidNotch(float threshold) => threshold > 0.001f && threshold < 0.999f;

        /// <summary>Counts valid notches, capped at <paramref name="maxNotches"/>.</summary>
        public static int CountNotches(float[] thresholds, int maxNotches)
        {
            if (thresholds == null) return 0;
            int n = 0;
            for (int i = 0; i < thresholds.Length && n < maxNotches; i++)
                if (IsValidNotch(thresholds[i])) n++;
            return n;
        }
    }

    /// <summary>Name card timing: letter i slams at i * interval; the title follows the last letter.</summary>
    public static class BossNameCardTiming
    {
        public static float LetterDelay(int index, float interval) => index < 0 ? 0f : index * interval;

        public static float SlamEndTime(int letterCount, float interval, float letterDuration)
            => letterCount <= 0 ? 0f : LetterDelay(letterCount - 1, interval) + letterDuration;
    }

    /// <summary>Palette constants shared by the boss, dialogue and menu views (GDD 14.1).</summary>
    internal static class UiColors
    {
        public static readonly Color Ember = new Color(1f, 0.478f, 0.122f, 1f);
        public static readonly Color Text = new Color(0.949f, 0.910f, 0.835f, 1f);
        public static readonly Color Blood = new Color(0.702f, 0.125f, 0.165f, 1f);
        public static readonly Color PanelBack = new Color(0.106f, 0.082f, 0.133f, 1f);
    }
}
