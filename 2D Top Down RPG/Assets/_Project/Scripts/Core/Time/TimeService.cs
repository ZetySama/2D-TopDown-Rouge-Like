using UnityEngine;

namespace EmberWick.Roguelite.Core
{
    /// <summary>
    /// Single owner of Time.timeScale. Priority: pause > hitstop > slow-mo. Hitstop/slow-mo count down in
    /// unscaled time and hold while paused. fixedDeltaTime follows the scale so physics stays consistent.
    /// </summary>
    public sealed class TimeService : MonoBehaviour, ITimeService
    {
        private const float DefaultFixedDelta = 0.02f;
        private const float MinFixedScale = 0.01f;
        private const float NormalScale = 1f;
        private const float StopScale = 0f;

        private float _baseFixedDelta = DefaultFixedDelta;
        private bool _paused;
        private float _hitstopRemaining;
        private float _slowRemaining;
        private float _slowScale = NormalScale;
        private float _appliedScale = NormalScale;

        public bool IsPaused => _paused;
        public bool IsInHitstop => _hitstopRemaining > 0f;
        public bool IsInSlowMotion => _slowRemaining > 0f;
        public float CurrentScale => _appliedScale;

        private void Awake()
        {
            float fixedDelta = UnityEngine.Time.fixedDeltaTime;
            if (fixedDelta > 0f && Mathf.Approximately(UnityEngine.Time.timeScale, NormalScale)) _baseFixedDelta = fixedDelta;
            Apply();
        }

        private void OnDestroy()
        {
            UnityEngine.Time.timeScale = NormalScale;
            UnityEngine.Time.fixedDeltaTime = _baseFixedDelta;
        }

        private void Update()
        {
            if (_paused) return;
            float dt = UnityEngine.Time.unscaledDeltaTime;
            if (_hitstopRemaining > 0f) _hitstopRemaining = Mathf.Max(0f, _hitstopRemaining - dt);
            if (_slowRemaining > 0f)
            {
                _slowRemaining = Mathf.Max(0f, _slowRemaining - dt);
                if (_slowRemaining <= 0f) _slowScale = NormalScale;
            }
            Apply();
        }

        public void RequestHitstop(float seconds)
        {
            if (seconds <= 0f) return;
            _hitstopRemaining = Mathf.Max(_hitstopRemaining, seconds);
            Apply();
        }

        public void RequestSlowMotion(float timeScale, float seconds)
        {
            if (seconds <= 0f) return;
            timeScale = Mathf.Clamp01(timeScale);
            if (_slowRemaining > 0f) _slowScale = Mathf.Min(_slowScale, timeScale);
            else _slowScale = timeScale;
            _slowRemaining = Mathf.Max(_slowRemaining, seconds);
            Apply();
        }

        public void SetPaused(bool paused)
        {
            if (_paused == paused) return;
            _paused = paused;
            Apply();
            EventBus<PauseChangedEvent>.Raise(new PauseChangedEvent { Paused = paused });
        }

        public void ClearAll()
        {
            _hitstopRemaining = 0f;
            _slowRemaining = 0f;
            _slowScale = NormalScale;
            SetPaused(false);
            Apply();
        }

        private void Apply()
        {
            float scale = _paused ? StopScale
                : _hitstopRemaining > 0f ? StopScale
                : _slowRemaining > 0f ? _slowScale
                : NormalScale;
            if (Mathf.Approximately(scale, _appliedScale) && Mathf.Approximately(UnityEngine.Time.timeScale, scale)) return;
            _appliedScale = scale;
            UnityEngine.Time.timeScale = scale;
            UnityEngine.Time.fixedDeltaTime = _baseFixedDelta * Mathf.Max(scale, MinFixedScale);
        }
    }
}
