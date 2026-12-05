using DG.Tweening;
using EmberWick.Roguelite.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Hover / select scale + sfx for menu buttons. Pointer hover moves the selection so mouse and pad stay in sync.</summary>
    public sealed class MainMenuButtonFx : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler, IPointerClickHandler, ISubmitHandler
    {
        [SerializeField] private float _selectedScale = 1.06f;
        [SerializeField] private float _duration = 0.12f;
        [Tooltip("Wide rows (save slots) grow at most this many pixels so they never clip against their scroll viewport.")]
        [SerializeField] private float _maxGrowPixels = 6f;

        /// <summary>Frame until which hover sfx are muted (programmatic initial selection).</summary>
        private static int _muteUntilFrame = -1;

        private Selectable _selectable;
        private Tween _tween;
        private Vector3 _baseScale = Vector3.one;
        private bool _baseCaptured;

        /// <summary>Mutes the hover sound of selections made this frame.</summary>
        public static void MuteHoverThisFrame() => _muteUntilFrame = Time.frameCount;

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
        }

        private void OnEnable()
        {
            if (!_baseCaptured) { _baseScale = transform.localScale; _baseCaptured = true; }
        }

        private void OnDisable()
        {
            _tween?.Kill();
            _tween = null;
            if (_baseCaptured) transform.localScale = _baseScale;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!IsInteractable()) return;
            EventSystem es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject != gameObject) es.SetSelectedGameObject(gameObject);
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (!IsInteractable()) return;
            ScaleTo(SelectedFactor());
            if (Time.frameCount > _muteUntilFrame) MainMenuUiKit.PlaySfx(SfxId.UiHover);
        }

        public void OnDeselect(BaseEventData eventData) => ScaleTo(1f);

        public void OnPointerClick(PointerEventData eventData) => Clicked();

        public void OnSubmit(BaseEventData eventData) => Clicked();

        private void Clicked()
        {
            if (!IsInteractable()) { MainMenuUiKit.PlaySfx(SfxId.UiError); return; }
            MainMenuUiKit.PlaySfx(SfxId.UiClick);
            _tween?.Kill();
            transform.localScale = _baseScale;
            _tween = transform.DOPunchScale(_baseScale * 0.08f, 0.15f, 6, 0.5f).SetUpdate(true);
        }

        private bool IsInteractable() => _selectable == null || _selectable.IsInteractable();

        private float SelectedFactor()
        {
            var rt = transform as RectTransform;
            float width = rt != null ? rt.rect.width : 0f;
            return width > 0f ? Mathf.Min(_selectedScale, 1f + _maxGrowPixels / width) : _selectedScale;
        }

        private void ScaleTo(float factor)
        {
            _tween?.Kill();
            _tween = transform.DOScale(_baseScale * factor, _duration).SetUpdate(true);
        }
    }
}
