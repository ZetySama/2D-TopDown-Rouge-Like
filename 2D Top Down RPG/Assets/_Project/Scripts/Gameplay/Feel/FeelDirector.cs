using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Listens to combat/player events and fires all game-feel feedback (hitstop, flash, shake, numbers, vignette, ghosts).</summary>
    public sealed class FeelDirector : MonoBehaviour
    {
        private const int MaxFlashCache = 128;

        [SerializeField] private FeelSettings _settings;
        [SerializeField] private DamageNumber _damageNumberPrefab;
        [SerializeField] private Transform _damageNumberParent;
        [SerializeField] private ScreenFeedback _screenFeedback;
        [SerializeField] private DashAfterImage _dashAfterImage;

        private readonly Dictionary<GameObject, SpriteFlash> _flashCache = new Dictionary<GameObject, SpriteFlash>(32);
        private readonly GamepadHapticsLogic _haptics = new GamepadHapticsLogic();
        private DamageNumberSpawner _spawner;
        private ITimeService _time;
        private IPoolService _pool;
        private ICameraFxService _camera;
        private IInputService _input;
        private float _appliedLow;
        private float _appliedHigh;
        private bool _prewarmed;

        private void Awake()
        {
            _spawner = new DamageNumberSpawner(_settings, _damageNumberPrefab, _damageNumberParent);
        }

        private void OnEnable()
        {
            EventBus<DamageAppliedEvent>.Subscribe(OnDamageApplied);
            EventBus<EntityDiedEvent>.Subscribe(OnEntityDied);
            EventBus<PlayerDashedEvent>.Subscribe(OnPlayerDashed);
            EventBus<PlayerHealthChangedEvent>.Subscribe(OnPlayerHealthChanged);
            EventBus<RoomClearedEvent>.Subscribe(OnRoomCleared);
        }

        private void OnRoomCleared(RoomClearedEvent evt) => NotifyLastEnemyKilled();

        private void OnDisable()
        {
            EventBus<DamageAppliedEvent>.Unsubscribe(OnDamageApplied);
            EventBus<EntityDiedEvent>.Unsubscribe(OnEntityDied);
            EventBus<PlayerDashedEvent>.Unsubscribe(OnPlayerDashed);
            EventBus<PlayerHealthChangedEvent>.Unsubscribe(OnPlayerHealthChanged);
            EventBus<RoomClearedEvent>.Unsubscribe(OnRoomCleared);
            StopRumbleHardware();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) StopRumbleHardware();
        }

        private void OnApplicationQuit() => StopRumbleHardware();

        private void Update()
        {
            if (!_haptics.IsActive && _appliedLow <= 0f && _appliedHigh <= 0f) return;
            if (_input == null) Services.TryGet(out _input);
            if (_time == null) Services.TryGet(out _time);
            bool allow = _input != null && _input.LastUsedGamepad && (_time == null || !_time.IsPaused);
            float scale = _settings != null ? _settings.ScreenShakeMultiplier : 1f;
            _haptics.Tick(Time.unscaledDeltaTime, allow, scale, out float low, out float high);
            ApplyRumbleHardware(low, high);
        }

        /// <summary>Called by the wave system (Phase 2) when the final enemy of a room dies.</summary>
        public void NotifyLastEnemyKilled()
        {
            ResolveServices();
            _time?.RequestSlowMotion(_settings.LastKillSlowMoScale, _settings.LastKillSlowMoDuration);
        }

        private void ResolveServices()
        {
            if (_time == null) Services.TryGet(out _time);
            if (_pool == null) Services.TryGet(out _pool);
            if (_camera == null) Services.TryGet(out _camera);
            if (_input == null) Services.TryGet(out _input);
            if (!_prewarmed && _pool != null) { _spawner.Prewarm(_pool); _prewarmed = true; }
        }

        private void OnDamageApplied(DamageAppliedEvent evt)
        {
            if (!evt.Result.Applied) return;
            ResolveServices();

            DamageInfo info = evt.Info;
            bool playerHit = evt.TargetTeam == Team.Player;
            bool crit = info.IsCritical;
            bool heavy = info.IsHeavy;
            bool dot = (info.Flags & DamageFlags.DamageOverTime) != 0;

            if (!dot)
            {
                float ms = heavy ? _settings.HitstopHeavyMs : crit ? _settings.HitstopCritMs : _settings.HitstopNormalMs;
                _time?.RequestHitstop(FeelMath.HitstopSeconds(ms, info.HitstopScale));

                float shake = playerHit ? _settings.ShakePlayerHurt : heavy ? _settings.ShakeHeavy : crit ? _settings.ShakeCrit : _settings.ShakeHit;
                _camera?.Shake(shake, info.Direction);
                if (crit && !playerHit) _camera?.ZoomPunch(_settings.CritZoomAmount, _settings.CritZoomDuration);

                if (playerHit)
                    _haptics.Pulse(_settings.RumbleHurtLow, _settings.RumbleHurtHigh, _settings.RumbleHurtDuration);
                else if (heavy)
                    _haptics.Pulse(_settings.RumbleHeavyLow, _settings.RumbleHeavyHigh, _settings.RumbleHeavyDuration);
                else if (crit)
                    _haptics.Pulse(_settings.RumbleCritLow, _settings.RumbleCritHigh, _settings.RumbleCritDuration);
                else
                    _haptics.Pulse(_settings.RumbleHitLow, _settings.RumbleHitHigh, _settings.RumbleHitDuration);
            }

            SpriteFlash flash = GetFlash(evt.Target);
            if (flash != null)
            {
                if (playerHit)
                {
                    flash.Flash(_settings.PlayerFlashColor, _settings.PlayerFlashDuration, _settings.ScaleFlash(1f));
                    if (_settings.FlashMultiplier > 0f)
                        flash.Blink(_settings.IFrameBlinkDuration, _settings.IFrameBlinkFrequency, _settings.IFrameBlinkDimAlpha);
                }
                else flash.Flash(_settings.EnemyFlashColor, _settings.EnemyFlashDuration, _settings.ScaleFlash(1f));
            }

            if (playerHit && _screenFeedback != null) _screenFeedback.PulseHurt();

            if (_settings.DamageNumbersEnabled && _pool != null)
            {
                int amount = Mathf.RoundToInt(evt.Result.FinalAmount);
                if (amount <= 0 && evt.Result.FinalAmount > 0f) amount = 1;
                DamageNumberStyle style = DamageNumberStyleResolver.Resolve(_settings, playerHit, crit, info.Element);
                _spawner.Spawn(_pool, evt.Target, evt.Position, amount, style);
            }
        }

        private void OnEntityDied(EntityDiedEvent evt)
        {
            if (evt.Team == Team.Player) return;
            ResolveServices();
            _time?.RequestHitstop(FeelMath.HitstopSeconds(_settings.HitstopKillMs, 1f));
            _haptics.Pulse(_settings.RumbleKillLow, _settings.RumbleKillHigh, _settings.RumbleKillDuration);
            if (evt.Entity != null) _flashCache.Remove(evt.Entity);
        }

        private void OnPlayerDashed(PlayerDashedEvent evt)
        {
            if (_dashAfterImage != null) _dashAfterImage.Begin(evt.Player, evt.Duration);
            if (_settings != null) _haptics.Pulse(_settings.RumbleDashLow, _settings.RumbleDashHigh, _settings.RumbleDashDuration);
        }

        private void OnPlayerHealthChanged(PlayerHealthChangedEvent evt)
        {
            if (_screenFeedback == null || evt.Max <= 0f) return;
            _screenFeedback.SetLowHealth(evt.Current > 0f && evt.Current / evt.Max < _settings.LowHealthThreshold);
        }

        private void ApplyRumbleHardware(float low, float high)
        {
            if (Mathf.Approximately(low, _appliedLow) && Mathf.Approximately(high, _appliedHigh)) return;
            _appliedLow = low;
            _appliedHigh = high;
            Gamepad pad = Gamepad.current;
            if (pad != null) pad.SetMotorSpeeds(low, high);
        }

        private void StopRumbleHardware()
        {
            _haptics.Stop();
            _appliedLow = 0f;
            _appliedHigh = 0f;
            Gamepad pad = Gamepad.current;
            if (pad != null) pad.SetMotorSpeeds(0f, 0f);
        }

        private SpriteFlash GetFlash(GameObject target)
        {
            if (target == null) return null;
            if (_flashCache.TryGetValue(target, out SpriteFlash cached)) return cached;
            if (_flashCache.Count >= MaxFlashCache) _flashCache.Clear();
            SpriteFlash found = target.GetComponentInChildren<SpriteFlash>();
            _flashCache[target] = found;
            return found;
        }
    }
}
