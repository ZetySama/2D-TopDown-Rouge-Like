using EmberWick.Roguelite.Core;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Big center-screen banner ("TEMİZLENDİ", "ÖLDÜN"): slam in, hold, fade out. Wire to events in later phases.</summary>
    public sealed class BannerView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _content;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private float _startScale = 2.5f;
        [SerializeField] private float _slamDuration = 0.3f;
        [SerializeField] private float _fadeInDuration = 0.1f;
        [SerializeField] private float _fadeOutDuration = 0.4f;
        [SerializeField] private float _shakeDuration = 0.2f;
        [SerializeField] private float _shakeStrength = 4f;
        [SerializeField] private int _shakeVibrato = 20;

        private Sequence _seq;

        private void Awake() => _group.alpha = 0f;

        private void OnEnable() => EventBus<ShowBannerEvent>.Subscribe(OnShowBanner);

        private void OnDisable()
        {
            EventBus<ShowBannerEvent>.Unsubscribe(OnShowBanner);
            _seq?.Kill();
            _seq = null;
        }

        private void OnShowBanner(ShowBannerEvent evt) => Show(evt.Text, evt.Color, evt.Hold);

        /// <summary>Shows the banner. <paramref name="hold"/> is seconds visible after the slam; hold &lt; 0 keeps it until <see cref="Hide"/>.</summary>
        public void Show(string text, Color color, float hold)
        {
            _seq?.Kill();
            _label.SetText(text);
            _label.color = color;
            _content.localScale = Vector3.one * _startScale;
            _content.anchoredPosition = Vector2.zero;
            _group.alpha = 0f;

            _seq = DOTween.Sequence().SetUpdate(true);
            _seq.Append(_group.DOFade(1f, _fadeInDuration));
            _seq.Join(_content.DOScale(1f, _slamDuration).SetEase(Ease.OutBack));
            _seq.Insert(_slamDuration, _content.DOShakeAnchorPos(_shakeDuration, _shakeStrength, _shakeVibrato));
            if (hold >= 0f)
            {
                _seq.AppendInterval(hold);
                _seq.Append(_group.DOFade(0f, _fadeOutDuration));
            }
        }

        public void Hide()
        {
            _seq?.Kill();
            _seq = DOTween.Sequence().SetUpdate(true).Append(_group.DOFade(0f, _fadeOutDuration));
        }
    }
}
