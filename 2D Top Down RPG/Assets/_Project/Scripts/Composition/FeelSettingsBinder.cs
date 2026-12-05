using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEngine;

namespace EmberWick.Roguelite.Composition
{
    /// <summary>Maps gameplay.* settings (shake, flashes, vignette, damage numbers) onto the runtime multipliers of <see cref="FeelSettings"/>.</summary>
    public sealed class FeelSettingsBinder : MonoBehaviour
    {
        [SerializeField] private FeelSettings _feel;

        private ISettingsService _settings;

        private void OnEnable()
        {
            if (_feel == null || !Services.TryGet(out _settings)) return;
            _settings.Changed += OnChanged;
            ApplyAll(_settings, _feel);
        }

        private void OnDisable()
        {
            if (_settings != null) _settings.Changed -= OnChanged;
            _settings = null;
        }

        private void OnChanged(string key) => Apply(_settings, _feel, key);

        /// <summary>Applies every gameplay.* key; a missing key keeps the current value.</summary>
        public static void ApplyAll(ISettingsService settings, FeelSettings feel)
        {
            Apply(settings, feel, SettingsKeys.GameplayScreenShake);
            Apply(settings, feel, SettingsKeys.GameplayFlashes);
            Apply(settings, feel, SettingsKeys.GameplayVignette);
            Apply(settings, feel, SettingsKeys.GameplayDamageNumbers);
        }

        /// <summary>Applies one key to the feel settings; unrelated keys are ignored.</summary>
        public static void Apply(ISettingsService settings, FeelSettings feel, string key)
        {
            switch (key)
            {
                case SettingsKeys.GameplayScreenShake:
                    feel.ScreenShakeMultiplier = settings.GetFloat(key, feel.ScreenShakeMultiplier);
                    break;
                case SettingsKeys.GameplayFlashes:
                    feel.FlashMultiplier = settings.GetInt(key, feel.FlashMultiplier > 0f ? 1 : 0) != 0 ? 1f : 0f; // toggle in the UI
                    break;
                case SettingsKeys.GameplayVignette:
                    feel.VignetteMultiplier = settings.GetFloat(key, feel.VignetteMultiplier);
                    break;
                case SettingsKeys.GameplayDamageNumbers:
                    feel.DamageNumbersEnabled = settings.GetInt(key, feel.DamageNumbersEnabled ? 1 : 0) != 0;
                    break;
            }
        }
    }
}
