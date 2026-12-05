using System;
using DG.Tweening;
using EmberWick.Roguelite.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Base for the menu screens: a canvas root with a CanvasGroup, fade in/out on unscaled time, gamepad / keyboard
    /// cancel (Back) handling and a first-selected helper. The hierarchy is built once by <see cref="Build"/> (editor
    /// builder bakes it into the scene / prefab; at runtime Awake builds it when missing).
    /// </summary>
    public abstract class MainMenuScreenBase : MonoBehaviour, ICancelHandler
    {
        [SerializeField] private MainMenuTheme _theme = new MainMenuTheme();
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private int _sortingOrder = 10;
        [SerializeField] private bool _startHidden = true;
        [SerializeField] private float _fadeSeconds = 0.18f;
        [SerializeField, HideInInspector] private bool _built;

        private Tween _fade;
        private GameObject _lastCheckedSelection;
        private Selectable _lastCheckedSelectable;
        private IInputService _inputService;

        /// <summary>Raised when the player asks to go back (Cancel / Back button). The owner decides what to do.</summary>
        public event Action BackRequested;

        public bool IsOpen { get; private set; }
        protected MainMenuTheme Theme => _theme;
        protected CanvasGroup Group => _group;

        protected virtual void Awake()
        {
            MainMenuLoc.EnsureRegistered();
            Build();
            OnWire();
            ApplyVisible(!_startHidden, true);
        }

        protected virtual void OnDestroy()
        {
            _fade?.Kill();
            OnUnwire();
        }

        /// <summary>Creates the child hierarchy once. Safe to call repeatedly; used by the editor builder.</summary>
        public void Build()
        {
            if (_built) return;
            _group = MainMenuUiKit.SetupCanvasRoot(gameObject, _sortingOrder);
            BuildContent();
            _built = true;
        }

        /// <summary>Editor builder: assigns the shared theme before <see cref="Build"/>.</summary>
        public void SetTheme(MainMenuTheme theme, int sortingOrder)
        {
            _theme = theme;
            _sortingOrder = sortingOrder;
        }

        /// <summary>Creates children under this transform. Store widget references in serialized private fields.</summary>
        protected abstract void BuildContent();

        /// <summary>Hook listeners (Button.onClick etc.). Runs every Awake; listeners are not serialized.</summary>
        protected virtual void OnWire() { }

        protected virtual void OnUnwire() { }

        protected virtual void OnShown() { }

        protected virtual void OnHiding() { }

        /// <summary>Object that gets selection when the screen opens.</summary>
        protected virtual GameObject FirstSelected() => null;

        /// <summary>False when a sub-screen owns focus on top of this screen.</summary>
        protected virtual bool CanRecoverFocus() => true;

        /// <summary>True when the player last interacted with a gamepad.</summary>
        protected bool IsGamepadActive()
        {
            if (_inputService == null) Services.TryGet(out _inputService);
            return _inputService != null && _inputService.LastUsedGamepad;
        }

        protected virtual void Update()
        {
            if (!IsOpen || _group == null || !_group.interactable || !CanRecoverFocus()) return;
            EventSystem es = EventSystem.current;
            if (es == null) return;
            GameObject sel = es.currentSelectedGameObject;
            if (sel != _lastCheckedSelection)
            {
                _lastCheckedSelection = sel;
                _lastCheckedSelectable = sel != null ? sel.GetComponent<Selectable>() : null;
            }
            bool lost = sel == null || !sel.activeInHierarchy
                        || (_lastCheckedSelectable != null && !_lastCheckedSelectable.IsInteractable());
            if (lost)
            {
                GameObject fallback = FirstSelected();
                if (fallback != null && fallback.activeInHierarchy) MainMenuUiKit.Select(fallback);
            }
        }

        public void Show()
        {
            if (IsOpen) return;
            ApplyVisible(true, false);
            OnShown();
            MainMenuUiKit.Select(FirstSelected());
        }

        public void Hide()
        {
            if (!IsOpen) return;
            OnHiding();
            ApplyVisible(false, false);
        }

        /// <summary>Raises <see cref="BackRequested"/> with the back sound.</summary>
        protected void RaiseBack()
        {
            MainMenuUiKit.PlaySfx(SfxId.UiBack);
            BackRequested?.Invoke();
        }

        /// <summary>Cancel pressed while a child is selected. Override to close sub-panels first.</summary>
        protected virtual void HandleBack() => RaiseBack();

        public void OnCancel(BaseEventData eventData)
        {
            if (!IsOpen) return;
            HandleBack();
            eventData.Use();
        }

        private void ApplyVisible(bool visible, bool immediate)
        {
            IsOpen = visible;
            _fade?.Kill();
            if (_group == null) return;
            _group.blocksRaycasts = visible;
            _group.interactable = visible;
            if (immediate || !Application.isPlaying) _group.alpha = visible ? 1f : 0f;
            else _fade = _group.DOFade(visible ? 1f : 0f, _fadeSeconds).SetUpdate(true);
        }
    }
}
