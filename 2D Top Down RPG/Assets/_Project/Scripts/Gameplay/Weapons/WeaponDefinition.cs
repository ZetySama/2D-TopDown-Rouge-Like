using System;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    public enum WeaponBehaviourKind { Sword, Bow, Staff }

    /// <summary>Extra numbers for projectile weapons (Bow, Staff). GDD 5.3 defaults are Bow values.</summary>
    [Serializable]
    public sealed class RangedWeaponStats
    {
        [SerializeField] private float _projectileSpeed = 18f;
        [SerializeField] private float _projectileRange = 12f;
        [SerializeField] private int _primaryMaxHits = 1;
        [SerializeField] private int _primaryBounces;
        [SerializeField] private float _muzzleOffset = 0.6f;
        [Header("Charged shot (bow secondary)")]
        [SerializeField] private float _chargedSpeed = 26f;
        [SerializeField] private float _chargedRange = 14f;
        [SerializeField] private int _chargedMaxHits = 3;
        [SerializeField] private float _chargeTime = 1f;
        [SerializeField] private float _chargeHold = 0.8f;
        [SerializeField] private float _chargeMoveMultiplier = 0.7f;
        [Range(0f, 1f)] [SerializeField] private float _minChargeFraction = 0.3f;
        [SerializeField] private Color _chargeGlowColor = new Color(1f, 0.95f, 0.5f, 1f);
        [SerializeField] private float _chargeGlowSpeed = 8f;
        [Header("Blast (staff secondary)")]
        [SerializeField] private float _blastRadius = 2.5f;
        [SerializeField] private float _blastDelay = 0.7f;
        [SerializeField] private float _blastCastDistance = 5f;
        [SerializeField] private Color _telegraphColor = new Color(0.62f, 0.35f, 1f, 0.6f);

        public float ProjectileSpeed => _projectileSpeed;
        public float ProjectileRange => _projectileRange;
        public int PrimaryMaxHits => _primaryMaxHits;
        public int PrimaryBounces => _primaryBounces;
        public float MuzzleOffset => _muzzleOffset;
        public float ChargedSpeed => _chargedSpeed;
        public float ChargedRange => _chargedRange;
        public int ChargedMaxHits => _chargedMaxHits;
        public float ChargeTime => _chargeTime;
        public float ChargeHold => _chargeHold;
        public float ChargeMoveMultiplier => _chargeMoveMultiplier;
        public float MinChargeFraction => _minChargeFraction;
        public Color ChargeGlowColor => _chargeGlowColor;
        public float ChargeGlowSpeed => _chargeGlowSpeed;
        public float BlastRadius => _blastRadius;
        public float BlastDelay => _blastDelay;
        public float BlastCastDistance => _blastCastDistance;
        public Color TelegraphColor => _telegraphColor;
    }

    /// <summary>Weapon data asset: damage, combo steps, special and visual hooks.</summary>
    [CreateAssetMenu(menuName = "EmberWick/Weapon/Weapon Definition", fileName = "Weapon_New")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        [SerializeField] private string _id = "sword";
        [SerializeField] private string _displayNameKey = "weapon.sword.name";
        [SerializeField] private Sprite _icon;
        [SerializeField] private Sprite _heldSprite;
        [SerializeField] private WeaponBehaviourKind _behaviour = WeaponBehaviourKind.Sword;
        [SerializeField] private float _baseDamage = 20f;
        [SerializeField] private AttackDefinition[] _combo =
        {
            new AttackDefinition(1f, 0.06f, 0.08f, 0.14f, 1.4f, 120f, 1f, 0.3f, 1f, false, 120f),
            new AttackDefinition(1f, 0.06f, 0.08f, 0.14f, 1.4f, 120f, 1f, 0.3f, 1f, false, 120f),
            new AttackDefinition(1.7f, 0.12f, 0.10f, 0.30f, 1.8f, 160f, 3f, 0.6f, 1.8f, true, 160f, 0.25f)
        };
        [SerializeField] private AttackDefinition _special = new AttackDefinition(1.3f, 0.5f, 0.25f, 0.30f, 1.8f, 360f, 2f, 0f, 1.3f, false, 360f);
        [SerializeField] private float _specialCooldown = 3f;
        [Tooltip("Seconds after a combo step ends during which the next press continues the combo.")]
        [SerializeField] private float _comboResetTime = 0.35f;
        [SerializeField] private Component _slashVfxPrefab;
        [SerializeField] private Component _hitVfxPrefab;
        [SerializeField] private float _vfxLifetime = 0.4f;
        [Header("Ranged (Bow / Staff)")]
        [SerializeField] private RangedWeaponStats _ranged = new RangedWeaponStats();
        [SerializeField] private PlayerProjectile _projectilePrefab;
        [Tooltip("Optional separate prefab for the charged arrow. Falls back to the normal projectile.")]
        [SerializeField] private PlayerProjectile _chargedProjectilePrefab;
        [SerializeField] private TelegraphView _telegraphPrefab;
        [SerializeField] private PooledVfx _blastVfxPrefab;

        public string Id => _id;
        public string DisplayNameKey => _displayNameKey;
        public Sprite Icon => _icon;
        public Sprite HeldSprite => _heldSprite;
        public WeaponBehaviourKind Behaviour => _behaviour;
        public float BaseDamage => _baseDamage;
        public AttackDefinition[] Combo => _combo;
        public AttackDefinition Special => _special;
        public float SpecialCooldown => _specialCooldown;
        public float ComboResetTime => _comboResetTime;
        public Component SlashVfxPrefab => _slashVfxPrefab;
        public Component HitVfxPrefab => _hitVfxPrefab;
        public float VfxLifetime => _vfxLifetime;
        public RangedWeaponStats Ranged => _ranged;
        public PlayerProjectile ProjectilePrefab => _projectilePrefab;
        public PlayerProjectile ChargedProjectilePrefab => _chargedProjectilePrefab != null ? _chargedProjectilePrefab : _projectilePrefab;
        public TelegraphView TelegraphPrefab => _telegraphPrefab;
        public PooledVfx BlastVfxPrefab => _blastVfxPrefab;
    }
}
