using System;
using System.Collections.Generic;
using UnityEngine;

namespace EmberWick.Roguelite.UI
{
    /// <summary>ISettingsService keys used by the settings screen (contract owned by Core; do not rename).</summary>
    public static class SettingsKeys
    {
        public const string AudioMaster = "audio.master";
        public const string AudioMusic = "audio.music";
        public const string AudioSfx = "audio.sfx";
        public const string AudioVoice = "audio.voice";
        public const string AudioUi = "audio.ui";
        public const string Fullscreen = "display.fullscreen";
        public const string VSync = "display.vsync";
        public const string FpsLimit = "display.fpsLimit";
        public const string ResolutionIndex = "display.resolutionIndex";
        public const string DamageNumbers = "gameplay.damageNumbers";
        public const string ScreenShake = "gameplay.screenShake";
        public const string Flashes = "gameplay.flashes";
        public const string Vignette = "gameplay.vignette";
        public const string Language = "lang";

        /// <summary>PlayerPrefs key InputService loads rebinding overrides from (see InputService.BindingsPrefsKey).</summary>
        public const string InputBindingsPrefs = "EmberWick.InputBindings";

        public static readonly string[] AudioKeys = { AudioMaster, AudioMusic, AudioSfx, AudioVoice, AudioUi };
        public static readonly float[] AudioDefaults = { 1f, 0.8f, 0.8f, 1f, 0.8f };
    }

    /// <summary>Pure helpers for the settings screen (unit tested).</summary>
    public static class SettingsLogic
    {
        public const float MinDb = -80f;
        /// <summary>FPS limit options; 0 means unlimited.</summary>
        public static readonly int[] FpsOptions = { 30, 60, 90, 120, 144, 240, 0 };

        /// <summary>Linear slider (0..1) to decibels: 0 maps to <see cref="MinDb"/>, 1 to 0 dB.</summary>
        public static float SliderToDb(float value)
        {
            if (value <= 0.0001f) return MinDb;
            return Mathf.Clamp(20f * Mathf.Log10(Mathf.Clamp01(value)), MinDb, 0f);
        }

        /// <summary>Inverse of <see cref="SliderToDb"/>.</summary>
        public static float DbToSlider(float db)
        {
            if (db <= MinDb) return 0f;
            return Mathf.Clamp01(Mathf.Pow(10f, Mathf.Min(db, 0f) / 20f));
        }

        public static string PercentText(float value) => Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + "%";

        /// <summary>Wraps <paramref name="index"/> + <paramref name="delta"/> into [0, count).</summary>
        public static int Wrap(int index, int delta, int count)
        {
            if (count <= 0) return 0;
            int v = (index + delta) % count;
            return v < 0 ? v + count : v;
        }

        /// <summary>Index of <paramref name="fps"/> in <see cref="FpsOptions"/>; unknown values map to the nearest finite option.</summary>
        public static int FpsIndex(int fps)
        {
            int best = 0;
            int bestDiff = int.MaxValue;
            for (int i = 0; i < FpsOptions.Length; i++)
            {
                if (FpsOptions[i] == fps) return i;
                if (FpsOptions[i] == 0) continue;
                int diff = Math.Abs(FpsOptions[i] - fps);
                if (diff < bestDiff) { bestDiff = diff; best = i; }
            }
            return fps <= 0 ? FpsOptions.Length - 1 : best;
        }

        public static string ResolutionText(Vector2Int size) => size.x + " x " + size.y;

        /// <summary>Distinct width x height pairs sorted ascending (refresh rates collapsed).</summary>
        public static List<Vector2Int> BuildResolutionList(Resolution[] source)
        {
            var list = new List<Vector2Int>();
            if (source == null) return list;
            for (int i = 0; i < source.Length; i++)
            {
                var size = new Vector2Int(source[i].width, source[i].height);
                if (!list.Contains(size)) list.Add(size);
            }
            list.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            return list;
        }

        /// <summary>Index of the exact resolution, otherwise the closest by area; -1 for an empty list.</summary>
        public static int FindResolutionIndex(IReadOnlyList<Vector2Int> list, int width, int height)
        {
            if (list == null || list.Count == 0) return -1;
            int best = 0;
            long bestDiff = long.MaxValue;
            long area = (long)width * height;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].x == width && list[i].y == height) return i;
                long diff = Math.Abs((long)list[i].x * list[i].y - area);
                if (diff < bestDiff) { bestDiff = diff; best = i; }
            }
            return best;
        }

        public static string ActionLabelKey(string actionName) => "settings.action." + actionName;

        public static string PartLabelKey(string partName) => "settings.part." + (partName ?? string.Empty).ToLowerInvariant();
    }
}
