using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Applies display/language settings to Unity. Audio and accessibility keys are read by their own systems.</summary>
    public static class SettingsApplier
    {
        private const int DefaultFullscreen = 1;
        private const int DefaultVsync = 1;
        private const int UncappedFps = -1;
        private const int NoResolution = -1;

        public static void ApplyAll(ISettingsService settings)
        {
            Apply(settings, SettingsKeys.DisplayFullscreen);
            Apply(settings, SettingsKeys.DisplayVsync);
            Apply(settings, SettingsKeys.DisplayFpsLimit);
            Apply(settings, SettingsKeys.DisplayResolutionIndex);
            Apply(settings, SettingsKeys.Language);
        }

        public static void Apply(ISettingsService settings, string key)
        {
            switch (key)
            {
                case SettingsKeys.DisplayFullscreen:
                    Screen.fullScreen = settings.GetInt(key, DefaultFullscreen) != 0;
                    break;
                case SettingsKeys.DisplayVsync:
                    QualitySettings.vSyncCount = settings.GetInt(key, DefaultVsync) != 0 ? 1 : 0;
                    break;
                case SettingsKeys.DisplayFpsLimit:
                    int fps = settings.GetInt(key, 0);
                    Application.targetFrameRate = fps > 0 ? fps : UncappedFps;
                    break;
                case SettingsKeys.DisplayResolutionIndex:
                    int index = settings.GetInt(key, NoResolution);
                    Resolution[] all = Screen.resolutions;
                    if (index >= 0 && index < all.Length) Screen.SetResolution(all[index].width, all[index].height, Screen.fullScreen);
                    break;
                case SettingsKeys.Language:
                    Loc.Current = (Language)settings.GetInt(key, (int)Loc.Current);
                    break;
            }
        }
    }
}
