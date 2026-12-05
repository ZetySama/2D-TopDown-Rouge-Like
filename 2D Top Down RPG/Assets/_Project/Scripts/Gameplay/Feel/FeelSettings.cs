using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// All game-feel tuning (GDD section 13). Accessibility multipliers are runtime-settable; the settings menu writes them.
    /// Note: runtime writes modify the asset instance in the Editor; clone with Instantiate if persistence is unwanted.
    /// </summary>
    [CreateAssetMenu(menuName = "EmberWick/Config/Feel Settings", fileName = "FeelSettings")]
    public sealed class FeelSettings : ScriptableObject
    {
        [Header("Hitstop (ms)")]
        [SerializeField] private float _hitstopNormalMs = 60f;
        [SerializeField] private float _hitstopLightMs = 45f;
        [SerializeField] private float _hitstopHeavyMs = 80f;
        [SerializeField] private float _hitstopCritMs = 70f;
        [SerializeField] private float _hitstopKillMs = 70f;

        [Header("Enemy flash")]
        [SerializeField] private float _enemyFlashDuration = 0.08f;
        [SerializeField] private Color _enemyFlashColor = Color.white;

        [Header("Player hurt")]
        [SerializeField] private float _playerFlashDuration = 0.10f;
        [SerializeField] private Color _playerFlashColor = new Color(1f, 0.55f, 0.55f, 1f);
        [SerializeField] private float _iFrameBlinkDuration = 0.8f;
        [SerializeField] private float _iFrameBlinkFrequency = 8f;
        [SerializeField, Range(0f, 1f)] private float _iFrameBlinkDimAlpha = 0.4f;

        [Header("Camera shake (impulse strength)")]
        [SerializeField] private float _shakeHit = 0.15f;
        [SerializeField] private float _shakeHeavy = 0.25f;
        [SerializeField] private float _shakeCrit = 0.22f;
        [SerializeField] private float _shakePlayerHurt = 0.5f;

        [Header("Zoom punch (crit)")]
        [Tooltip("Fraction of orthographic size removed at peak (0.03 = 3%).")]
        [SerializeField] private float _critZoomAmount = 0.03f;
        [SerializeField] private float _critZoomDuration = 0.10f;

        [Header("Damage numbers")]
        [SerializeField] private Color _damageNormalColor = Color.white;
        [SerializeField] private Color _damageCritColor = new Color(1f, 0.76f, 0.2f, 1f);
        [SerializeField] private Color _damagePlayerColor = new Color(0.886f, 0.235f, 0.235f, 1f);
        [SerializeField] private Color _damageFireColor = new Color(1f, 0.478f, 0.122f, 1f);
        [SerializeField] private Color _damagePoisonColor = new Color(0.545f, 0.851f, 0.212f, 1f);
        [SerializeField] private Color _damageIceColor = new Color(0.498f, 0.847f, 0.961f, 1f);
        [SerializeField] private Color _damageLightningColor = new Color(0.965f, 0.941f, 0.388f, 1f);
        [SerializeField] private float _damageRiseDistance = 1.2f;
        [SerializeField] private float _damageLifetime = 0.7f;
        [SerializeField] private float _damageFadeDuration = 0.25f;
        [SerializeField] private float _damageJitterX = 0.3f;
        [SerializeField] private float _damageStackWindow = 0.15f;
        [SerializeField] private float _damageCritScale = 1.5f;
        [SerializeField] private float _damagePunchScale = 0.35f;
        [SerializeField] private float _damagePunchDuration = 0.12f;
        [SerializeField] private float _damageSpawnHeight = 0.6f;
        [SerializeField] private int _damagePoolPrewarm = 12;

        [Header("Hurt vignette / chromatic aberration")]
        [SerializeField] private Color _vignetteColor = new Color(0.886f, 0.235f, 0.235f, 1f);
        [SerializeField, Range(0f, 1f)] private float _hurtVignetteIntensity = 0.45f;
        [SerializeField] private float _hurtVignetteDuration = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _chromaticIntensity = 0.6f;
        [SerializeField] private float _chromaticDuration = 0.20f;

        [Header("Low health")]
        [SerializeField, Range(0f, 1f)] private float _lowHealthThreshold = 0.25f;
        [SerializeField, Range(0f, 1f)] private float _lowHealthVignetteIntensity = 0.25f;
        [SerializeField] private float _lowHealthPulseHz = 1f;
        [Tooltip("Pulse floor as a fraction of the low-health intensity.")]
        [SerializeField, Range(0f, 1f)] private float _lowHealthPulseFloor = 0.5f;

        [Header("Last kill slow-mo")]
        [SerializeField] private float _lastKillSlowMoScale = 0.25f;
        [SerializeField] private float _lastKillSlowMoDuration = 0.3f;

        [Header("Dash after-image")]
        [SerializeField] private int _ghostCount = 4;
        [SerializeField] private float _ghostInterval = 0.04f;
        [SerializeField] private float _ghostLifetime = 0.25f;
        [SerializeField] private Color _ghostColor = new Color(1f, 0.6f, 0.3f, 0.5f);

        [Header("Gamepad haptics (low/high motor + seconds)")]
        [SerializeField] private float _rumbleHitLow = 0.12f;
        [SerializeField] private float _rumbleHitHigh = 0.25f;
        [SerializeField] private float _rumbleHitDuration = 0.06f;
        [SerializeField] private float _rumbleHeavyLow = 0.35f;
        [SerializeField] private float _rumbleHeavyHigh = 0.55f;
        [SerializeField] private float _rumbleHeavyDuration = 0.11f;
        [SerializeField] private float _rumbleCritLow = 0.28f;
        [SerializeField] private float _rumbleCritHigh = 0.65f;
        [SerializeField] private float _rumbleCritDuration = 0.09f;
        [SerializeField] private float _rumbleKillLow = 0.30f;
        [SerializeField] private float _rumbleKillHigh = 0.45f;
        [SerializeField] private float _rumbleKillDuration = 0.09f;
        [SerializeField] private float _rumbleHurtLow = 0.65f;
        [SerializeField] private float _rumbleHurtHigh = 0.45f;
        [SerializeField] private float _rumbleHurtDuration = 0.18f;
        [SerializeField] private float _rumbleDashLow = 0.08f;
        [SerializeField] private float _rumbleDashHigh = 0.20f;
        [SerializeField] private float _rumbleDashDuration = 0.05f;

        [Header("Accessibility (runtime)")]
        [SerializeField, Range(0f, 1f)] private float _screenShake = 1f;
        [SerializeField, Range(0f, 1f)] private float _flashes = 1f;
        [SerializeField] private bool _damageNumbersEnabled = true;
        [SerializeField, Range(0f, 1f)] private float _vignette = 1f;

        // Hitstop
        public float HitstopNormalMs => _hitstopNormalMs;
        public float HitstopLightMs => _hitstopLightMs;
        public float HitstopHeavyMs => _hitstopHeavyMs;
        public float HitstopCritMs => _hitstopCritMs;
        public float HitstopKillMs => _hitstopKillMs;

        // Flash / blink
        public float EnemyFlashDuration => _enemyFlashDuration;
        public Color EnemyFlashColor => _enemyFlashColor;
        public float PlayerFlashDuration => _playerFlashDuration;
        public Color PlayerFlashColor => _playerFlashColor;
        public float IFrameBlinkDuration => _iFrameBlinkDuration;
        public float IFrameBlinkFrequency => _iFrameBlinkFrequency;
        public float IFrameBlinkDimAlpha => _iFrameBlinkDimAlpha;

        // Shake / zoom
        public float ShakeHit => _shakeHit;
        public float ShakeHeavy => _shakeHeavy;
        public float ShakeCrit => _shakeCrit;
        public float ShakePlayerHurt => _shakePlayerHurt;
        public float CritZoomAmount => _critZoomAmount;
        public float CritZoomDuration => _critZoomDuration;

        // Damage numbers
        public Color DamageNormalColor => _damageNormalColor;
        public Color DamageCritColor => _damageCritColor;
        public Color DamagePlayerColor => _damagePlayerColor;
        public Color DamageFireColor => _damageFireColor;
        public Color DamagePoisonColor => _damagePoisonColor;
        public Color DamageIceColor => _damageIceColor;
        public Color DamageLightningColor => _damageLightningColor;
        public float DamageRiseDistance => _damageRiseDistance;
        public float DamageLifetime => _damageLifetime;
        public float DamageFadeDuration => _damageFadeDuration;
        public float DamageJitterX => _damageJitterX;
        public float DamageStackWindow => _damageStackWindow;
        public float DamageCritScale => _damageCritScale;
        public float DamagePunchScale => _damagePunchScale;
        public float DamagePunchDuration => _damagePunchDuration;
        public float DamageSpawnHeight => _damageSpawnHeight;
        public int DamagePoolPrewarm => _damagePoolPrewarm;

        // Screen feedback
        public Color VignetteColor => _vignetteColor;
        public float HurtVignetteIntensity => _hurtVignetteIntensity;
        public float HurtVignetteDuration => _hurtVignetteDuration;
        public float ChromaticIntensity => _chromaticIntensity;
        public float ChromaticDuration => _chromaticDuration;
        public float LowHealthThreshold => _lowHealthThreshold;
        public float LowHealthVignetteIntensity => _lowHealthVignetteIntensity;
        public float LowHealthPulseHz => _lowHealthPulseHz;
        public float LowHealthPulseFloor => _lowHealthPulseFloor;

        // Slow-mo
        public float LastKillSlowMoScale => _lastKillSlowMoScale;
        public float LastKillSlowMoDuration => _lastKillSlowMoDuration;

        // Dash ghosts
        public int GhostCount => _ghostCount;
        public float GhostInterval => _ghostInterval;
        public float GhostLifetime => _ghostLifetime;
        public Color GhostColor => _ghostColor;

        // Gamepad haptics
        public float RumbleHitLow => _rumbleHitLow;
        public float RumbleHitHigh => _rumbleHitHigh;
        public float RumbleHitDuration => _rumbleHitDuration;
        public float RumbleHeavyLow => _rumbleHeavyLow;
        public float RumbleHeavyHigh => _rumbleHeavyHigh;
        public float RumbleHeavyDuration => _rumbleHeavyDuration;
        public float RumbleCritLow => _rumbleCritLow;
        public float RumbleCritHigh => _rumbleCritHigh;
        public float RumbleCritDuration => _rumbleCritDuration;
        public float RumbleKillLow => _rumbleKillLow;
        public float RumbleKillHigh => _rumbleKillHigh;
        public float RumbleKillDuration => _rumbleKillDuration;
        public float RumbleHurtLow => _rumbleHurtLow;
        public float RumbleHurtHigh => _rumbleHurtHigh;
        public float RumbleHurtDuration => _rumbleHurtDuration;
        public float RumbleDashLow => _rumbleDashLow;
        public float RumbleDashHigh => _rumbleDashHigh;
        public float RumbleDashDuration => _rumbleDashDuration;

        // Accessibility (runtime-settable, clamped)
        public float ScreenShakeMultiplier { get => _screenShake; set => _screenShake = Mathf.Clamp01(value); }
        public float FlashMultiplier { get => _flashes; set => _flashes = Mathf.Clamp01(value); }
        public bool DamageNumbersEnabled { get => _damageNumbersEnabled; set => _damageNumbersEnabled = value; }
        public float VignetteMultiplier { get => _vignette; set => _vignette = Mathf.Clamp01(value); }

        /// <summary>Shake strength after the accessibility slider.</summary>
        public float ScaleShake(float strength) => FeelMath.ApplyMultiplier(strength, _screenShake);
        /// <summary>Flash / blink / chromatic intensity after the accessibility slider.</summary>
        public float ScaleFlash(float amount) => FeelMath.ApplyMultiplier(amount, _flashes);
        /// <summary>Vignette intensity after the accessibility slider.</summary>
        public float ScaleVignette(float intensity) => FeelMath.ApplyMultiplier(intensity, _vignette);
    }
}
