using System;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    public enum BoonCategory { Damage, AttackSpeed, Movement, Health, Crit, Dash, Element, Utility, Duo }

    /// <summary>Special (non-stat) boon behaviours. Duo kinds are pure flags read by the element layer.</summary>
    public enum BoonEffectKind
    {
        None = 0,
        FlatDamage,            // Value = flat damage added to the weapon's base damage
        LoneWolf,              // Value = damage fraction, Duration = radius (no enemy within => bonus)
        AttackSpeedStreak,     // Count = hits, Chance = window seconds, Value = attack speed fraction, Duration = buff seconds
        DashSpeedBuff,         // Value = move speed fraction, Duration = seconds
        RoomClearHeal,         // Value = fraction of max health
        SurviveLethal,         // Duration = invulnerability seconds
        GuaranteedCritEvery,   // Count = every Nth attack
        DashTrailFire,         // Value = damage per second, Duration = seconds the trail lives
        DashInvulnerability,   // Value = extra i-frame seconds
        OnHitFire,             // Chance
        OnHitPoison,           // Count = stacks
        OnHitIce,              // Chance
        OnHitLightning,        // Chance
        BonusVsElite,          // Value = damage fraction vs elites and bosses
        MeteorRain,            // Duration = interval seconds, Count = meteors, Value = damage
        DuoPlasma, DuoVaporize, DuoPlagueFlame, DuoFrostRot, DuoStaticDecay, DuoWinterStorm
    }

    /// <summary>One stat change of a boon level. Percent kinds use fractions (0.1 = +10%).</summary>
    [Serializable]
    public struct BoonStatMod
    {
        [SerializeField] private StatType _stat;
        [SerializeField] private ModifierKind _kind;
        [SerializeField] private float _value;
        [SerializeField] private bool _scaleWithRarity;

        public BoonStatMod(StatType stat, ModifierKind kind, float value, bool scaleWithRarity = true)
        {
            _stat = stat; _kind = kind; _value = value; _scaleWithRarity = scaleWithRarity;
        }

        public StatType Stat => _stat;
        public ModifierKind Kind => _kind;
        public float Value => _value;
        public bool ScaleWithRarity => _scaleWithRarity;
    }

    /// <summary>One special effect of a boon level (see <see cref="BoonEffectKind"/> for field meaning).</summary>
    [Serializable]
    public struct BoonEffect
    {
        [SerializeField] private BoonEffectKind _kind;
        [SerializeField] private float _chance;
        [SerializeField] private float _value;
        [SerializeField] private int _count;
        [SerializeField] private float _duration;
        [SerializeField] private bool _scaleWithRarity;

        public BoonEffect(BoonEffectKind kind, float chance = 0f, float value = 0f, int count = 0, float duration = 0f, bool scaleWithRarity = true)
        {
            _kind = kind; _chance = chance; _value = value; _count = count; _duration = duration; _scaleWithRarity = scaleWithRarity;
        }

        public BoonEffectKind Kind => _kind;
        public float Chance => _chance;
        public float Value => _value;
        public int Count => _count;
        public float Duration => _duration;
        public bool ScaleWithRarity => _scaleWithRarity;

        /// <summary>Copy with Chance and Value multiplied (chance capped at 1) when the effect scales with rarity.</summary>
        public BoonEffect Scaled(float multiplier)
        {
            if (!_scaleWithRarity) return this;
            BoonEffect e = this;
            e._chance = _kind == BoonEffectKind.AttackSpeedStreak || _kind == BoonEffectKind.LoneWolf ? _chance : Mathf.Min(1f, _chance * multiplier);
            e._value = _value * multiplier;
            return e;
        }
    }

    /// <summary>Numbers and text of one boon level (I, II, III).</summary>
    [Serializable]
    public sealed class BoonLevel
    {
        [SerializeField] private BoonStatMod[] _stats = Array.Empty<BoonStatMod>();
        [SerializeField] private BoonEffect[] _effects = Array.Empty<BoonEffect>();
        [Tooltip("Turkish default text. {0} is replaced by DisplayValue times the rarity multiplier.")]
        [SerializeField] private string _description;
        [SerializeField] private float _displayValue;
        [SerializeField] private bool _scaleDisplay = true;

        public BoonLevel() { }

        public BoonLevel(string description, float displayValue, BoonStatMod[] stats, BoonEffect[] effects, bool scaleDisplay = true)
        {
            _description = description; _displayValue = displayValue; _scaleDisplay = scaleDisplay;
            _stats = stats ?? Array.Empty<BoonStatMod>();
            _effects = effects ?? Array.Empty<BoonEffect>();
        }

        public BoonStatMod[] Stats => _stats;
        public BoonEffect[] Effects => _effects;
        public string Description => _description;
        public float DisplayValue => _displayValue;
        public bool ScaleDisplay => _scaleDisplay;
    }

    /// <summary>Designer data of one boon or duo boon (GDD 7.3 / 7.4).</summary>
    [CreateAssetMenu(menuName = "EmberWick/Boon/Boon Definition", fileName = "Boon_New")]
    public sealed class BoonDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [Tooltip("Unique positive number used as StatModifier.SourceId.")]
        [SerializeField] private int _sourceId;
        [SerializeField] private string _titleKey;
        [SerializeField] private string _descriptionKey;
        [SerializeField] private string _defaultTitle;
        [SerializeField] private Sprite _icon;
        [SerializeField] private BoonCategory _category;
        [SerializeField] private DamageElement _element;
        [SerializeField] private Rarity _minRarity;
        [SerializeField] private float _weight = 1f;
        [SerializeField] private bool _isDuo;
        [Tooltip("Duo: ids of the two boons that must be owned.")]
        [SerializeField] private string[] _prerequisites = Array.Empty<string>();
        [SerializeField] private BoonLevel[] _levels = Array.Empty<BoonLevel>();

        public string Id => _id;
        public int SourceId => _sourceId;
        public string TitleKey => _titleKey;
        public string DescriptionKey => _descriptionKey;
        public string DefaultTitle => _defaultTitle;
        public Sprite Icon => _icon;
        public BoonCategory Category => _category;
        public DamageElement Element => _element;
        public Rarity MinRarity => _minRarity;
        public float Weight => _weight;
        public bool IsDuo => _isDuo;
        public string[] Prerequisites => _prerequisites;
        public BoonLevel[] Levels => _levels;
        public int MaxLevel => _levels.Length;

        /// <summary>Fills every field (editor builder and tests).</summary>
        public void Configure(string id, int sourceId, BoonCategory category, DamageElement element, Rarity minRarity, float weight,
            bool isDuo, string[] prerequisites, string titleKey, string descriptionKey, string defaultTitle, BoonLevel[] levels, Sprite icon = null)
        {
            _id = id; _sourceId = sourceId; _category = category; _element = element; _minRarity = minRarity; _weight = weight;
            _isDuo = isDuo; _prerequisites = prerequisites ?? Array.Empty<string>();
            _titleKey = titleKey; _descriptionKey = descriptionKey; _defaultTitle = defaultTitle;
            _levels = levels ?? Array.Empty<BoonLevel>(); _icon = icon;
        }

        public BoonLevel GetLevel(int level) => _levels[Mathf.Clamp(level, 1, _levels.Length) - 1];

        /// <summary>Builds the UI card. Loc keys win when they exist; otherwise the Turkish default text is used.</summary>
        public BoonCardData BuildCard(Rarity rarity, int level, bool isUpgrade, float rarityMultiplier)
        {
            BoonLevel lv = GetLevel(level);
            string title = ResolveText(_titleKey, _defaultTitle);
            string fallback = lv.Description ?? string.Empty;
            if (fallback.Contains("{0}"))
            {
                float v = lv.DisplayValue * (lv.ScaleDisplay ? rarityMultiplier : 1f);
                fallback = fallback.Replace("{0}", v.ToString("0.#"));
            }
            return new BoonCardData
            {
                Id = _id, Title = title, Description = ResolveText(_descriptionKey, fallback), Rarity = rarity,
                Element = _element, Icon = _icon, Level = level, IsUpgrade = isUpgrade, IsDuo = _isDuo
            };
        }

        private static string ResolveText(string key, string fallback)
        {
            if (string.IsNullOrEmpty(key)) return fallback;
            string text = Loc.Get(key);
            return string.IsNullOrEmpty(text) || text == key ? fallback : text;
        }
    }
}
