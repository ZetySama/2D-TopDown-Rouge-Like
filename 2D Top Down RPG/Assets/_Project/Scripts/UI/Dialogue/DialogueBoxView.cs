using DG.Tweening;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Bottom-centre dialogue box: left portrait frame, coloured speaker name on its own line, typewriter body text below
    /// (TMP <c>maxVisibleCharacters</c>, so rich text tags are skipped) with a hover blip every second glyph.
    /// Any key / click / pad button (except Esc / East) completes a running typewriter, or raises
    /// <see cref="DialogueAdvanceRequestedEvent"/> when the line is complete. Esc / gamepad East raises
    /// <see cref="CinematicSkipRequestedEvent"/> at any moment (ends the whole conversation).
    /// Gameplay owns advancing: it sends the next <see cref="DialogueLineEvent"/> or <see cref="DialogueClosedEvent"/>.
    /// Lines flagged <see cref="DialogueLineEvent.LocksInput"/> disable gameplay input while the box is open.
    /// </summary>
    public sealed class DialogueBoxView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private Image _portrait;
        [SerializeField] private GameObject _portraitFrame;
        [SerializeField] private RectTransform _textRoot;
        [SerializeField] private float _textLeftWithPortrait = 64f;
        [SerializeField] private float _textLeftNoPortrait = 12f;
        [SerializeField] private TMP_Text _speaker;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private TMP_Text _skipHint;
        [SerializeField] private float _secondsPerChar = 0.025f;
        [SerializeField] private int _blipEveryChars = 2;
        [SerializeField] private float _fadeDuration = 0.2f;
        [SerializeField] private float _slideOffset = -16f;

        private Tween _fade;
        private Tween _slide;
        private Vector2 _restPos;
        private bool _open;
        private bool _typing;
        private float _elapsed;
        private int _total;
        private int _visible;
        private int _lineFrame = -1;
        private bool _inputLocked;
        private IInputService _input;

        public bool IsOpen => _open;
        public bool IsTyping => _typing;

        private void Awake()
        {
            MenuUiText.Ensure();
            _restPos = _panel.anchoredPosition;
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _skipHint.SetText(Loc.Get(MenuUiText.DialogueSkip));
        }

        private void OnEnable()
        {
            EventBus<DialogueLineEvent>.Subscribe(OnLine);
            EventBus<DialogueClosedEvent>.Subscribe(OnClosed);
            AttachInput();
            RefreshSkipHint();
        }

        private void OnDisable()
        {
            EventBus<DialogueLineEvent>.Unsubscribe(OnLine);
            EventBus<DialogueClosedEvent>.Unsubscribe(OnClosed);
            DetachInput();
            _fade?.Kill(); _slide?.Kill();
            _fade = _slide = null;
            _open = false;
            _typing = false;
            SetInputLocked(false);
        }

        private void AttachInput()
        {
            if (_input != null || !Services.TryGet(out _input)) return;
            _input.InputDeviceChanged += OnDeviceChanged;
            _input.BindingsChanged += RefreshSkipHint;
        }

        private void DetachInput()
        {
            if (_input == null) return;
            _input.InputDeviceChanged -= OnDeviceChanged;
            _input.BindingsChanged -= RefreshSkipHint;
            _input = null;
        }

        private void OnDeviceChanged(bool _) => RefreshSkipHint();

        private void RefreshSkipHint()
        {
            if (_skipHint == null) return;
            string raw = Loc.Get(MenuUiText.DialogueSkip);
            string glyph = _input != null ? _input.GetBindingLabel("Cancel", true) : string.Empty;
            _skipHint.SetText(InputGlyphLogic.FormatSkipHint(raw, glyph));
        }

        private void OnLine(DialogueLineEvent evt)
        {
            AttachInput();
            RefreshSkipHint();
            bool wasOpen = _open;
            _open = true;
            _speaker.SetText(evt.Speaker ?? string.Empty);
            _speaker.color = evt.SpeakerColor.a > 0f ? evt.SpeakerColor : UiColors.Ember;
            bool hasPortrait = evt.Portrait != null;
            GameObject frame = _portraitFrame != null ? _portraitFrame : _portrait.gameObject;
            frame.SetActive(hasPortrait);
            if (hasPortrait) _portrait.sprite = evt.Portrait;
            if (_textRoot != null)
            {
                Vector2 min = _textRoot.offsetMin;
                min.x = hasPortrait ? _textLeftWithPortrait : _textLeftNoPortrait;
                _textRoot.offsetMin = min;
            }
            _lineFrame = Time.frameCount;
            if (evt.LocksInput) SetInputLocked(true);

            _body.SetText(evt.Text ?? string.Empty);
            _body.maxVisibleCharacters = 0;
            _total = TypewriterMath.CountVisible(evt.Text);
            _visible = 0;
            _elapsed = 0f;
            _typing = _total > 0;
            if (!_typing) _body.maxVisibleCharacters = int.MaxValue;

            if (!wasOpen) Fade(true);
        }

        private void OnClosed(DialogueClosedEvent evt)
        {
            if (!_open) return;
            _open = false;
            _typing = false;
            SetInputLocked(false);
            Fade(false);
        }

        private void SetInputLocked(bool locked)
        {
            if (_inputLocked == locked) return;
            if (_input == null && !Services.TryGet(out _input)) return;
            _inputLocked = locked;
            _input.SetGameplayEnabled(!locked);
        }

        private void Fade(bool show)
        {
            _fade?.Kill(); _slide?.Kill();
            _group.blocksRaycasts = false;
            if (show)
            {
                _panel.anchoredPosition = _restPos + new Vector2(0f, _slideOffset);
                _slide = _panel.DOAnchorPos(_restPos, _fadeDuration).SetEase(Ease.OutCubic).SetUpdate(true);
            }
            _fade = _group.DOFade(show ? 1f : 0f, _fadeDuration).SetUpdate(true);
        }

        private void Update()
        {
            if (!_open) return;

            if (_typing)
            {
                _elapsed += Time.unscaledDeltaTime;
                int v = TypewriterMath.VisibleAt(_elapsed, _secondsPerChar, _total);
                if (v != _visible)
                {
                    if (TypewriterMath.ShouldBlip(_visible, v, _blipEveryChars)) PlayBlip();
                    _visible = v;
                    _body.maxVisibleCharacters = v;
                    if (v >= _total) Finish();
                }
            }

            switch (DialogueInputLogic.Resolve(AnyPressed(), SkipPressed(), _typing, Time.frameCount == _lineFrame))
            {
                case DialogueInputAction.CompleteLine: CompleteLine(); break;
                case DialogueInputAction.Advance: EventBus<DialogueAdvanceRequestedEvent>.Raise(new DialogueAdvanceRequestedEvent()); break;
                case DialogueInputAction.Skip: EventBus<CinematicSkipRequestedEvent>.Raise(new CinematicSkipRequestedEvent()); break;
            }
        }

        /// <summary>Completes the typewriter instantly (no-op when already complete).</summary>
        public void CompleteLine()
        {
            if (!_typing) return;
            _visible = _total;
            _body.maxVisibleCharacters = int.MaxValue;
            Finish();
        }

        private void Finish() => _typing = false;

        private static void PlayBlip()
        {
            if (Services.TryGet<IAudioService>(out var audio)) audio.PlaySfx(SfxId.UiHover);
        }

        /// <summary>Any key / mouse button / pad face button except the skip inputs (Esc, East).</summary>
        private static bool AnyPressed()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame && !kb.escapeKey.wasPressedThisFrame) return true;
            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame)) return true;
            Gamepad pad = Gamepad.current;
            return pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame);
        }

        private static bool SkipPressed()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) return true;
            Gamepad pad = Gamepad.current;
            return pad != null && pad.buttonEast.wasPressedThisFrame;
        }
    }
}
