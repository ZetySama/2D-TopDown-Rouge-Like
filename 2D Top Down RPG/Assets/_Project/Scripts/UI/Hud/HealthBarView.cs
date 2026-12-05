using DG.Tweening;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Two-layer player health bar driven by <see cref="PlayerHealthChangedEvent"/>.</summary>
    public sealed class HealthBarView : MonoBehaviour
    {
        [SerializeField] private Image _chipFill;
        [SerializeField] private Image _fill;
        [SerializeField] private Image _healGlow;
        [SerializeField] private RectTransform _shakeTarget;
        [SerializeField] private TMP_Text _valueText;
        [SerializeField] private Color _fillColor = new Color(0.89f, 0.24f, 0.24f, 1f);
        [SerializeField] private Color _lowPulseColor = new Color(1f, 0.55f, 0.45f, 1f);
        [SerializeField] private float _chipDelay = 0.35f;
        [SerializeField] private float _chipDuration = 0.4f;
        [SerializeField, Range(0f, 1f)] private float _lowThreshold = 0.25f;
        [SerializeField] private float _lowPulseDuration = 0.35f;
        [SerializeField] private float _healGlowAlpha = 0.7f;
        [SerializeField] private float _healGlowDuration = 0.4f;
        [SerializeField] private float _shakeDuration = 0.2f;
        [SerializeField] private float _shakeStrength = 3f;
        [SerializeField] private int _shakeVibrato = 18;

        private ChipBarModel _model;
        private readonly ValueTextCache _text = new ValueTextCache();
        private Tween _pulse;
        private Tween _glow;
        private Tween _shake;
        private Vector2 _shakeOrigin;
        private bool _low;
        private bool _hasValue;

        private void Awake()
        {
            _model = new ChipBarModel(_chipDelay, _chipDuration);
            if (_shakeTarget != null) _shakeOrigin = _shakeTarget.anchoredPosition;
        }

        private void OnEnable() => EventBus<PlayerHealthChangedEvent>.Subscribe(OnHealthChanged);

        private void OnDisable()
        {
            EventBus<PlayerHealthChangedEvent>.Unsubscribe(OnHealthChanged);
            _pulse?.Kill(); _glow?.Kill(); _shake?.Kill();
            _pulse = _glow = _shake = null;
            _low = false;
            if (_shakeTarget != null) _shakeTarget.anchoredPosition = _shakeOrigin;
        }

        private void Update()
        {
            if (!_model.IsAnimating) return;
            _model.Tick(Time.unscaledDeltaTime);
            _chipFill.fillAmount = _model.Chip;
        }

        private void OnHealthChanged(PlayerHealthChangedEvent e)
        {
            float max = e.Max > 0f ? e.Max : 1f;
            float norm = e.Current / max;
            bool first = !_hasValue;
            _hasValue = true;

            _model.SetValue(norm, first);
            _fill.fillAmount = _model.Fill;
            _chipFill.fillAmount = _model.Chip;
            _valueText.SetText(_text.Get(Mathf.CeilToInt(e.Current), Mathf.CeilToInt(max)));

            if (!first && e.Delta < 0f) PlayShake();
            else if (!first && e.Delta > 0f) PlayHealGlow();

            SetLow(norm < _lowThreshold && e.Current > 0f);
        }

        private void PlayShake()
        {
            if (_shakeTarget == null) return;
            _shake?.Kill();
            _shakeTarget.anchoredPosition = _shakeOrigin;
            _shake = _shakeTarget.DOShakeAnchorPos(_shakeDuration, _shakeStrength, _shakeVibrato)
                .SetUpdate(true)
                .OnComplete(ResetShake);
        }

        private void ResetShake() => _shakeTarget.anchoredPosition = _shakeOrigin;

        private void PlayHealGlow()
        {
            if (_healGlow == null) return;
            _glow?.Kill();
            Color c = _healGlow.color; c.a = _healGlowAlpha; _healGlow.color = c;
            _glow = _healGlow.DOFade(0f, _healGlowDuration).SetUpdate(true);
        }

        private void SetLow(bool low)
        {
            if (low == _low) return;
            _low = low;
            _pulse?.Kill();
            _pulse = null;
            if (low)
            {
                _pulse = _fill.DOColor(_lowPulseColor, _lowPulseDuration)
                    .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true);
            }
            else _fill.color = _fillColor;
        }
    }
}
