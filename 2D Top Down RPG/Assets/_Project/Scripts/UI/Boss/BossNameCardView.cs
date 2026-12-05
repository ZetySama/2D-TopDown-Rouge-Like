using DG.Tweening;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Boss name card: each letter slams in (scale 2→1 with a small rotation shake) 0.04 s apart, the title fades in
    /// below, then everything fades out. Letters are pre-built slots (no Instantiate). Unscaled-time tweens.
    /// </summary>
    public sealed class BossNameCardView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private TMP_Text[] _letters;
        [SerializeField] private CanvasGroup _titleGroup;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private float _letterInterval = 0.04f;
        [SerializeField] private float _letterDuration = 0.18f;
        [SerializeField] private float _startScale = 2f;
        [SerializeField] private float _shakeDuration = 0.15f;
        [SerializeField] private float _shakeStrength = 12f;
        [SerializeField] private int _shakeVibrato = 18;
        [SerializeField] private float _titleFadeDuration = 0.3f;
        [SerializeField] private float _holdSeconds = 2.2f;
        [SerializeField] private float _fadeOutDuration = 0.5f;
        [SerializeField] private Color _nameColor = new Color(0.949f, 0.910f, 0.835f, 1f);

        private Sequence _seq;

        private void Awake() => HideInstant();

        private void OnEnable() => EventBus<BossNameCardEvent>.Subscribe(OnNameCard);

        private void OnDisable()
        {
            EventBus<BossNameCardEvent>.Unsubscribe(OnNameCard);
            _seq?.Kill();
            _seq = null;
        }

        private void OnNameCard(BossNameCardEvent evt) => Show(evt.Name, evt.Title);

        public void Show(string bossName, string title)
        {
            _seq?.Kill();
            string text = bossName ?? string.Empty;
            int count = Mathf.Min(text.Length, _letters.Length);
            _group.alpha = 1f;
            _titleGroup.alpha = 0f;
            _title.SetText(title ?? string.Empty);

            _seq = DOTween.Sequence().SetUpdate(true);
            for (int i = 0; i < _letters.Length; i++)
            {
                TMP_Text letter = _letters[i];
                bool used = i < count;
                letter.gameObject.SetActive(used);
                if (!used) continue;

                char c = text[i];
                letter.SetText(c == ' ' ? "\u00A0" : c.ToString());
                letter.color = new Color(_nameColor.r, _nameColor.g, _nameColor.b, 0f);
                RectTransform rt = letter.rectTransform;
                rt.localScale = Vector3.one * _startScale;
                rt.localRotation = Quaternion.identity;

                float at = BossNameCardTiming.LetterDelay(i, _letterInterval);
                _seq.Insert(at, rt.DOScale(1f, _letterDuration).SetEase(Ease.OutBack).SetUpdate(true));
                _seq.Insert(at, letter.DOFade(1f, _letterDuration * 0.5f).SetUpdate(true));
                _seq.Insert(at + _letterDuration * 0.6f, rt.DOShakeRotation(_shakeDuration, new Vector3(0f, 0f, _shakeStrength), _shakeVibrato).SetUpdate(true));
            }

            float slamEnd = BossNameCardTiming.SlamEndTime(count, _letterInterval, _letterDuration);
            _seq.Insert(slamEnd, _titleGroup.DOFade(1f, _titleFadeDuration).SetUpdate(true));
            _seq.Insert(slamEnd + _titleFadeDuration + _holdSeconds, _group.DOFade(0f, _fadeOutDuration).SetUpdate(true));
        }

        public void HideInstant()
        {
            _seq?.Kill();
            _seq = null;
            _group.alpha = 0f;
        }
    }
}
