using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Data-only description of an enemy type (GDD 8.1). All behaviour parameters live here, never in code.
    /// Distances are world units, times are seconds.
    /// </summary>
    [CreateAssetMenu(menuName = "EmberWick/Data/Enemy", fileName = "Enemy_New")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _id = "moss_slime";
        [SerializeField] private string _displayNameKey = "enemy.moss_slime";

        [Header("Stats")]
        [SerializeField] private float _maxHealth = 60f;
        [Tooltip("Passive touch damage per contact tick (0 = none).")]
        [SerializeField] private float _contactDamage;
        [SerializeField] private float _contactRadius = 0.5f;
        [SerializeField] private float _contactInterval = 0.6f;
        [SerializeField] private float _moveSpeed = 3f;
        [Tooltip("0 = full knockback, 1 = immune. Applied by the prefab builder to KnockbackReceiver (no runtime setter).")]
        [SerializeField, Range(0f, 1f)] private float _knockbackResistance;

        [Header("Perception / movement")]
        [SerializeField] private float _detectionRange = 12f;
        [Tooltip("Distance the enemy tries to hold from the target while chasing.")]
        [SerializeField] private float _preferredRange = 1.2f;
        [Tooltip("Retreats when closer than preferredRange * this ratio (0 = never retreats).")]
        [SerializeField, Range(0f, 1f)] private float _retreatRangeRatio;
        [SerializeField] private float _separationRadius = 0.8f;
        [SerializeField] private float _separationStrength = 1.5f;

        [Header("Attack")]
        [SerializeField] private float _attackRange = 4.5f;
        [SerializeField] private float _attackDamage = 12f;
        [SerializeField] private float _telegraphTime = 0.5f;
        [SerializeField] private float _activeTime = 0.25f;
        [SerializeField] private float _recoverTime = 0.8f;
        [SerializeField] private float _attackCooldown = 0.5f;
        [Tooltip("Knockback distance in units (converted to force with the default knockback duration).")]
        [SerializeField] private float _attackKnockback;
        [Tooltip("Slam / explosion / summon ring radius.")]
        [SerializeField] private float _areaRadius;
        [SerializeField] private Color _telegraphColor = new Color(1f, 0.25f, 0.2f, 0.8f);

        [Header("Lunge")]
        [SerializeField] private float _lungeDistance = 5f;
        [SerializeField] private float _lungeSpeed = 20f;

        [Header("Projectile")]
        [SerializeField] private float _projectileSpeed = 8f;
        [SerializeField] private float _projectileLifetime = 3f;

        [Header("Explosion")]
        [Tooltip("Seconds between death and the death explosion.")]
        [SerializeField] private float _deathExplosionDelay = 0.4f;

        [Header("Summon")]
        [SerializeField] private int _summonCount = 2;
        [SerializeField] private int _summonMaxAlive = 4;

        [Header("Poise (0 = none)")]
        [SerializeField] private float _poise;
        [SerializeField] private float _poiseBreakStun = 1.5f;
        [Tooltip("Extra damage fraction taken while stunned by a poise break (0.25 = +25%).")]
        [SerializeField] private float _poiseBreakDamageBonus = 0.25f;
        [SerializeField] private float _poiseRegenDelay = 3f;

        [Header("Loot")]
        [SerializeField] private int _goldDropMin = 2;
        [SerializeField] private int _goldDropMax = 3;
        [SerializeField] private int _emberDropMin;
        [SerializeField] private int _emberDropMax;

        [Header("Elite")]
        [SerializeField] private float _eliteHealthMultiplier = 2.2f;
        [SerializeField] private float _eliteDamageMultiplier = 1.25f;
        [SerializeField] private float _eliteScaleMultiplier = 1.15f;

        public string Id => _id;
        public string DisplayNameKey => _displayNameKey;
        public float MaxHealth => _maxHealth;
        public float ContactDamage => _contactDamage;
        public float ContactRadius => _contactRadius;
        public float ContactInterval => _contactInterval;
        public float MoveSpeed => _moveSpeed;
        public float KnockbackResistance => _knockbackResistance;
        public float DetectionRange => _detectionRange;
        public float PreferredRange => _preferredRange;
        public float RetreatRangeRatio => _retreatRangeRatio;
        public float SeparationRadius => _separationRadius;
        public float SeparationStrength => _separationStrength;
        public float AttackRange => _attackRange;
        public float AttackDamage => _attackDamage;
        public float TelegraphTime => _telegraphTime;
        public float ActiveTime => _activeTime;
        public float RecoverTime => _recoverTime;
        public float AttackCooldown => _attackCooldown;
        public float AttackKnockback => _attackKnockback;
        public float AreaRadius => _areaRadius;
        public Color TelegraphColor => _telegraphColor;
        public float LungeDistance => _lungeDistance;
        public float LungeSpeed => _lungeSpeed;
        public float ProjectileSpeed => _projectileSpeed;
        public float ProjectileLifetime => _projectileLifetime;
        public float DeathExplosionDelay => _deathExplosionDelay;
        public int SummonCount => _summonCount;
        public int SummonMaxAlive => _summonMaxAlive;
        public float Poise => _poise;
        public float PoiseBreakStun => _poiseBreakStun;
        public float PoiseBreakDamageBonus => _poiseBreakDamageBonus;
        public float PoiseRegenDelay => _poiseRegenDelay;
        public int GoldDropMin => _goldDropMin;
        public int GoldDropMax => _goldDropMax;
        public int EmberDropMin => _emberDropMin;
        public int EmberDropMax => _emberDropMax;
        public float EliteHealthMultiplier => _eliteHealthMultiplier;
        public float EliteDamageMultiplier => _eliteDamageMultiplier;
        public float EliteScaleMultiplier => _eliteScaleMultiplier;
    }
}
