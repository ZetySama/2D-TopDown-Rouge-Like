using System;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    public enum AltarEffectKind { MaxHealth, Damage, DashCharges, ExtraLife, Reroll, Luck, StartingGold, FountainHeal }

    /// <summary>One purchasable tier: cost in Ember Shards (and optionally Boss Hearts) and the effect value.</summary>
    [Serializable]
    public struct AltarTier
    {
        [SerializeField] private int _shardCost;
        [SerializeField] private int _heartCost;
        [Tooltip("Effect per tier (cumulative), or the absolute value for ExtraLife (revive health fraction).")]
        [SerializeField] private float _value;

        public AltarTier(int shardCost, int heartCost, float value) { _shardCost = shardCost; _heartCost = heartCost; _value = value; }

        public int ShardCost => _shardCost;
        public int HeartCost => _heartCost;
        public float Value => _value;
    }

    /// <summary>Permanent power altar entry (GDD 10.2). Tier N is bought with <c>Tiers[N-1]</c>.</summary>
    [CreateAssetMenu(menuName = "EmberWick/Meta/Altar Upgrade", fileName = "Altar_New")]
    public sealed class AltarUpgradeDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _nameTr;
        [SerializeField, TextArea] private string _descriptionTr;
        [SerializeField] private AltarEffectKind _kind;
        [SerializeField] private AltarTier[] _tiers = Array.Empty<AltarTier>();

        public string Id => _id;
        public string NameTr => _nameTr;
        public string DescriptionTr => _descriptionTr;
        public AltarEffectKind Kind => _kind;
        public int MaxLevel => _tiers != null ? _tiers.Length : 0;

        /// <summary>Tier bought when going from <paramref name="currentLevel"/> to the next one, or false at max level.</summary>
        public bool TryGetNextTier(int currentLevel, out AltarTier tier)
        {
            if (_tiers != null && currentLevel >= 0 && currentLevel < _tiers.Length) { tier = _tiers[currentLevel]; return true; }
            tier = default;
            return false;
        }

        /// <summary>Effect value at a level: sum of tier values, except ExtraLife which uses the reached tier's value.</summary>
        public float GetValueAtLevel(int level)
        {
            if (_tiers == null || level <= 0) return 0f;
            int capped = Mathf.Min(level, _tiers.Length);
            if (_kind == AltarEffectKind.ExtraLife) return _tiers[capped - 1].Value;
            float total = 0f;
            for (int i = 0; i < capped; i++) total += _tiers[i].Value;
            return total;
        }

        public void Configure(string id, string nameTr, string descriptionTr, AltarEffectKind kind, AltarTier[] tiers)
        {
            _id = id; _nameTr = nameTr; _descriptionTr = descriptionTr; _kind = kind; _tiers = tiers ?? Array.Empty<AltarTier>();
        }
    }
}
