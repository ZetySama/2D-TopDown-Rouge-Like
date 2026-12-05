using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Perlin-noise flicker of a Light2D's intensity and outer radius (scaled time). Per-instance phase from position.</summary>
    public sealed class LightFlicker : MonoBehaviour
    {
        private const float PhaseScale = 13.7f;

        [SerializeField] private Light2D _light;
        [SerializeField, Min(0f)] private float _intensityAmplitude = 0.25f;
        [SerializeField, Min(0f)] private float _radiusAmplitude = 0.4f;
        [SerializeField, Min(0f)] private float _speed = 6f;

        private float _baseIntensity;
        private float _baseRadius;
        private float _phase;

        private void Awake()
        {
            if (_light == null) TryGetComponent(out _light);
            if (_light == null) { enabled = false; return; }
            _baseIntensity = _light.intensity;
            _baseRadius = _light.pointLightOuterRadius;
            Vector3 p = transform.position;
            _phase = p.x * PhaseScale + p.y * PhaseScale * 0.5f;
        }

        private void Update()
        {
            float t = Time.time * _speed + _phase;
            float n = Mathf.PerlinNoise(t, _phase) * 2f - 1f;
            float m = Mathf.PerlinNoise(_phase, t * 0.7f) * 2f - 1f;
            _light.intensity = _baseIntensity + n * _intensityAmplitude;
            _light.pointLightOuterRadius = _baseRadius + m * _radiusAmplitude;
        }
    }
}
