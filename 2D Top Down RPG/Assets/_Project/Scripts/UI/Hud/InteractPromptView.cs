using DG.Tweening;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Small "[E] Take" bubble that follows a world position. Driven by <see cref="InteractPromptEvent"/>.
    /// The bubble's anchors must be the canvas center (anchorMin = anchorMax = 0.5) and the canvas Screen Space Overlay.
    /// </summary>
    public sealed class InteractPromptView : MonoBehaviour
    {
        [SerializeField] private RectTransform _bubble;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Vector2 _screenOffset = new Vector2(0f, 14f);
        [SerializeField] private float _bobAmplitude = 1.5f;
        [SerializeField] private float _bobSpeed = 4f;
        [SerializeField] private float _fadeDuration = 0.12f;
        [SerializeField] private float _popScale = 0.7f;
        [Tooltip("Bubble width = label preferred width (at full font size) + this padding, never below the authored width.")]
        [SerializeField] private float _horizontalPadding = 8f;

        private Camera _camera;
        private RectTransform _canvasRect;
        private Canvas _canvas;
        private IInputService _input;
        private Vector3 _world;
        private bool _visible;
        private string _rawText;
        private string _lastText;
        private Tween _tween;
        private float _minWidth = -1f;

        private void Awake()
        {
            _canvas = GetComponentInParent<Canvas>();
            if (_canvas != null) _canvasRect = _canvas.rootCanvas.transform as RectTransform;
            _group.alpha = 0f;
        }

        private void OnEnable()
        {
            EventBus<InteractPromptEvent>.Subscribe(OnPrompt);
            AttachInput();
        }

        private void OnDisable()
        {
            EventBus<InteractPromptEvent>.Unsubscribe(OnPrompt);
            DetachInput();
            _tween?.Kill();
            _tween = null;
            _visible = false;
        }

        private void AttachInput()
        {
            if (_input != null || !Services.TryGet(out _input)) return;
            _input.InputDeviceChanged += OnDeviceOrBindingsChanged;
            _input.BindingsChanged += OnBindingsChanged;
        }

        private void DetachInput()
        {
            if (_input == null) return;
            _input.InputDeviceChanged -= OnDeviceOrBindingsChanged;
            _input.BindingsChanged -= OnBindingsChanged;
            _input = null;
        }

        private void OnDeviceOrBindingsChanged(bool _) => RefreshDisplayedText();
        private void OnBindingsChanged() => RefreshDisplayedText();

        private void OnPrompt(InteractPromptEvent e)
        {
            _world = e.WorldPosition;
            if (e.Visible)
            {
                AttachInput();
                _rawText = string.IsNullOrEmpty(e.Text) ? Loc.Get("hud.interact") : e.Text;
                RefreshDisplayedText();
                bool wasVisible = _visible;
                _visible = true;
                UpdatePosition();
                if (!wasVisible)
                {
                    _tween?.Kill();
                    _bubble.localScale = Vector3.one * _popScale;
                    _tween = DOTween.Sequence().SetUpdate(true)
                        .Append(_group.DOFade(1f, _fadeDuration))
                        .Join(_bubble.DOScale(1f, _fadeDuration * 2f).SetEase(Ease.OutBack));
                }
            }
            else if (_visible)
            {
                _visible = false;
                _tween?.Kill();
                _tween = _group.DOFade(0f, _fadeDuration).SetUpdate(true);
            }
        }

        private void RefreshDisplayedText()
        {
            if (string.IsNullOrEmpty(_rawText)) return;
            string glyph = _input != null ? _input.GetBindingLabel("Interact") : string.Empty;
            string text = InputGlyphLogic.FormatInteractPrompt(_rawText, glyph);
            if (!string.Equals(text, _lastText))
            {
                _lastText = text;
                _label.text = text;
                FitBubble(text);
            }
        }

        // Grow the bubble to the text so long prompts ("[E] Zindana İn") are never shrunk to an unreadable size or ellipsized.
        private void FitBubble(string text)
        {
            if (_bubble == null || _label == null) return;
            if (_minWidth < 0f) _minWidth = _bubble.sizeDelta.x;
            float size = _label.enableAutoSizing ? _label.fontSizeMax : _label.fontSize;
            float saved = _label.fontSize;
            _label.fontSize = size;
            float width = _label.GetPreferredValues(text, float.PositiveInfinity, _bubble.sizeDelta.y).x + _horizontalPadding;
            _label.fontSize = saved;
            _bubble.sizeDelta = new Vector2(Mathf.Max(_minWidth, Mathf.Ceil(width)), _bubble.sizeDelta.y);
        }

        private void LateUpdate()
        {
            if (_visible) UpdatePosition();
        }

        private void UpdatePosition()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null || _canvasRect == null) return;

            Vector3 screen = _camera.WorldToScreenPoint(_world);
            if (screen.z < 0f) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out Vector2 local))
            {
                float bob = Mathf.Sin(Time.unscaledTime * _bobSpeed) * _bobAmplitude;
                _bubble.anchoredPosition = local + _screenOffset + new Vector2(0f, bob);
            }
        }
    }
}
