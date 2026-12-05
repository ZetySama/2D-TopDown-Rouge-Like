using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Routes between the MainMenu scene screens (Splash, Main Menu, Slot Select, Settings, Credits). Services are
    /// looked up lazily; the scene must not contain them (Boot provides SaveService / SettingsService).
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private SplashView _splash;
        [SerializeField] private MainMenuView _menu;
        [SerializeField] private SlotSelectView _slots;
        [SerializeField] private SettingsView _settings;
        [SerializeField] private CreditsView _credits;
        [SerializeField] private bool _playSplash = true;

        private void OnEnable()
        {
            if (_splash != null) _splash.Finished += ShowMenu;
            if (_menu != null)
            {
                _menu.PlayRequested += OpenSlots;
                _menu.SettingsRequested += OpenSettings;
                _menu.CreditsRequested += OpenCredits;
                _menu.QuitRequested += Quit;
            }
            if (_slots != null) _slots.BackRequested += CloseSlots;
            if (_settings != null) _settings.BackRequested += CloseSettings;
            if (_credits != null) _credits.BackRequested += CloseCredits;
        }

        private void OnDisable()
        {
            if (_splash != null) _splash.Finished -= ShowMenu;
            if (_menu != null)
            {
                _menu.PlayRequested -= OpenSlots;
                _menu.SettingsRequested -= OpenSettings;
                _menu.CreditsRequested -= OpenCredits;
                _menu.QuitRequested -= Quit;
            }
            if (_slots != null) _slots.BackRequested -= CloseSlots;
            if (_settings != null) _settings.BackRequested -= CloseSettings;
            if (_credits != null) _credits.BackRequested -= CloseCredits;
        }

        private void Start()
        {
            if (Services.TryGet(out ISettingsService settings)) SettingsApplier.ApplyAll(settings);
            if (_playSplash && _splash != null && !SplashView.AlreadyShown) _splash.Play();
            else ShowMenu();
        }

        private void ShowMenu()
        {
            if (_menu != null) _menu.Show();
        }

        private void OpenSlots()
        {
            _menu.EnterSubScreen();
            _slots.Show();
        }

        private void CloseSlots()
        {
            _slots.Hide();
            _menu.ReturnFromSubScreen(_menu.PlayButton);
        }

        private void OpenSettings()
        {
            _menu.EnterSubScreen();
            _settings.Show();
        }

        private void CloseSettings()
        {
            _settings.Hide();
            _menu.ReturnFromSubScreen(_menu.SettingsButton);
        }

        private void OpenCredits()
        {
            _menu.EnterSubScreen();
            _credits.Show();
        }

        private void CloseCredits()
        {
            _credits.Hide();
            _menu.ReturnFromSubScreen(_menu.CreditsButton);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
