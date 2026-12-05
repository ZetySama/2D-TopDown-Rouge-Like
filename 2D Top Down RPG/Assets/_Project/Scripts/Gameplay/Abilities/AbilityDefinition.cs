using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    public enum AbilityKind { ShadowCloak, WarCry, TimeWarp, ShieldShard, SpiritCall }

    /// <summary>Data of one active ability (GDD 6). Unused fields are ignored by other kinds.</summary>
    [CreateAssetMenu(menuName = "EmberWick/Ability/Ability Definition", fileName = "Ability_New")]
    public sealed class AbilityDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _nameKey;
        [SerializeField] private string _defaultName;
        [SerializeField] private Sprite _icon;
        [SerializeField] private AbilityKind _kind;
        [SerializeField] private float _cooldown = 15f;
        [SerializeField] private float _duration = 3f;
        [SerializeField] private float _radius = 4f;
        [SerializeField] private float _damage;
        [Tooltip("Cloak: move speed bonus. Shield: reflect multiplier. Slow: remaining speed factor.")]
        [SerializeField] private float _speedBonus = 0.15f;
        [SerializeField] private float _firstHitMultiplier = 1.75f;
        [SerializeField] private float _eliteDurationScale = 0.5f;
        [SerializeField] private float _slowFactor = 0.5f;
        [SerializeField] private float _reflectMultiplier = 1.5f;
        [SerializeField] private int _summonCount = 1;
        [SerializeField] private float _summonInterval = 0.8f;
        [SerializeField] private float _summonSpeed = 5f;
        [SerializeField] private float _summonRange = 8f;
        [SerializeField] private float _projectileSpeed = 12f;
        [SerializeField] private SpiritOrb _summonPrefab;
        [SerializeField] private PlayerProjectile _projectilePrefab;
        [SerializeField] private PooledVfx _activateVfx;
        [SerializeField, Range(0f, 1f)] private float _cloakAlpha = 0.35f;

        public string Id => _id;
        public string NameKey => _nameKey;
        public string DefaultName => _defaultName;
        public Sprite Icon => _icon;
        public AbilityKind Kind => _kind;
        public float Cooldown => _cooldown;
        public float Duration => _duration;
        public float Radius => _radius;
        public float Damage => _damage;
        public float SpeedBonus => _speedBonus;
        public float FirstHitMultiplier => _firstHitMultiplier;
        public float EliteDurationScale => _eliteDurationScale;
        public float SlowFactor => _slowFactor;
        public float ReflectMultiplier => _reflectMultiplier;
        public int SummonCount => _summonCount;
        public float SummonInterval => _summonInterval;
        public float SummonSpeed => _summonSpeed;
        public float SummonRange => _summonRange;
        public float ProjectileSpeed => _projectileSpeed;
        public SpiritOrb SummonPrefab => _summonPrefab;
        public PlayerProjectile ProjectilePrefab => _projectilePrefab;
        public PooledVfx ActivateVfx => _activateVfx;
        public float CloakAlpha => _cloakAlpha;
    }
}
