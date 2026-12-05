using System;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Tunable numbers of the element status effects (GDD 7.2 defaults).</summary>
    [Serializable]
    public sealed class StatusEffectConfig
    {
        [SerializeField] private float _tickInterval = 0.5f;
        [SerializeField] private float _burnDuration = 3f;
        [SerializeField] private float _burnDps = 5f;
        [SerializeField] private float _poisonDuration = 5f;
        [SerializeField] private float _poisonDpsPerStack = 1.5f;
        [SerializeField] private int _poisonMaxStacks = 10;
        [SerializeField] private float _poisonMaxStackSlow = 0.15f;
        [SerializeField] private float _chillDuration = 4f;
        [SerializeField] private float _chillSlowPerStack = 0.12f;
        [SerializeField] private int _chillStacksToFreeze = 3;
        [SerializeField] private float _freezeDuration = 1.2f;
        [SerializeField] private float _freezeImmunity = 4f;
        [SerializeField] private float _frozenDamageMultiplier = 1.5f;
        [SerializeField] private float _shockDuration = 1.5f;
        [SerializeField] private float _tintStrength = 0.6f;
        [SerializeField] private Color _fireColor = new Color(1f, 0.478f, 0.122f, 1f);
        [SerializeField] private Color _poisonColor = new Color(0.545f, 0.851f, 0.212f, 1f);
        [SerializeField] private Color _iceColor = new Color(0.498f, 0.847f, 0.961f, 1f);
        [SerializeField] private Color _lightningColor = new Color(0.965f, 0.941f, 0.388f, 1f);

        public float TickInterval => Mathf.Max(0.01f, _tickInterval);
        public float BurnDuration => _burnDuration;
        public float BurnDps => _burnDps;
        public float PoisonDuration => _poisonDuration;
        public float PoisonDpsPerStack => _poisonDpsPerStack;
        public int PoisonMaxStacks => Mathf.Max(1, _poisonMaxStacks);
        public float PoisonMaxStackSlow => _poisonMaxStackSlow;
        public float ChillDuration => _chillDuration;
        public float ChillSlowPerStack => _chillSlowPerStack;
        public int ChillStacksToFreeze => Mathf.Max(1, _chillStacksToFreeze);
        public float FreezeDuration => _freezeDuration;
        public float FreezeImmunity => _freezeImmunity;
        public float FrozenDamageMultiplier => _frozenDamageMultiplier;
        public float ShockDuration => _shockDuration;
        public float TintStrength => _tintStrength;
        public Color FireColor => _fireColor;
        public Color PoisonColor => _poisonColor;
        public Color IceColor => _iceColor;
        public Color LightningColor => _lightningColor;
    }

    /// <summary>Global modifiers written by the boon layer (element damage scaling, duo rules). Reset on run start.</summary>
    public static class StatusRules
    {
        /// <summary>Multiplier on element tick damage (player damage stat applies at 50%).</summary>
        public static float ElementDamageMultiplier { get; set; } = 1f;
        /// <summary>Poison tick multiplier while the target also burns (Plague Flame duo).</summary>
        public static float PoisonBurningMultiplier { get; set; } = 1f;
        /// <summary>Extra freeze seconds (Frost Rot duo).</summary>
        public static float FreezeExtraSeconds { get; set; }

        public static void Reset()
        {
            ElementDamageMultiplier = 1f;
            PoisonBurningMultiplier = 1f;
            FreezeExtraSeconds = 0f;
        }
    }
}
