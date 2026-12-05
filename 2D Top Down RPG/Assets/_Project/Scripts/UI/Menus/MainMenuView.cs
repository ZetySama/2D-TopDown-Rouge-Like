using System;
using DG.Tweening;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Main menu: animated backdrop, title and Play / Settings / Credits / Quit buttons. It only raises C# events;
    /// <see cref="MainMenuController"/> routes them.
    /// </summary>
    public sealed class MainMenuView : MainMenuScreenBase
    {
        [SerializeField] private MainMenuBackdrop _backdrop;
        [SerializeField] private CanvasGroup _foreground;
        [SerializeField] private Image _titleGlow;
        [SerializeField] private RectTransform _title;
        [SerializeField] private Button _play;
        [SerializeField] private Button _settings;
        [SerializeField] private Button _credits;
        [SerializeField] private Button _quit;
        [SerializeField] private TMP_Text _version;
        [SerializeField] private Vector2 _buttonSize = new Vector2(120f, 20f);

        private Tween _glowPulse;
        private Tween _foregroundFade;

        public event Action PlayRequested;
        public event Action SettingsRequested;
        public event Action CreditsRequested;
        public event Action QuitRequested;

        protected override void BuildContent()
        {
            Transform root = transform;
            RectTransform back = MainMenuUiKit.Stretch("Backdrop", root);
            _backdrop = back.gameObject.AddComponent<MainMenuBackdrop>();
            _backdrop.Build(Theme);

            Image shade = MainMenuUiKit.NewImage(root, "Shade", Theme.Pixel, new Color(0f, 0f, 0f, 0.22f), false, false);
            MainMenuUiKit.Stretch(shade.rectTransform, 0f);

            RectTransform fg = MainMenuUiKit.Stretch("Foreground", root);
            _foreground = fg.gameObject.AddComponent<CanvasGroup>();

            _titleGlow = MainMenuUiKit.NewImage(fg, "TitleGlow", null, new Color(1f, 0.42f, 0.1f, 0.4f), false, false);
            var glowRt = _titleGlow.rectTransform;
            glowRt.anchorMin = glowRt.anchorMax = new Vector2(0.5f, 0.5f);
            glowRt.sizeDelta = new Vector2(360f, 90f);
            glowRt.anchoredPosition = new Vector2(0f, 72f);

            TextMeshProUGUI title = MainMenuUiKit.NewText(fg, "Title", Theme, "menu.title", 40f, MainMenuUiKit.Ember, TextAlignmentOptions.Center);
            _title = title.rectTransform;
            _title.anchorMin = _title.anchorMax = new Vector2(0.5f, 0.5f);
            _title.sizeDelta = new Vector2(420f, 50f);
            _title.anchoredPosition = new Vector2(0f, 72f);

            RectTransform column = MainMenuUiKit.Center("Buttons", fg, new Vector2(_buttonSize.x, 4f * _buttonSize.y + 3f * 6f), new Vector2(0f, -38f));
            MainMenuUiKit.AddVertical(column.gameObject, 6f, 0, TextAnchor.UpperCenter);
            _play = MainMenuUiKit.NewButton(column, "Play", Theme, "menu.play", _buttonSize, 10f);
            _settings = MainMenuUiKit.NewButton(column, "Settings", Theme, "menu.settings", _buttonSize, 10f);
            _credits = MainMenuUiKit.NewButton(column, "Credits", Theme, "menu.credits", _buttonSize, 10f);
            _quit = MainMenuUiKit.NewButton(column, "Quit", Theme, "menu.quit", _buttonSize, 10f);

            TextMeshProUGUI version = MainMenuUiKit.NewText(fg, "Version", Theme, null, 6f, MainMenuUiKit.Muted, TextAlignmentOptions.BottomRight);
            version.rectTransform.anchorMin = version.rectTransform.anchorMax = new Vector2(1f, 0f);
            version.rectTransform.pivot = new Vector2(1f, 0f);
            version.rectTransform.sizeDelta = new Vector2(120f, 10f);
            version.rectTransform.anchoredPosition = new Vector2(-6f, 4f);
            _version = version;
        }

        protected override void OnWire()
        {
            if (_titleGlow != null) _titleGlow.sprite = MainMenuUiKit.GlowSprite();
            if (_version != null) _version.text = "v" + Application.version;
            _play.onClick.AddListener(OnPlay);
            _settings.onClick.AddListener(OnSettings);
            _credits.onClick.AddListener(OnCredits);
            _quit.onClick.AddListener(OnQuit);
            if (Application.platform == RuntimePlatform.WebGLPlayer) _quit.gameObject.SetActive(false);
        }

        protected override void OnUnwire()
        {
            _glowPulse?.Kill();
            _foregroundFade?.Kill();
            if (_play != null) _play.onClick.RemoveListener(OnPlay);
            if (_settings != null) _settings.onClick.RemoveListener(OnSettings);
            if (_credits != null) _credits.onClick.RemoveListener(OnCredits);
            if (_quit != null) _quit.onClick.RemoveListener(OnQuit);
        }

        protected override void OnShown()
        {
            _foreground.alpha = 1f;
            _foreground.interactable = true;
            _foreground.blocksRaycasts = true;
            _title.localScale = Vector3.one;
            _title.DOPunchScale(Vector3.one * 0.06f, 0.4f, 5, 0.6f).SetUpdate(true);
            _glowPulse?.Kill();
            if (_titleGlow != null)
            {
                Color c = _titleGlow.color;
                c.a = 0.5f;
                _titleGlow.color = c;
                _glowPulse = _titleGlow.DOFade(0.15f, 0.9f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
            }
            if (Services.TryGet(out IAudioService audio)) audio.PlayMusic(MusicId.Menu);
        }

        protected override void OnHiding()
        {
            _glowPulse?.Kill();
        }

        protected override GameObject FirstSelected() => _play != null ? _play.gameObject : null;
        protected override bool CanRecoverFocus() => _foreground != null && _foreground.interactable;

        /// <summary>Hides title and buttons but keeps the animated backdrop (a sub-screen is open on top).</summary>
        public void EnterSubScreen()
        {
            _foreground.interactable = false;
            _foreground.blocksRaycasts = false;
            _foregroundFade?.Kill();
            _foregroundFade = _foreground.DOFade(0f, 0.15f).SetUpdate(true);
        }

        /// <summary>Brings title and buttons back after a sub-screen closed; selects <paramref name="focus"/> when given.</summary>
        public void ReturnFromSubScreen(Button focus = null)
        {
            _foreground.interactable = true;
            _foreground.blocksRaycasts = true;
            _foregroundFade?.Kill();
            _foregroundFade = _foreground.DOFade(1f, 0.15f).SetUpdate(true);
            MainMenuUiKit.Select((focus != null ? focus : _play).gameObject);
        }

        public Button PlayButton => _play;
        public Button SettingsButton => _settings;
        public Button CreditsButton => _credits;

        private void OnPlay() => PlayRequested?.Invoke();
        private void OnSettings() => SettingsRequested?.Invoke();
        private void OnCredits() => CreditsRequested?.Invoke();
        private void OnQuit() => QuitRequested?.Invoke();

        /// <summary>Back on the main menu does nothing.</summary>
        protected override void HandleBack() { }
    }
}
