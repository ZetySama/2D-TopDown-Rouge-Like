using System;
using DG.Tweening;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// One boon card: shows <see cref="BoonCardData"/>, reveal/hover/choose/dismiss animations.
    /// A Selectable so keyboard/gamepad navigation and Submit work through the EventSystem. All tweens use unscaled time.
    /// </summary>
    public sealed class BoonCardView : Selectable, ISubmitHandler, IPointerClickHandler
    {
        [Header("Parts")]
        [SerializeField] private RectTransform _rect;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _visual;
        [SerializeField] private Image _frame;
        [SerializeField] private Image _glow;
        [SerializeField] private Image _shine;
        [SerializeField] private Image _elementStripe;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _description;
        [SerializeField] private TMP_Text _rarityLabel;
        [SerializeField] private Image[] _pips;
        [SerializeField] private TMP_Text[] _pipLabels;
        [SerializeField] private GameObject _badge;
        [SerializeField] private Image _badgeBackground;
        [SerializeField] private TMP_Text _badgeLabel;
        [SerializeField] private Sprite[] _frameSprites;

        [Header("Look")]
        [SerializeField] private Color _pipOffColor = new Color(0.2f, 0.17f, 0.24f, 1f);
        [SerializeField] private Color _upgradeBadgeColor = new Color(0.30f, 0.85f, 0.48f, 1f);
        [SerializeField] private Color _duoBadgeColor = new Color(1f, 0.48f, 0.12f, 1f);

        [Header("Intro")]
        [SerializeField] private float _introDuration = 0.35f;
        [SerializeField] private float _introSlide = 120f;
        [SerializeField] private float _introStartScale = 0.85f;
        [SerializeField] private float _revealFlashDuration = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _revealShineAlpha = 0.7f;

        [Header("Hover")]
        [SerializeField] private float _hoverScale = 1.08f;
        [SerializeField] private float _hoverDuration = 0.15f;
        [SerializeField, Range(0f, 1f)] private float _hoverShineAlpha = 0.15f;
        [SerializeField] private float _tiltZ = 4f;
        [SerializeField] private float _tiltXY = 6f;
        [SerializeField] private float _tiltSmoothing = 14f;

        [Header("Idle sway")]
        [SerializeField] private float _swayAmplitude = 0.8f;
        [SerializeField] private float _swaySpeed = 1.3f;

        [Header("Choose / dismiss")]
        [SerializeField] private float _chosenGrowScale = 1.25f;
        [SerializeField] private float _chosenGrowDuration = 0.15f;
        [SerializeField] private float _dismissDropDistance = 90f;
        [SerializeField] private float _dismissSpin = 25f;

        private Tween _visualTween;
        private Sequence _intro;
        private Sequence _outro;
        private Tween _glowTween;
        private Tween _frameTween;
        private TweenCallback _revealCallback;
        private BoonCardData _data;
        private Color _rarityColor;
        private float _restY;
        private float _phase;
        private bool _hovered;
        private bool _interactiveVisual;
        private bool _glowLoops;
        private float _glowPeak;
        private IInputService _input;

        /// <summary>Raised when the player confirms this card (click or Submit).</summary>
        public event Action<BoonCardView> Picked;

        /// <summary>Raised once the reveal effect of this card starts (screen uses it for SFX/flash).</summary>
        public event Action<BoonCardView> Revealed;

        public int Index { get; set; }
        public Rarity Rarity => _data.Rarity;
        public Color RarityColor => _rarityColor;
        public RectTransform Rect => _rect;
        public bool IsHovered => _hovered;

        protected override void Awake()
        {
            base.Awake();
            _revealCallback = PlayRevealEffect;
            BoonUiText.Ensure();
        }

        protected override void OnDisable()
        {
            KillTweens();
            _hovered = false;
            base.OnDisable();
        }

        /// <summary>Fills the card from data and resets visual state (hidden until <see cref="PlayIntro"/>).</summary>
        public void Bind(in BoonCardData data, float x, float restY)
        {
            _data = data;
            _restY = restY;
            _rarityColor = BoonRarityPalette.GetRarityColor(data.Rarity);
            _phase = x * 0.05f + Index * 1.7f;

            int frameIndex = (int)data.Rarity;
            if (_frameSprites != null && frameIndex < _frameSprites.Length && _frameSprites[frameIndex] != null)
                _frame.sprite = _frameSprites[frameIndex];
            _frame.color = Color.white;
            _elementStripe.color = BoonRarityPalette.GetElementColor(data.Element, data.Rarity);

            _icon.sprite = data.Icon;
            _icon.enabled = data.Icon != null;
            _title.text = data.Title;
            _title.color = _rarityColor;
            _description.text = data.Description;
            _rarityLabel.text = Loc.Get(BoonUiText.RarityKey(data.Rarity));
            _rarityLabel.color = _rarityColor;

            for (int i = 0; i < _pips.Length; i++)
            {
                bool lit = BoonLevelPips.IsLit(i, data.Level);
                _pips[i].color = lit ? (Color)_rarityColor : _pipOffColor;
                if (i < _pipLabels.Length) _pipLabels[i].text = BoonLevelPips.Roman(i);
            }

            bool showBadge = data.IsUpgrade || data.IsDuo;
            _badge.SetActive(showBadge);
            if (showBadge)
            {
                _badgeBackground.color = data.IsDuo ? _duoBadgeColor : _upgradeBadgeColor;
                _badgeLabel.text = Loc.Get(data.IsDuo ? BoonUiText.KeyDuo : BoonUiText.KeyUpgrade);
            }

            KillTweens();
            _hovered = false;
            _interactiveVisual = false;
            _rect.anchoredPosition = new Vector2(x, restY - _introSlide);
            _rect.localRotation = Quaternion.identity;
            _rect.localScale = Vector3.one;
            _visual.localScale = Vector3.one * _introStartScale;
            _visual.localRotation = Quaternion.identity;
            _group.alpha = 0f;
            SetAlpha(_glow, 0f);
            SetAlpha(_shine, 0f);
        }

        /// <summary>Slides the card up from below with OutBack after <paramref name="delay"/> seconds.</summary>
        public void PlayIntro(float delay)
        {
            KillTweens();
            float x = _rect.anchoredPosition.x;
            _rect.anchoredPosition = new Vector2(x, _restY - _introSlide);
            _intro = DOTween.Sequence().SetUpdate(true).SetTarget(this);
            _intro.AppendInterval(delay);
            _intro.Append(_rect.DOAnchorPosY(_restY, _introDuration).SetEase(Ease.OutBack));
            _intro.Join(_group.DOFade(1f, _introDuration * 0.6f));
            _intro.Join(_visual.DOScale(1f, _introDuration).SetEase(Ease.OutBack));
            _intro.AppendCallback(_revealCallback);
        }

        private void PlayRevealEffect()
        {
            _interactiveVisual = true;
            _frameTween?.Kill();
            SetAlpha(_shine, _revealShineAlpha);
            _frameTween = _shine.DOFade(0f, _revealFlashDuration).SetUpdate(true);
            _glowPeak = BoonRarityPalette.GetRevealGlowAlpha(_data.Rarity);
            _glowLoops = BoonRarityPalette.LoopsGlow(_data.Rarity);
            _glow.color = new Color(_rarityColor.r, _rarityColor.g, _rarityColor.b, 0f);
            _glowTween?.Kill();
            if (_glowPeak > 0f)
            {
                if (_glowLoops)
                {
                    _glowTween = _glow.DOFade(_glowPeak, 0.6f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
                }
                else
                {
                    _glowTween = _glow.DOFade(_glowPeak, _revealFlashDuration).SetUpdate(true);
                }
            }
            Revealed?.Invoke(this);
        }

        /// <summary>Selected card: grows, glows, flies to <paramref name="target"/> (parent local space) and fades. Returns the sequence.</summary>
        public Sequence PlayChosen(Vector2 target, float flyDuration)
        {
            _interactiveVisual = false;
            KillTweens();
            _glow.color = new Color(_rarityColor.r, _rarityColor.g, _rarityColor.b, 0f);
            _outro = DOTween.Sequence().SetUpdate(true).SetTarget(this);
            _outro.Append(_visual.DOScale(_chosenGrowScale, _chosenGrowDuration).SetEase(Ease.OutBack));
            _outro.Join(_visual.DOLocalRotateQuaternion(Quaternion.identity, _chosenGrowDuration));
            _outro.Join(_glow.DOFade(1f, _chosenGrowDuration));
            _outro.Join(_shine.DOFade(0.6f, _chosenGrowDuration));
            _outro.Append(_rect.DOAnchorPos(target, flyDuration).SetEase(Ease.InBack));
            _outro.Join(_rect.DOScale(0.1f, flyDuration).SetEase(Ease.InQuad));
            _outro.Join(_group.DOFade(0f, flyDuration * 0.4f).SetDelay(flyDuration * 0.6f));
            return _outro;
        }

        /// <summary>Unselected card: spins slightly, fades and drops. <paramref name="spinSign"/> is -1 or 1.</summary>
        public void PlayDismiss(float delay, float duration, float spinSign)
        {
            _interactiveVisual = false;
            KillTweens();
            _outro = DOTween.Sequence().SetUpdate(true).SetTarget(this);
            _outro.AppendInterval(delay);
            _outro.Append(_rect.DOAnchorPosY(_rect.anchoredPosition.y - _dismissDropDistance, duration).SetEase(Ease.InQuad));
            _outro.Join(_rect.DOLocalRotate(new Vector3(0f, 0f, spinSign * _dismissSpin), duration).SetEase(Ease.InQuad));
            _outro.Join(_group.DOFade(0f, duration));
            _outro.Join(_visual.DOScale(0.9f, duration));
        }

        /// <summary>Stops every tween on this card (screen hide, rebind).</summary>
        public void KillTweens()
        {
            _intro?.Kill(); _intro = null;
            _outro?.Kill(); _outro = null;
            _visualTween?.Kill(); _visualTween = null;
            _glowTween?.Kill(); _glowTween = null;
            _frameTween?.Kill(); _frameTween = null;
        }

        private void Update()
        {
            if (_visual == null) return;
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;
            Vector3 target = Vector3.zero;
            if (_interactiveVisual)
            {
                if (_hovered) target = ComputeTilt();
                else target.z = Mathf.Sin(t * _swaySpeed + _phase) * _swayAmplitude;
            }
            Quaternion goal = Quaternion.Euler(target);
            _visual.localRotation = Quaternion.Slerp(_visual.localRotation, goal, 1f - Mathf.Exp(-_tiltSmoothing * dt));
        }

        private Vector3 ComputeTilt()
        {
            if (_input == null) Services.TryGet(out _input);
            if (_input != null && _input.LastUsedGamepad)
                return new Vector3(0f, 0f, Mathf.Sin(Time.unscaledTime * _swaySpeed + _phase) * _swayAmplitude);

            Vector2 n = Vector2.zero;
            Mouse mouse = Mouse.current;
            if (mouse != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, mouse.position.ReadValue(), null, out Vector2 local))
            {
                Rect r = _rect.rect;
                if (r.width > 0f && r.height > 0f)
                    n = new Vector2(Mathf.Clamp(local.x / (r.width * 0.5f), -1f, 1f), Mathf.Clamp(local.y / (r.height * 0.5f), -1f, 1f));
            }
            return new Vector3(-n.y * _tiltXY, n.x * _tiltXY, -n.x * _tiltZ);
        }

        // ---- Selection / pointer ---------------------------------------------------------

        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            if (IsInteractable() && _interactiveVisual) Select();
        }

        public override void OnPointerExit(PointerEventData eventData)
        {
            base.OnPointerExit(eventData);
            if (_hovered) SetHovered(false);
        }

        public override void OnSelect(BaseEventData eventData)
        {
            base.OnSelect(eventData);
            if (!_interactiveVisual) return;
            SetHovered(true);
            BoonUiAudio.Play(SfxId.UiHover);
        }

        public override void OnDeselect(BaseEventData eventData)
        {
            base.OnDeselect(eventData);
            if (_hovered) SetHovered(false);
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (IsInteractable() && _interactiveVisual) Picked?.Invoke(this);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (IsInteractable() && _interactiveVisual) Picked?.Invoke(this);
        }

        private void SetHovered(bool hovered)
        {
            _hovered = hovered;
            _visualTween?.Kill();
            if (!_interactiveVisual) return;
            _visualTween = DOTween.Sequence().SetUpdate(true)
                .Append(_visual.DOScale(hovered ? _hoverScale : 1f, _hoverDuration).SetEase(Ease.OutQuad))
                .Join(_shine.DOFade(hovered ? _hoverShineAlpha : 0f, _hoverDuration));
        }

        private static void SetAlpha(Image img, float a)
        {
            Color c = img.color;
            c.a = a;
            img.color = c;
        }
    }
}
