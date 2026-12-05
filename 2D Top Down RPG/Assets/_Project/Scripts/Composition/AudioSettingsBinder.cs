using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEngine;

namespace EmberWick.Roguelite.Composition
{
    /// <summary>
    /// Applies audio.* settings. Master drives <see cref="AudioListener.volume"/>. Music/sfx/voice/ui need exposed
    /// parameters on the mixer (the current mixer has none), so they are not applied yet.
    /// </summary>
    public sealed class AudioSettingsBinder : MonoBehaviour
    {
        private const float DefaultMaster = 1f;

        private ISettingsService _settings;

        private void OnEnable()
        {
            if (!Services.TryGet(out _settings)) return;
            _settings.Changed += OnChanged;
            Apply();
        }

        private void OnDisable()
        {
            if (_settings != null) _settings.Changed -= OnChanged;
            _settings = null;
        }

        private void OnChanged(string key)
        {
            if (key == SettingsKeys.AudioMaster) Apply();
        }

        private void Apply() => AudioListener.volume = Mathf.Clamp01(_settings.GetFloat(SettingsKeys.AudioMaster, DefaultMaster));
    }
}
