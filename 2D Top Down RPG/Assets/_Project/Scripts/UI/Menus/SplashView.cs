using System;
using DG.Tweening;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Splash: pixel studio logo, then the game title with an ember glow. Any key / click / pad button skips it.
    /// Raises <see cref="Finished"/> when done; it does NOT request navigation (that reloaded the MainMenu scene and replayed the
    /// splash forever). The splash is shown once per application session (<see cref="AlreadyShown"/>).
    /// </summary>
    public sealed class SplashView : MainMenuScreenBase
    {
        [SerializeField] private CanvasGroup _studioGroup;
        [SerializeField] private CanvasGroup _titleGroup;
        [SerializeField] private RectTransform _titleRoot;
        [SerializeField] private Image _glow;
        [SerializeField] private Image _studioGlow;
        [SerializeField] private CanvasGroup _hintGroup;
        [SerializeField] private float _studioFade = 0.6f;
        [SerializeField] private float _studioHold = 1.3f;
        [SerializeField] private float _titleFade = 0.9f;
        [SerializeField] private float _titleHold = 2.0f;
        [SerializeField] private float _inputGrace = 0.25f;

        private static bool s_shown;

        private Sequence _sequence;
        private Tween _pulse;
        private bool _playing;
        private float _playStart;

        /// <summary>True once the splash has been played (or skipped) in this application session.</summary>
        public static bool AlreadyShown => s_shown;

        /// <summary>Raised once when the splash ended or was skipped.</summary>
        public event Action Finished;

        protected override void BuildContent()
        {
            Transform root = transform;
            Image black = MainMenuUiKit.NewImage(root, "Black", Theme.Pixel, Color.black, false, true);
            MainMenuUiKit.Stretch(black.rectTransform, 0f);

            // Studio logo (text-based pixel logo).
            var studio = MainMenuUiKit.Stretch("Studio", root);
            _studioGroup = studio.gameObject.AddComponent<CanvasGroup>();
            _studioGlow = MainMenuUiKit.NewImage(studio, "Glow", null, new Color(1f, 0.48f, 0.12f, 0.35f), false, false);
            ((RectTransform)_studioGlow.transform).anchorMin = ((RectTransform)_studioGlow.transform).anchorMax = new Vector2(0.5f, 0.5f);
            ((RectTransform)_studioGlow.transform).sizeDelta = new Vector2(260f, 90f);
            TextMeshProUGUI logo = MainMenuUiKit.NewText(studio, "Logo", Theme, null, 26f, MainMenuUiKit.TextCol, TextAlignmentOptions.Center);
            logo.richText = true;
            logo.text = "<color=#FF7A1F>EMBER</color>WICK";
            var logoRt = (RectTransform)logo.transform;
            logoRt.anchorMin = logoRt.anchorMax = new Vector2(0.5f, 0.5f);
            logoRt.sizeDelta = new Vector2(300f, 36f);
            logoRt.anchoredPosition = new Vector2(0f, 6f);
            TextMeshProUGUI games = MainMenuUiKit.NewText(studio, "Games", Theme, null, 12f, MainMenuUiKit.Muted, TextAlignmentOptions.Center);
            games.text = "G A M E S";
            var gamesRt = (RectTransform)games.transform;
            gamesRt.anchorMin = gamesRt.anchorMax = new Vector2(0.5f, 0.5f);
            gamesRt.sizeDelta = new Vector2(200f, 16f);
            gamesRt.anchoredPosition = new Vector2(0f, -18f);

            // Game title.
            _titleRoot = MainMenuUiKit.Stretch("Title", root);
            _titleGroup = _titleRoot.gameObject.AddComponent<CanvasGroup>();
            _glow = MainMenuUiKit.NewImage(_titleRoot, "Glow", null, new Color(1f, 0.42f, 0.1f, 0.5f), false, false);
            var glowRt = (RectTransform)_glow.transform;
            glowRt.anchorMin = glowRt.anchorMax = new Vector2(0.5f, 0.5f);
            glowRt.sizeDelta = new Vector2(380f, 120f);
            TextMeshProUGUI title = MainMenuUiKit.NewText(_titleRoot, "Text", Theme, "menu.title", 44f, MainMenuUiKit.Ember, TextAlignmentOptions.Center);
            var titleRt = (RectTransform)title.transform;
            titleRt.anchorMin = titleRt.anchorMax = new Vector2(0.5f, 0.5f);
            titleRt.sizeDelta = new Vector2(420f, 56f);
            titleRt.anchoredPosition = new Vector2(0f, 4f);

            TextMeshProUGUI hint = MainMenuUiKit.NewText(root, "Hint", Theme, "menu.skip_hint", 7f, MainMenuUiKit.Muted, TextAlignmentOptions.Center);
            var hintRt = (RectTransform)hint.transform;
            hintRt.anchorMin = new Vector2(0.5f, 0f);
            hintRt.anchorMax = new Vector2(0.5f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.sizeDelta = new Vector2(300f, 12f);
            hintRt.anchoredPosition = new Vector2(0f, 8f);
            _hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
        }

        protected override void OnWire()
        {
            Sprite glow = MainMenuUiKit.GlowSprite();
            if (_glow != null) _glow.sprite = glow;
            if (_studioGlow != null) _studioGlow.sprite = glow;
            ResetVisuals();
        }

        protected override void OnUnwire()
        {
            KillTweens();
        }

        /// <summary>Shows the splash and starts the timed sequence.</summary>
        public void Play()
        {
            Show();
            KillTweens();
            ResetVisuals();
            s_shown = true;
            _playing = true;
            _playStart = Time.unscaledTime;

            _titleRoot.localScale = Vector3.one * 0.88f;
            _sequence = DOTween.Sequence().SetUpdate(true).SetTarget(this);
            _sequence.Append(_studioGroup.DOFade(1f, _studioFade));
            _sequence.AppendInterval(_studioHold);
            _sequence.Append(_studioGroup.DOFade(0f, _studioFade));
            _sequence.Append(_titleGroup.DOFade(1f, _titleFade));
            _sequence.Join(_titleRoot.DOScale(1f, _titleFade).SetEase(Ease.OutCubic));
            _sequence.AppendCallback(StartPulse);
            _sequence.AppendInterval(_titleHold);
            _sequence.OnComplete(Finish);
            _hintGroup.DOFade(0.7f, 0.6f).SetDelay(0.8f).SetUpdate(true).SetTarget(this);
        }

        private void ResetVisuals()
        {
            if (_studioGroup != null) _studioGroup.alpha = 0f;
            if (_titleGroup != null) _titleGroup.alpha = 0f;
            if (_hintGroup != null) _hintGroup.alpha = 0f;
            if (_titleRoot != null) _titleRoot.localScale = Vector3.one;
        }

        private void StartPulse()
        {
            if (_glow == null) return;
            _pulse?.Kill();
            Color c = _glow.color;
            c.a = 0.55f;
            _glow.color = c;
            _pulse = _glow.DOFade(0.2f, 0.7f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
        }

        private void KillTweens()
        {
            _sequence?.Kill();
            _sequence = null;
            _pulse?.Kill();
            _pulse = null;
            DOTween.Kill(this);
        }

        protected override void Update()
        {
            base.Update();
            if (!_playing || Time.unscaledTime - _playStart < _inputGrace) return;
            if (AnyPressedThisFrame()) Skip();
        }

        private static bool AnyPressedThisFrame()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame) return true;
            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) return true;
            Gamepad pad = Gamepad.current;
            return pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame
                || pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame
                || pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame
                || pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame
                || pad.leftTrigger.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame);
        }

        /// <summary>Ends the splash right now.</summary>
        public void Skip()
        {
            if (!_playing) return;
            Finish();
        }

        private void Finish()
        {
            if (!_playing) return;
            _playing = false;
            KillTweens();
            Hide();
            Finished?.Invoke();
        }

        protected override void HandleBack() => Skip();
    }
}
