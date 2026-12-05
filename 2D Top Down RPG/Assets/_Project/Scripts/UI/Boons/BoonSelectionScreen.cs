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
    /// Boon card selection screen. Listens to <see cref="BoonOfferEvent"/>, staggers the cards in, handles
    /// navigation/choose/reroll and raises <see cref="BoonChosenEvent"/> / <see cref="BoonRerollRequestedEvent"/>.
    /// The game is paused while open, so every tween runs on unscaled time. Cards are pre-built (no Instantiate).
    /// </summary>
    public sealed class BoonSelectionScreen : MonoBehaviour
    {
        [Header("Parts")]
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private GameObject _content;
        [SerializeField] private Image _dim;
        [SerializeField] private Image _vignette;
        [SerializeField] private Image _flash;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private RectTransform _cardsRoot;
        [SerializeField] private RectTransform _flyTarget;
        [SerializeField] private BoonCardView[] _cards;
        [SerializeField] private Button _reroll;
        [SerializeField] private TMP_Text _rerollLabel;

        [Header("Layout")]
        [SerializeField] private float _cardWidth = 100f;
        [SerializeField] private float _cardSpacing = 12f;
        [SerializeField] private float _cardRestY = 0f;

        [Header("Timing")]
        [SerializeField] private float _staggerInterval = 0.08f;
        [SerializeField] private float _cardIntroDuration = 0.35f;
        [SerializeField] private float _fadeInDuration = 0.2f;
        [SerializeField] private float _fadeOutDuration = 0.2f;
        [SerializeField] private float _flyDuration = 0.4f;
        [SerializeField] private float _dismissDuration = 0.3f;
        [SerializeField] private float _dismissStagger = 0.04f;
        [SerializeField] private float _chooseFlashDuration = 0.15f;
        [SerializeField, Range(0f, 1f)] private float _chooseFlashAlpha = 0.35f;
        [SerializeField] private float _revealFlashDuration = 0.35f;

        [Header("Backdrop")]
        [SerializeField, Range(0f, 1f)] private float _dimAlpha = 0.7f;
        [SerializeField, Range(0f, 1f)] private float _vignetteAlpha = 0.65f;

        private Tween _hideTween;
        private Tween _unlockTween;
        private Tween _flashTween;
        private Tween _backdropTween;
        private TweenCallback _unlockCallback;
        private TweenCallback _finishCallback;
        private TweenCallback _deactivateCallback;
        private bool _open;
        private bool _locked;
        private int _count;
        private int _pendingIndex;
        private int _rerollsLeft;
        private IInputService _input;

        public bool IsOpen => _open;

        private void Awake()
        {
            BoonUiText.Ensure();
            _unlockCallback = Unlock;
            _finishCallback = FinishChoice;
            _deactivateCallback = Deactivate;
        }

        private void OnEnable()
        {
            EventBus<BoonOfferEvent>.Subscribe(OnOffer);
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i].Picked += OnCardPicked;
                _cards[i].Revealed += OnCardRevealed;
            }
            if (_reroll != null) _reroll.onClick.AddListener(OnRerollClicked);
            _open = false;
            _group.alpha = 0f;
            _content.SetActive(false);
        }

        private void OnDisable()
        {
            EventBus<BoonOfferEvent>.Unsubscribe(OnOffer);
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i].Picked -= OnCardPicked;
                _cards[i].Revealed -= OnCardRevealed;
                _cards[i].KillTweens();
            }
            if (_reroll != null) _reroll.onClick.RemoveListener(OnRerollClicked);
            KillScreenTweens();
            _open = false;
        }

        private void OnOffer(BoonOfferEvent e)
        {
            int n = e.Cards == null ? 0 : Mathf.Min(e.Cards.Length, _cards.Length);
            if (n == 0) return;

            bool wasOpen = _open;
            KillScreenTweens();
            _open = true;
            _locked = true;
            _count = n;
            _content.SetActive(true);
            _group.interactable = false;
            _group.blocksRaycasts = true;

            if (!wasOpen)
            {
                _group.alpha = 0f;
                _hideTween = _group.DOFade(1f, _fadeInDuration).SetUpdate(true);
                SetAlpha(_dim, 0f);
                SetAlpha(_vignette, 0f);
                _backdropTween = DOTween.Sequence().SetUpdate(true)
                    .Append(_dim.DOFade(_dimAlpha, _fadeInDuration * 2f))
                    .Join(_vignette.DOFade(_vignetteAlpha, _fadeInDuration * 2f));
                BoonUiAudio.Play(SfxId.RewardAppear);
            }
            SetAlpha(_flash, 0f);
            _title.text = Loc.Get(BoonUiText.KeyTitle);

            for (int i = 0; i < _cards.Length; i++)
            {
                BoonCardView card = _cards[i];
                if (i >= n) { card.KillTweens(); card.gameObject.SetActive(false); continue; }
                card.gameObject.SetActive(true);
                card.Index = i;
                float x = BoonCardLayout.GetX(n, i, _cardWidth, _cardSpacing);
                card.Bind(e.Cards[i], x, _cardRestY);
                card.PlayIntro(BoonStagger.GetDelay(i, _staggerInterval));
            }

            bool rerollVisible = e.RerollsLeft > 0 && _reroll != null;
            _rerollsLeft = e.RerollsLeft;
            if (_reroll != null)
            {
                _reroll.gameObject.SetActive(rerollVisible);
                UpdateRerollLabel();
            }
            SetupNavigation(n, rerollVisible);

            float total = BoonStagger.GetTotalDuration(n, _staggerInterval, _cardIntroDuration);
            _unlockTween = DOVirtual.DelayedCall(total, _unlockCallback, true);
        }

        private void Unlock()
        {
            if (!_open) return;
            _locked = false;
            _group.interactable = true;
            SelectDefaultCard();
        }

        private void Update()
        {
            if (!_open || _locked) return;
            if (_input == null) Services.TryGet(out _input);
            EventSystem es = EventSystem.current;
            if (es != null && _count > 0)
            {
                GameObject sel = es.currentSelectedGameObject;
                if (sel == null || !sel.activeInHierarchy)
                    SelectDefaultCard();
            }
            Gamepad pad = Gamepad.current;
            if (pad != null && pad.buttonNorth.wasPressedThisFrame && _reroll != null && _reroll.gameObject.activeSelf && _reroll.interactable)
                OnRerollClicked();
        }

        private void SelectDefaultCard()
        {
            EventSystem es = EventSystem.current;
            if (es != null && _count > 0) es.SetSelectedGameObject(_cards[_count / 2].gameObject);
        }

        private void UpdateRerollLabel()
        {
            if (_rerollLabel == null || _rerollsLeft <= 0) return;
            if (_input == null) Services.TryGet(out _input);
            string baseLabel = Loc.Get(BoonUiText.KeyReroll) + " (" + _rerollsLeft + ")";
            if (_input != null && _input.LastUsedGamepad)
            {
                string glyph = InputGlyphLogic.FormatControlPath("<Gamepad>/buttonNorth", _input.ActiveGamepadStyle, Loc.Current);
                _rerollLabel.text = baseLabel + " [" + glyph + "]";
            }
            else
            {
                _rerollLabel.text = baseLabel;
            }
        }

        private void SetupNavigation(int n, bool rerollVisible)
        {
            for (int i = 0; i < n; i++)
            {
                var nav = new Navigation { mode = Navigation.Mode.Explicit };
                nav.selectOnLeft = i > 0 ? _cards[i - 1] : null;
                nav.selectOnRight = i < n - 1 ? _cards[i + 1] : null;
                nav.selectOnDown = rerollVisible ? _reroll : null;
                _cards[i].navigation = nav;
            }
            if (rerollVisible)
            {
                var rn = new Navigation { mode = Navigation.Mode.Explicit };
                rn.selectOnUp = _cards[n / 2];
                _reroll.navigation = rn;
            }
        }

        private void OnCardPicked(BoonCardView card)
        {
            if (!_open || _locked) return;
            _locked = true;
            _group.interactable = false;
            _pendingIndex = card.Index;
            BoonUiAudio.Play(SfxId.CardSelect);

            _flashTween?.Kill();
            Color c = card.RarityColor;
            _flash.color = new Color(c.r, c.g, c.b, _chooseFlashAlpha);
            _flashTween = _flash.DOFade(0f, _chooseFlashDuration).SetUpdate(true);

            if (_reroll != null) _reroll.gameObject.SetActive(false);

            Vector2 target = _flyTarget != null ? (Vector2)_cardsRoot.InverseTransformPoint(_flyTarget.position) : Vector2.zero;
            Sequence choose = card.PlayChosen(target, _flyDuration);
            choose.OnComplete(_finishCallback);

            int k = 0;
            for (int i = 0; i < _count; i++)
            {
                if (i == card.Index) continue;
                float sign = i < card.Index ? -1f : 1f;
                _cards[i].PlayDismiss(k * _dismissStagger, _dismissDuration, sign);
                k++;
            }
        }

        private void FinishChoice()
        {
            _open = false;
            _hideTween?.Kill();
            _hideTween = _group.DOFade(0f, _fadeOutDuration).SetUpdate(true).OnComplete(_deactivateCallback);
            _group.blocksRaycasts = false;
            EventBus<BoonChosenEvent>.Raise(new BoonChosenEvent { Index = _pendingIndex });
        }

        private void Deactivate()
        {
            if (!_open) _content.SetActive(false);
        }

        private void OnCardRevealed(BoonCardView card)
        {
            BoonUiAudio.Play(SfxId.CardReveal);
            float a = BoonRarityPalette.GetRevealFlashAlpha(card.Rarity);
            if (a <= 0f) return;
            _flashTween?.Kill();
            Color c = card.RarityColor;
            _flash.color = new Color(c.r, c.g, c.b, a);
            _flashTween = _flash.DOFade(0f, _revealFlashDuration).SetUpdate(true);
        }

        private void OnRerollClicked()
        {
            if (!_open || _locked) return;
            _locked = true;
            _group.interactable = false;
            BoonUiAudio.Play(SfxId.UiClick);
            EventBus<BoonRerollRequestedEvent>.Raise(new BoonRerollRequestedEvent());
        }

        private void KillScreenTweens()
        {
            _hideTween?.Kill(); _hideTween = null;
            _unlockTween?.Kill(); _unlockTween = null;
            _flashTween?.Kill(); _flashTween = null;
            _backdropTween?.Kill(); _backdropTween = null;
        }

        private static void SetAlpha(Image img, float a)
        {
            Color c = img.color;
            c.a = a;
            img.color = c;
        }
    }
}
