using System;
using EmberWick.Roguelite.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Owns the input action asset. Caches actions by name once, exposes device-agnostic state and press/release events,
    /// tracks the last used device family (with pointer-jitter filtering) and persists rebinding overrides.
    /// Keeps the Pause action active while gameplay combat actions are disabled so Start/Esc can always close the pause menu.
    /// </summary>
    public sealed class InputService : MonoBehaviour, IInputService
    {
        private const string GameplayMapName = "Gameplay";
        private const string UiMapName = "UI";
        private const string SchemeKeyboard = "Keyboard&Mouse";
        private const string SchemeGamepad = "Gamepad";
        private const string BindingsPrefsKey = "EmberWick.InputBindings";
        private const float DefaultMouseSwitchPixels = 12f;

        [SerializeField] private InputActionAsset _actions;
        [SerializeField] private bool _loadBindingsOnAwake = true;
        [SerializeField, Min(1f)] private float _mouseSwitchDistance = DefaultMouseSwitchPixels;
        [SerializeField] private bool _hideCursorOnGamepad = true;

        private InputActionAsset _runtimeActions;
        private InputActionMap _gameplayMap;
        private InputActionMap _uiMap;
        private InputAction _move, _aim, _primary, _secondary, _dash, _ability, _interact, _pause;
        private InputAction _navigate, _submit, _cancel, _point, _click;
        private bool _initialized;
        private bool _gameplayEnabled = true;
        private bool _uiEnabled = true;
        private bool _lastUsedGamepad;
        private GamepadGlyphStyle _gamepadStyle = GamepadGlyphStyle.Xbox;
        private bool _primaryHeld;
        private bool _secondaryHeld;
        private bool _isModalOpen;
        private bool _bound;
        private Vector2 _lastMousePos;
        private bool _hasMousePos;

        public InputActionAsset Actions => _runtimeActions;
        public Vector2 Move => _move != null && _gameplayEnabled ? _move.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 AimStick => _aim != null && _gameplayEnabled ? _aim.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 PointerScreenPosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        public bool LastUsedGamepad => _lastUsedGamepad;
        public GamepadGlyphStyle ActiveGamepadStyle => _gamepadStyle;
        public bool PrimaryHeld => _primaryHeld;
        public bool SecondaryHeld => _secondaryHeld;
        public bool IsModalOpen => _isModalOpen;

        public event Action PrimaryPressed;
        public event Action PrimaryReleased;
        public event Action SecondaryPressed;
        public event Action SecondaryReleased;
        public event Action DashPressed;
        public event Action AbilityPressed;
        public event Action InteractPressed;
        public event Action PausePressed;
        public event Action<bool> InputDeviceChanged;
        public event Action BindingsChanged;

        private void Awake()
        {
            if (_actions != null) Initialize(_actions);
        }

        private void Start()
        {
            if (!_initialized)
            {
                Debug.LogError("InputService: InputActionAsset is not assigned.", this);
                enabled = false;
            }
        }

        /// <summary>Initializes the runtime action clone when constructed dynamically (e.g. persistent Boot fallback).</summary>
        public void Initialize(InputActionAsset actions)
        {
            if (_initialized || actions == null) return;
            _actions = actions;
            // Clone so rebinding overrides never dirty the asset on disk.
            _runtimeActions = Instantiate(_actions);
            if (_loadBindingsOnAwake) LoadBindingOverrides();
            CacheActions();
            Bind();
            _initialized = true;
            if (isActiveAndEnabled) ApplyEnabledState();
        }

        private void OnDestroy()
        {
            Unbind();
            RestoreCursor();
            if (_runtimeActions != null) Destroy(_runtimeActions);
        }

        private void OnEnable()
        {
            if (!_initialized) return;
            ApplyEnabledState();
        }

        private void OnDisable()
        {
            if (_initialized)
            {
                _gameplayMap?.Disable();
                _uiMap?.Disable();
            }
            _primaryHeld = false;
            _secondaryHeld = false;
            RestoreCursor();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) RestoreCursor();
            else if (_lastUsedGamepad && _hideCursorOnGamepad) Cursor.visible = false;
        }

        public void SetGameplayEnabled(bool enabled)
        {
            _gameplayEnabled = enabled;
            if (!_initialized) return;
            SetActionEnabled(_move, enabled);
            SetActionEnabled(_aim, enabled);
            SetActionEnabled(_primary, enabled);
            SetActionEnabled(_secondary, enabled);
            SetActionEnabled(_dash, enabled);
            SetActionEnabled(_ability, enabled);
            SetActionEnabled(_interact, enabled);
            // Keep Pause active so Start / Escape always toggles pause menus closed as well as open.
            if (isActiveAndEnabled) SetActionEnabled(_pause, true);
            if (!enabled)
            {
                _primaryHeld = false;
                _secondaryHeld = false;
            }
        }

        public void SetUIEnabled(bool enabled)
        {
            _uiEnabled = enabled;
            if (!_initialized || _uiMap == null) return;
            if (enabled) _uiMap.Enable();
            else _uiMap.Disable();
        }

        public void SetModalOpen(bool open) => _isModalOpen = open;

        public string GetBindingLabel(string actionName, bool uiMap = false)
        {
            if (!_initialized || string.IsNullOrEmpty(actionName)) return string.Empty;
            InputActionMap map = uiMap ? _uiMap : _gameplayMap;
            InputAction action = map != null ? map.FindAction(actionName, false) : null;
            if (action == null) return string.Empty;

            string scheme = _lastUsedGamepad ? SchemeGamepad : SchemeKeyboard;
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                InputBinding b = bindings[i];
                if (b.isComposite) continue;
                if (string.IsNullOrEmpty(b.groups) || !b.groups.Contains(scheme)) continue;
                string label = InputGlyphLogic.FormatControlPath(b.effectivePath, _gamepadStyle, Loc.Current);
                if (!string.IsNullOrEmpty(label)) return label;
            }
            return string.Empty;
        }

        public void NotifyBindingsChanged() => BindingsChanged?.Invoke();

        /// <summary>Loads saved rebinding overrides from PlayerPrefs (no-op when none are saved).</summary>
        public void LoadBindingOverrides()
        {
            if (_runtimeActions == null) return;
            string json = PlayerPrefs.GetString(BindingsPrefsKey, string.Empty);
            if (!string.IsNullOrEmpty(json)) _runtimeActions.LoadBindingOverridesFromJson(json);
        }

        /// <summary>Persists current rebinding overrides to PlayerPrefs.</summary>
        public void SaveBindingOverrides()
        {
            if (_runtimeActions == null) return;
            PlayerPrefs.SetString(BindingsPrefsKey, _runtimeActions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
            BindingsChanged?.Invoke();
        }

        public void ResetBindingOverrides()
        {
            if (_runtimeActions == null) return;
            _runtimeActions.RemoveAllBindingOverrides();
            PlayerPrefs.DeleteKey(BindingsPrefsKey);
            BindingsChanged?.Invoke();
        }

        private void ApplyEnabledState()
        {
            SetGameplayEnabled(_gameplayEnabled);
            SetUIEnabled(_uiEnabled);
        }

        private static void SetActionEnabled(InputAction action, bool enabled)
        {
            if (action == null) return;
            if (enabled) { if (!action.enabled) action.Enable(); }
            else { if (action.enabled) action.Disable(); }
        }

        private void CacheActions()
        {
            _gameplayMap = _runtimeActions.FindActionMap(GameplayMapName, true);
            _uiMap = _runtimeActions.FindActionMap(UiMapName, true);
            _move = _gameplayMap.FindAction("Move", true);
            _aim = _gameplayMap.FindAction("Aim", true);
            _primary = _gameplayMap.FindAction("Primary", true);
            _secondary = _gameplayMap.FindAction("Secondary", true);
            _dash = _gameplayMap.FindAction("Dash", true);
            _ability = _gameplayMap.FindAction("Ability", true);
            _interact = _gameplayMap.FindAction("Interact", true);
            _pause = _gameplayMap.FindAction("Pause", true);
            _navigate = _uiMap.FindAction("Navigate", false);
            _submit = _uiMap.FindAction("Submit", false);
            _cancel = _uiMap.FindAction("Cancel", false);
            _point = _uiMap.FindAction("Point", true);
            _click = _uiMap.FindAction("Click", false);
        }

        private void Bind()
        {
            if (_bound) return;
            _bound = true;
            _primary.performed += OnPrimaryPerformed;
            _primary.canceled += OnPrimaryCanceled;
            _secondary.performed += OnSecondaryPerformed;
            _secondary.canceled += OnSecondaryCanceled;
            _dash.performed += OnDashPerformed;
            _ability.performed += OnAbilityPerformed;
            _interact.performed += OnInteractPerformed;
            _pause.performed += OnPausePerformed;
            _move.performed += OnDevicePerformed;
            _aim.performed += OnDevicePerformed;
            _point.performed += OnPointerPerformed;
            if (_navigate != null) _navigate.performed += OnDevicePerformed;
            if (_submit != null) _submit.performed += OnDevicePerformed;
            if (_cancel != null) _cancel.performed += OnDevicePerformed;
            if (_click != null) _click.performed += OnDevicePerformed;
        }

        private void Unbind()
        {
            if (!_bound) return;
            _bound = false;
            _primary.performed -= OnPrimaryPerformed;
            _primary.canceled -= OnPrimaryCanceled;
            _secondary.performed -= OnSecondaryPerformed;
            _secondary.canceled -= OnSecondaryCanceled;
            _dash.performed -= OnDashPerformed;
            _ability.performed -= OnAbilityPerformed;
            _interact.performed -= OnInteractPerformed;
            _pause.performed -= OnPausePerformed;
            _move.performed -= OnDevicePerformed;
            _aim.performed -= OnDevicePerformed;
            _point.performed -= OnPointerPerformed;
            if (_navigate != null) _navigate.performed -= OnDevicePerformed;
            if (_submit != null) _submit.performed -= OnDevicePerformed;
            if (_cancel != null) _cancel.performed -= OnDevicePerformed;
            if (_click != null) _click.performed -= OnDevicePerformed;
        }

        private void MarkDevice(InputAction.CallbackContext ctx)
        {
            InputDevice device = ctx.control != null ? ctx.control.device : null;
            if (device is Gamepad pad)
            {
                _gamepadStyle = InputGlyphLogic.DetectStyle(pad.name, pad.displayName, pad.layout);
                SetLastUsedGamepad(true);
            }
            else if (device is Mouse || device is Keyboard)
            {
                SetLastUsedGamepad(false);
            }
        }

        private void OnPointerPerformed(InputAction.CallbackContext ctx)
        {
            Vector2 pos = ctx.ReadValue<Vector2>();
            if (!_hasMousePos)
            {
                _lastMousePos = pos;
                _hasMousePos = true;
                return;
            }
            float sqr = (pos - _lastMousePos).sqrMagnitude;
            if (sqr < _mouseSwitchDistance * _mouseSwitchDistance) return;
            _lastMousePos = pos;
            SetLastUsedGamepad(false);
        }

        private void SetLastUsedGamepad(bool gamepad)
        {
            if (_lastUsedGamepad == gamepad) return;
            _lastUsedGamepad = gamepad;
            if (gamepad)
            {
                _hasMousePos = false;
                if (_hideCursorOnGamepad) Cursor.visible = false;
            }
            else
            {
                RestoreCursor();
            }
            InputDeviceChanged?.Invoke(gamepad);
        }

        private static void RestoreCursor()
        {
            if (!Cursor.visible) Cursor.visible = true;
        }

        private void OnDevicePerformed(InputAction.CallbackContext ctx) => MarkDevice(ctx);

        private void OnPrimaryPerformed(InputAction.CallbackContext ctx) { MarkDevice(ctx); _primaryHeld = true; PrimaryPressed?.Invoke(); }
        private void OnPrimaryCanceled(InputAction.CallbackContext ctx) { _primaryHeld = false; PrimaryReleased?.Invoke(); }
        private void OnSecondaryPerformed(InputAction.CallbackContext ctx) { MarkDevice(ctx); _secondaryHeld = true; SecondaryPressed?.Invoke(); }
        private void OnSecondaryCanceled(InputAction.CallbackContext ctx) { _secondaryHeld = false; SecondaryReleased?.Invoke(); }
        private void OnDashPerformed(InputAction.CallbackContext ctx) { MarkDevice(ctx); DashPressed?.Invoke(); }
        private void OnAbilityPerformed(InputAction.CallbackContext ctx) { MarkDevice(ctx); AbilityPressed?.Invoke(); }
        private void OnInteractPerformed(InputAction.CallbackContext ctx) { MarkDevice(ctx); InteractPressed?.Invoke(); }
        private void OnPausePerformed(InputAction.CallbackContext ctx) { MarkDevice(ctx); PausePressed?.Invoke(); }
    }
}
