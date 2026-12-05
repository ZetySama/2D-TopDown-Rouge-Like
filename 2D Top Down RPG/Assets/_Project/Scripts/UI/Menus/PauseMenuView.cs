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
    /// Pause menu. Toggled by <see cref="IInputService.PausePressed"/> (works while UI input is on), freezes time through
    /// <see cref="ITimeService"/>. It never opens over another pauser (boon screen) or during a dialogue / menu / death
    /// state (<see cref="PauseGate"/>). Settings and Run Info are placeholders (disabled, "soon"). All tweens are unscaled.
    /// </summary>
    public sealed class PauseMenuView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private GameObject _content;
        [SerializeField] private Image _dim;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private Button _resume;
        [SerializeField] private Button _settings;
        [SerializeField] private Button _runInfo;
        [SerializeField] private Button _mainMenu;
        [SerializeField] private Button _quit;
        [SerializeField] private TMP_Text _resumeLabel;
        [SerializeField] private TMP_Text _settingsLabel;
        [SerializeField] private TMP_Text _runInfoLabel;
        [SerializeField] private TMP_Text _mainMenuLabel;
        [SerializeField] private TMP_Text _quitLabel;
        [SerializeField] private GameObject _confirmPanel;
        [SerializeField] private TMP_Text _confirmText;
        [SerializeField] private Button _confirmYes;
        [SerializeField] private Button _confirmNo;
        [SerializeField] private TMP_Text _confirmYesLabel;
        [SerializeField] private TMP_Text _confirmNoLabel;
        [SerializeField, Range(0f, 1f)] private float _dimAlpha = 0.65f;
        [SerializeField] private float _fadeDuration = 0.15f;
        [SerializeField] private float _slideOffset = 12f;

        private IInputService _input;
        private Tween _fade;
        private Tween _dimTween;
        private Tween _slide;
        private TweenCallback _deactivate;
        private Vector2 _restPos;
        private GameStateId _state = GameStateId.None;
        private bool _open;
        private bool _confirmOpen;
        private bool _dialogueOpen;

        public bool IsOpen => _open;

        private void Awake()
        {
            MenuUiText.Ensure();
            _deactivate = DeactivateContent;
            _restPos = _panel.anchoredPosition;
            _group.alpha = 0f;
            _content.SetActive(false);
            _confirmPanel.SetActive(false);
        }

        private void OnEnable()
        {
            EventBus<GameStateChangedEvent>.Subscribe(OnStateChanged);
            EventBus<DialogueLineEvent>.Subscribe(OnDialogueLine);
            EventBus<DialogueClosedEvent>.Subscribe(OnDialogueClosed);
            if (Services.TryGet<IInputService>(out _input)) _input.PausePressed += OnPausePressed;
            _resume.onClick.AddListener(Close);
            _mainMenu.onClick.AddListener(OpenConfirm);
            _quit.onClick.AddListener(OnQuit);
            _confirmYes.onClick.AddListener(OnConfirmYes);
            _confirmNo.onClick.AddListener(CloseConfirm);
        }

        private void OnDisable()
        {
            EventBus<GameStateChangedEvent>.Unsubscribe(OnStateChanged);
            EventBus<DialogueLineEvent>.Unsubscribe(OnDialogueLine);
            EventBus<DialogueClosedEvent>.Unsubscribe(OnDialogueClosed);
            if (_input != null) _input.PausePressed -= OnPausePressed;
            _input = null;
            _resume.onClick.RemoveListener(Close);
            _mainMenu.onClick.RemoveListener(OpenConfirm);
            _quit.onClick.RemoveListener(OnQuit);
            _confirmYes.onClick.RemoveListener(OnConfirmYes);
            _confirmNo.onClick.RemoveListener(CloseConfirm);
            KillTweens();
            if (_open) ReleasePause();
            _open = false;
            _confirmOpen = false;
        }

        private void OnStateChanged(GameStateChangedEvent evt)
        {
            _state = evt.To;
            if (_open && PauseGate.IsBlockedState(evt.To)) CloseInstant();
        }

        private void OnDialogueLine(DialogueLineEvent evt) => _dialogueOpen = true;

        private void OnDialogueClosed(DialogueClosedEvent evt) => _dialogueOpen = false;

        private void OnPausePressed()
        {
            if (_open)
            {
                if (_confirmOpen) CloseConfirm(); else Close();
                return;
            }
            bool timePaused = Services.TryGet<ITimeService>(out var time) && time.IsPaused;
            bool modalOpen = _input != null && _input.IsModalOpen;
            if (PauseGate.CanOpen(_open, timePaused, _state, _dialogueOpen, modalOpen)) Open();
        }

        private void Update()
        {
            if (!_open) return;
            EventSystem es = EventSystem.current;
            if (es != null)
            {
                GameObject sel = es.currentSelectedGameObject;
                if (sel == null || !sel.activeInHierarchy)
                    Select(_confirmOpen ? _confirmNo : _resume);
            }
            Gamepad pad = Gamepad.current;
            if (pad != null && pad.buttonEast.wasPressedThisFrame)
            {
                if (_confirmOpen) CloseConfirm(); else Close();
            }
        }

        public void Open()
        {
            if (_open) return;
            _open = true;
            _confirmOpen = false;
            _confirmPanel.SetActive(false);

            _title.SetText(Loc.Get(MenuUiText.PauseTitle));
            _resumeLabel.SetText(Loc.Get(MenuUiText.PauseResume));
            _settingsLabel.SetText(Loc.Get(MenuUiText.PauseSettings) + " (" + Loc.Get(MenuUiText.PauseSoon) + ")");
            _runInfoLabel.SetText(Loc.Get(MenuUiText.PauseRunInfo) + " (" + Loc.Get(MenuUiText.PauseSoon) + ")");
            _mainMenuLabel.SetText(Loc.Get(MenuUiText.PauseMainMenu));
            _quitLabel.SetText(Loc.Get(MenuUiText.PauseQuit));
            _confirmText.SetText(Loc.Get(MenuUiText.PauseConfirm));
            _confirmYesLabel.SetText(Loc.Get(MenuUiText.PauseYes));
            _confirmNoLabel.SetText(Loc.Get(MenuUiText.PauseNo));
            _settings.interactable = false;
            _runInfo.interactable = false;
            SetMainButtonsInteractable(true);
            SetupNavigation();

            if (Services.TryGet<ITimeService>(out var time)) time.SetPaused(true);
            if (_input != null)
            {
                _input.SetGameplayEnabled(false);
                _input.SetUIEnabled(true);
            }

            KillTweens();
            _content.SetActive(true);
            _group.alpha = 0f;
            _group.blocksRaycasts = true;
            _dim.color = new Color(0f, 0f, 0f, 0f);
            _panel.anchoredPosition = _restPos + new Vector2(0f, _slideOffset);
            _fade = _group.DOFade(1f, _fadeDuration).SetUpdate(true);
            _dimTween = _dim.DOFade(_dimAlpha, _fadeDuration).SetUpdate(true);
            _slide = _panel.DOAnchorPos(_restPos, _fadeDuration).SetEase(Ease.OutCubic).SetUpdate(true);
            Select(_resume);
            BoonUiAudio.Play(SfxId.UiClick);
        }

        public void Close()
        {
            if (!_open) return;
            _open = false;
            _confirmOpen = false;
            ReleasePause();
            BoonUiAudio.Play(SfxId.UiBack);
            KillTweens();
            _group.blocksRaycasts = false;
            _fade = _group.DOFade(0f, _fadeDuration).SetUpdate(true).OnComplete(_deactivate);
        }

        private void CloseInstant()
        {
            if (!_open) return;
            _open = false;
            _confirmOpen = false;
            ReleasePause();
            KillTweens();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            DeactivateContent();
        }

        private void ReleasePause()
        {
            if (Services.TryGet<ITimeService>(out var time)) time.SetPaused(false);
            if (_input != null) _input.SetGameplayEnabled(true);
        }

        private void DeactivateContent()
        {
            if (!_open) _content.SetActive(false);
        }

        private void OpenConfirm()
        {
            _confirmOpen = true;
            SetMainButtonsInteractable(false);
            _confirmPanel.SetActive(true);
            Select(_confirmNo);
            BoonUiAudio.Play(SfxId.UiClick);
        }

        private void CloseConfirm()
        {
            if (!_confirmOpen) return;
            _confirmOpen = false;
            _confirmPanel.SetActive(false);
            SetMainButtonsInteractable(true);
            Select(_mainMenu);
            BoonUiAudio.Play(SfxId.UiBack);
        }

        private void SetMainButtonsInteractable(bool value)
        {
            if (_resume != null) _resume.interactable = value;
            if (_mainMenu != null) _mainMenu.interactable = value;
            if (_quit != null) _quit.interactable = value;
        }

        private void SetupNavigation()
        {
            if (_resume != null && _mainMenu != null && _quit != null)
            {
                var rNav = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = _quit, selectOnDown = _mainMenu };
                var mNav = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = _resume, selectOnDown = _quit };
                var qNav = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = _mainMenu, selectOnDown = _resume };
                _resume.navigation = rNav;
                _mainMenu.navigation = mNav;
                _quit.navigation = qNav;
            }
            if (_confirmYes != null && _confirmNo != null)
            {
                var yesNav = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = _confirmNo, selectOnRight = _confirmNo };
                var noNav = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = _confirmYes, selectOnRight = _confirmYes };
                _confirmYes.navigation = yesNav;
                _confirmNo.navigation = noNav;
            }
        }

        private void OnConfirmYes()
        {
            BoonUiAudio.Play(SfxId.UiClick);
            CloseInstant();
            EventBus<NavigationRequestEvent>.Raise(new NavigationRequestEvent { Target = GameStateId.MainMenu });
        }

        private void OnQuit()
        {
            BoonUiAudio.Play(SfxId.UiClick);
            Application.Quit();
        }

        private static void Select(Selectable target)
        {
            EventSystem es = EventSystem.current;
            if (es != null && target != null) es.SetSelectedGameObject(target.gameObject);
        }

        private void KillTweens()
        {
            _fade?.Kill(); _dimTween?.Kill(); _slide?.Kill();
            _fade = _dimTween = _slide = null;
        }
    }
}
