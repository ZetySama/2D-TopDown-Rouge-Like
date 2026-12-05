using EmberWick.Roguelite.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// ICameraFxService via CinemachineImpulseSource (shake) and orthographic size tween (zoom punch, unscaled time).
    /// Note: a Pixel Perfect Camera / CinemachinePixelPerfect extension may snap or override the ortho size and fight the punch.
    /// </summary>
    public sealed class CameraFxService : MonoBehaviour, ICameraFxService
    {
        private const float DirectionEpsilon = 0.0001f;

        [SerializeField] private CinemachineImpulseSource _impulseSource;
        [SerializeField] private CinemachineCamera _camera;
        [SerializeField] private FeelSettings _settings;

        private float _baseSize;
        private float _amount;
        private float _duration;
        private float _elapsed;
        private bool _punching;

        private void Awake()
        {
            Services.Register<ICameraFxService>(this);
            enabled = false;
        }

        private void OnDestroy() { Services.Unregister<ICameraFxService>(this); }

        public void Shake(float strength, Vector2 direction)
        {
            if (_impulseSource == null) return;
            float scaled = _settings != null ? _settings.ScaleShake(strength) : strength;
            if (scaled <= 0f) return;
            Vector2 dir = direction.sqrMagnitude > DirectionEpsilon ? direction.normalized : Vector2.down;
            _impulseSource.GenerateImpulseWithVelocity(new Vector3(dir.x, dir.y, 0f) * scaled);
        }

        public void ZoomPunch(float amount, float duration)
        {
            if (_camera == null || duration <= 0f || amount <= 0f) return;
            if (!_punching) _baseSize = _camera.Lens.OrthographicSize;
            _amount = amount;
            _duration = duration;
            _elapsed = 0f;
            _punching = true;
            enabled = true;
        }

        public void SetFollowTarget(Transform target)
        {
            if (_camera != null) _camera.Follow = target;
        }

        private void LateUpdate()
        {
            if (!_punching) { enabled = false; return; }
            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            float size = _baseSize * (1f - _amount * (1f - FeelMath.EaseOutCubic(t)));
            LensSettings lens = _camera.Lens;
            lens.OrthographicSize = size;
            _camera.Lens = lens;
            if (t >= 1f) { _punching = false; enabled = false; }
        }
    }
}
