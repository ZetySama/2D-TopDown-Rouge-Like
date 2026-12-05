using System;
using EmberWick.Roguelite.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Owns the input action asset. Caches actions by name once, exposes device-agnostic state and press/release events,
    /// tracks the last used device family and persists rebinding overrides.
    /// </summary>
    public sealed class InputService : MonoBehaviour, IInputService
    {
        private const string GameplayMapName = "Gameplay";
        private const string UiMapName = "UI";
        private const string BindingsPrefsKey = "EmberWick.InputBindings";

        [SerializeField] private InputActionAsset _actions;
        [SerializeField] private bool _loadBindingsOnAwake = true;

        private InputActionAsset _runtimeActions;
        private InputActionMap _gameplayMap;
        private InputActionMap _uiMap;
        private InputAction _move, _aim, _primary, _secondary, _dash, _ability, _interact, _pause, _point;
        private bool _lastUsedGamepad;
        private bool _primaryHeld;
        private bool _secondaryHeld;
        private bool _bound;

        public InputActionAsset Actions => _runtimeActions;
        public Vector2 Move => _move != null ? _move.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 AimStick => _aim != null ? _aim.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 PointerScreenPosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        public bool LastUsedGamepad => _lastUsedGamepad;
        public bool PrimaryHeld => _primaryHeld;
        public bool SecondaryHeld => _secondaryHeld;

        public event Action PrimaryPressed;
        public event Action PrimaryReleased;
        public event Action SecondaryPressed;
        public event Action SecondaryReleased;
        public event Action DashPressed;
        public event Action AbilityPressed;
        public event Action InteractPressed;
        public event Action PausePressed;

        private void Awake()
        {
            if (_actions == null)
            {
                Debug.LogError("InputService: InputActionAsset is not assigned.", this);
                enabled = false;
                return;
            }

            // Clone so rebinding overrides never dirty the asset on disk.
            _runtimeActions = Instantiate(_actions);
            if (_loadBindingsOnAwake) LoadBindingOverrides();
            CacheActions();
            Bind();
        }

        private void OnDestroy()
        {
            Unbind();
            if (_runtimeActions != null) Destroy(_runtimeActions);
        }

        private void OnEnable()
        {
            _gameplayMap?.Enable();
            _uiMap?.Enable();
        }

        private void OnDisable()
        {
            _gameplayMap?.Disable();
            _uiMap?.Disable();
            _primaryHeld = false;
            _secondaryHeld = false;
        }

        public void SetGameplayEnabled(bool enabled)
        {
            if (_gameplayMap == null) return;
            if (enabled) _gameplayMap.Enable();
            else
            {
                _gameplayMap.Disable();
                _primaryHeld = false;
                _secondaryHeld = false;
            }
        }

        public void SetUIEnabled(bool enabled)
        {
            if (_uiMap == null) return;
            if (enabled) _uiMap.Enable(); else _uiMap.Disable();
        }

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
        }

        public void ResetBindingOverrides()
        {
            if (_runtimeActions == null) return;
            _runtimeActions.RemoveAllBindingOverrides();
            PlayerPrefs.DeleteKey(BindingsPrefsKey);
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
            _point = _uiMap.FindAction("Point", true);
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
            _point.performed += OnDevicePerformed;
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
            _point.performed -= OnDevicePerformed;
        }

        private void MarkDevice(InputAction.CallbackContext ctx)
        {
            InputDevice device = ctx.control != null ? ctx.control.device : null;
            if (device is Gamepad) _lastUsedGamepad = true;
            else if (device is Mouse || device is Keyboard) _lastUsedGamepad = false;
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
