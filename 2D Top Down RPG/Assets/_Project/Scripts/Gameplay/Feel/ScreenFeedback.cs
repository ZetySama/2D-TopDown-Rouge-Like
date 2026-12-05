using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Drives URP Vignette and ChromaticAberration for the hurt pulse and the persistent low-health vignette.
    /// Edits a runtime clone of the profile (Volume.profile), never the shared asset. Unscaled time.
    /// </summary>
    public sealed class ScreenFeedback : MonoBehaviour
    {
        [SerializeField] private Volume _volume;
        [SerializeField] private FeelSettings _settings;

        private Vignette _vignette;
        private ChromaticAberration _chromatic;
        private float _hurtElapsed = float.MaxValue;
        private float _chromaticElapsed = float.MaxValue;
        private bool _lowHealth;
        private float _lastVignette = -1f;
        private float _lastChromatic = -1f;

        public bool IsLowHealth => _lowHealth;

        private void Awake()
        {
            if (_volume == null || _settings == null) { enabled = false; return; }
            VolumeProfile profile = _volume.profile; // runtime clone of sharedProfile
            if (!profile.TryGet(out _vignette)) _vignette = profile.Add<Vignette>(true);
            if (!profile.TryGet(out _chromatic)) _chromatic = profile.Add<ChromaticAberration>(true);
            _vignette.active = true;
            _vignette.color.Override(_settings.VignetteColor);
            _vignette.intensity.overrideState = true;
            _chromatic.active = true;
            _chromatic.intensity.overrideState = true;
            Apply(0f, 0f);
        }

        /// <summary>Starts the red vignette pulse and chromatic aberration pulse.</summary>
        public void PulseHurt()
        {
            _hurtElapsed = 0f;
            _chromaticElapsed = 0f;
        }

        public void SetLowHealth(bool low) { _lowHealth = low; }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _hurtElapsed += dt;
            _chromaticElapsed += dt;

            float vig = 0f;
            if (_hurtElapsed < _settings.HurtVignetteDuration)
                vig = _settings.HurtVignetteIntensity * (1f - _hurtElapsed / _settings.HurtVignetteDuration);

            if (_lowHealth)
            {
                float floor = _settings.LowHealthPulseFloor;
                float pulse = floor + (1f - floor) * FeelMath.Pulse01(Time.unscaledTime, _settings.LowHealthPulseHz);
                vig = Mathf.Max(vig, _settings.LowHealthVignetteIntensity * pulse);
            }

            float ca = 0f;
            if (_chromaticElapsed < _settings.ChromaticDuration)
                ca = _settings.ChromaticIntensity * (1f - _chromaticElapsed / _settings.ChromaticDuration);

            Apply(_settings.ScaleVignette(vig), _settings.ScaleFlash(ca));
        }

        private void Apply(float vignette, float chromatic)
        {
            if (!Mathf.Approximately(vignette, _lastVignette)) { _vignette.intensity.value = vignette; _lastVignette = vignette; }
            if (!Mathf.Approximately(chromatic, _lastChromatic)) { _chromatic.intensity.value = chromatic; _lastChromatic = chromatic; }
        }
    }
}
