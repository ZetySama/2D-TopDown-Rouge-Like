using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Applies stored display and language settings to the engine. The settings screen calls it on every change;
    /// the Boot flow (or MainMenuController) should call <see cref="ApplyAll"/> once after SettingsService loads.
    /// </summary>
    public static class SettingsApplier
    {
        public static void ApplyAll(ISettingsService settings)
        {
            if (settings == null) return;
            ApplyLanguage(settings);
            ApplyDisplay(settings);
        }

        public static void ApplyLanguage(ISettingsService settings)
        {
            if (settings == null) return;
            int lang = settings.GetInt(SettingsKeys.Language, (int)Loc.Current);
            MainMenuLoc.SetLanguage(lang == (int)Language.English ? Language.English : Language.Turkish);
        }

        public static void ApplyDisplay(ISettingsService settings)
        {
            if (settings == null) return;
            bool fullscreen = settings.GetInt(SettingsKeys.Fullscreen, Screen.fullScreen ? 1 : 0) != 0;
            QualitySettings.vSyncCount = settings.GetInt(SettingsKeys.VSync, QualitySettings.vSyncCount > 0 ? 1 : 0) != 0 ? 1 : 0;
            int fps = settings.GetInt(SettingsKeys.FpsLimit, 0);
            Application.targetFrameRate = fps > 0 ? fps : -1;

            var list = SettingsLogic.BuildResolutionList(Screen.resolutions);
            int index = settings.GetInt(SettingsKeys.ResolutionIndex, -1);
            FullScreenMode mode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (index >= 0 && index < list.Count) Screen.SetResolution(list[index].x, list[index].y, mode);
            else Screen.fullScreenMode = mode;
        }
    }
}
