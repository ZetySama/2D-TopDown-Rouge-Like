using DG.Tweening.Core;
using DG.Tweening;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Wide bottom-of-screen boss bar driven by <see cref="BossBarEvent"/>: name on top, phase notches at the
    /// threshold fractions, delayed chip fill (<see cref="ChipBarModel"/>), rises in from below on first show.
    /// Notches are pre-built Image slots. Unscaled-time tweens.
    /// </summary>
    public sealed class BossHealthBarView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _root;
        [SerializeField] private TMP_Text _nameLabel;
        [SerializeField] private Image _chipFill;
        [SerializeField] private Image _fill;
        [SerializeField] private Image[] _notches;
        [SerializeField] private float _chipDelay = 0.45f;
        [SerializeField] private float _chipDuration = 0.5f;
        [SerializeField] private float _riseOffset = -30f;
        [SerializeField] private float _riseDuration = 0.5f;
        [SerializeField] private float _fillDuration = 0.8f;
        [SerializeField] private float _hideDuration = 0.35f;

        private ChipBarModel _model;
        private Tween _riseTween;
        private Tween _fillTween;
        private Tween _fadeTween;
        private DOGetter<float> _getReveal;
        private DOSetter<float> _setReveal;
        private float _reveal = 1f;
        private float _target;
        private Vector2 _restPos;
        private bool _shown;

        private void Awake()
        {
            _model = new ChipBarModel(_chipDelay, _chipDuration);
            _restPos = _root.anchoredPosition;
            _getReveal = GetReveal;
            _setReveal = SetReveal;
            _group.alpha = 0f;
            for (int i = 0; i < _notches.Length; i++) _notches[i].gameObject.SetActive(false);
        }

        private void OnEnable() => EventBus<BossBarEvent>.Subscribe(OnBossBar);

        private void OnDisable()
        {
            EventBus<BossBarEvent>.Unsubscribe(OnBossBar);
            KillTweens();
        }

        private float GetReveal() => _reveal;

        private void SetReveal(float v)
        {
            _reveal = v;
            Apply();
        }

        private void OnBossBar(BossBarEvent evt)
        {
            if (!evt.Visible)
            {
                Hide();
                return;
            }

            _target = BossBarMath.Normalize(evt.Current, evt.Max);
            if (!_shown)
            {
                _shown = true;
                if (!string.IsNullOrEmpty(evt.Name)) _nameLabel.SetText(evt.Name);
                BuildNotches(evt.PhaseThresholds);
                PlayReveal();
            }
            else
            {
                if (!string.IsNullOrEmpty(evt.Name)) _nameLabel.SetText(evt.Name);
                BuildNotches(evt.PhaseThresholds);
                _model.SetValue(_target);
                Apply();
            }
        }

        private void PlayReveal()
        {
            KillTweens();
            _model.SetValue(0f, true);
            _model.SetValue(_target, true);
            _reveal = 0f;
            Apply();
            _group.alpha = 0f;
            _root.anchoredPosition = _restPos + new Vector2(0f, _riseOffset);
            _fadeTween = _group.DOFade(1f, _riseDuration * 0.6f).SetUpdate(true);
            _riseTween = _root.DOAnchorPos(_restPos, _riseDuration).SetEase(Ease.OutCubic).SetUpdate(true);
            _fillTween = DOTween.To(_getReveal, _setReveal, 1f, _fillDuration).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        private void Hide()
        {
            if (!_shown) return;
            _shown = false;
            KillTweens();
            _fadeTween = _group.DOFade(0f, _hideDuration).SetUpdate(true);
        }

        private void BuildNotches(float[] thresholds)
        {
            int used = 0;
            for (int i = 0; thresholds != null && i < thresholds.Length && used < _notches.Length; i++)
            {
                if (!BossBarMath.IsValidNotch(thresholds[i])) continue;
                Image n = _notches[used++];
                n.gameObject.SetActive(true);
                RectTransform rt = n.rectTransform;
                rt.anchorMin = new Vector2(thresholds[i], 0f);
                rt.anchorMax = new Vector2(thresholds[i], 1f);
                rt.anchoredPosition = Vector2.zero;
            }
            for (int i = used; i < _notches.Length; i++) _notches[i].gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_shown || !_model.IsAnimating) return;
            _model.Tick(Time.unscaledDeltaTime);
            Apply();
        }

        private void Apply()
        {
            _fill.fillAmount = _model.Fill * _reveal;
            _chipFill.fillAmount = _model.Chip * _reveal;
        }

        private void KillTweens()
        {
            _riseTween?.Kill(); _fillTween?.Kill(); _fadeTween?.Kill();
            _riseTween = _fillTween = _fadeTween = null;
        }
    }
}
