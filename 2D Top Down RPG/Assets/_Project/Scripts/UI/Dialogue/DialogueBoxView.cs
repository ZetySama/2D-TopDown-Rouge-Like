using DG.Tweening;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Bottom-centre dialogue box: left portrait, coloured speaker name, typewriter body text (TMP
    /// <c>maxVisibleCharacters</c>, so rich text tags are skipped) with a hover blip every second glyph.
    /// Submit/click completes the line; Esc/gamepad East raises <see cref="CinematicSkipRequestedEvent"/>.
    /// Gameplay owns advancing: it sends the next <see cref="DialogueLineEvent"/> or <see cref="DialogueClosedEvent"/>.
    /// </summary>
    public sealed class DialogueBoxView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private Image _portrait;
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
        }

        private void OnDisable()
        {
            EventBus<DialogueLineEvent>.Unsubscribe(OnLine);
            EventBus<DialogueClosedEvent>.Unsubscribe(OnClosed);
            _fade?.Kill(); _slide?.Kill();
            _fade = _slide = null;
            _open = false;
            _typing = false;
        }

        private void OnLine(DialogueLineEvent evt)
        {
            bool wasOpen = _open;
            _open = true;
            _speaker.SetText(evt.Speaker ?? string.Empty);
            _speaker.color = evt.SpeakerColor.a > 0f ? evt.SpeakerColor : UiColors.Ember;
            bool hasPortrait = evt.Portrait != null;
            _portrait.gameObject.SetActive(hasPortrait);
            if (hasPortrait) _portrait.sprite = evt.Portrait;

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
            Fade(false);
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

            if (SubmitPressed()) CompleteLine();
            if (SkipPressed()) EventBus<CinematicSkipRequestedEvent>.Raise(new CinematicSkipRequestedEvent());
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

        private static bool SubmitPressed()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)) return true;
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
            Gamepad pad = Gamepad.current;
            return pad != null && pad.buttonSouth.wasPressedThisFrame;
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
