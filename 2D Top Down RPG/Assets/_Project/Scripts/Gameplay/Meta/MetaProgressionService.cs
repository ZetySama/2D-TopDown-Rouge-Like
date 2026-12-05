using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Plain C# meta progression over the active slot's <see cref="SaveData"/>. Raises <see cref="CurrencyChangedEvent"/> and
    /// asks the save service to persist after purchases. Without an active slot every query returns neutral values.
    /// </summary>
    public sealed class MetaProgressionService : IMetaProgressionService, IDisposable
    {
        /// <summary>SourceId of all altar stat modifiers so they can be removed together.</summary>
        public const int ModifierSourceId = 700000;

        private readonly ISaveDataProvider _provider;
        private readonly ISaveService _save;
        private readonly IReadOnlyList<AltarUpgradeDefinition> _altar;
        private readonly List<StatModifier> _modifiers = new List<StatModifier>(8);
        private bool _subscribed;

        public MetaProgressionService(ISaveDataProvider provider, ISaveService save, IReadOnlyList<AltarUpgradeDefinition> altar)
        {
            _provider = provider ?? throw new ArgumentNullException(nameof(provider));
            _save = save;
            _altar = altar ?? Array.Empty<AltarUpgradeDefinition>();
        }

        public IReadOnlyList<AltarUpgradeDefinition> AltarDefinitions => _altar;

        /// <summary>Starts listening for run-collected ember shard rewards.</summary>
        public void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            EventBus<RewardCollectedEvent>.Subscribe(OnReward);
        }

        public void Dispose()
        {
            if (!_subscribed) return;
            _subscribed = false;
            EventBus<RewardCollectedEvent>.Unsubscribe(OnReward);
        }

        private void OnReward(RewardCollectedEvent evt)
        {
            if (evt.Type == RewardType.EmberShards) AddCurrency(Currency.EmberShards, evt.Amount);
        }

        public int GetBalance(Currency currency)
        {
            SaveData d = _provider.ActiveData;
            return d != null ? d.GetCurrency(currency) : 0;
        }

        public void AddCurrency(Currency currency, int amount)
        {
            SaveData d = _provider.ActiveData;
            if (d == null || amount == 0 || currency == Currency.Gold) return;
            int next = Math.Max(0, d.GetCurrency(currency) + amount);
            int delta = next - d.GetCurrency(currency);
            d.SetCurrency(currency, next);
            RaiseChanged(currency, next, delta);
        }

        public bool TrySpend(Currency currency, int amount)
        {
            SaveData d = _provider.ActiveData;
            if (d == null || amount < 0 || currency == Currency.Gold || d.GetCurrency(currency) < amount) return false;
            if (amount == 0) return true;
            int next = d.GetCurrency(currency) - amount;
            d.SetCurrency(currency, next);
            RaiseChanged(currency, next, -amount);
            return true;
        }

        public int GetAltarLevel(string id)
        {
            SaveData d = _provider.ActiveData;
            return d != null ? d.GetAltarLevel(id) : 0;
        }

        public bool CanUpgradeAltar(AltarUpgradeDefinition definition)
        {
            SaveData d = _provider.ActiveData;
            if (d == null || definition == null) return false;
            if (!definition.TryGetNextTier(d.GetAltarLevel(definition.Id), out AltarTier tier)) return false;
            return d.emberShards >= tier.ShardCost && d.bossHearts >= tier.HeartCost;
        }

        public bool TryUpgradeAltar(AltarUpgradeDefinition definition)
        {
            if (!CanUpgradeAltar(definition)) return false;
            SaveData d = _provider.ActiveData;
            int level = d.GetAltarLevel(definition.Id);
            definition.TryGetNextTier(level, out AltarTier tier);
            TrySpend(Currency.EmberShards, tier.ShardCost);
            TrySpend(Currency.BossHearts, tier.HeartCost);
            d.SetAltarLevel(definition.Id, level + 1);
            EventBus<AltarUpgradedEvent>.Raise(new AltarUpgradedEvent { Id = definition.Id, Level = level + 1 });
            _save?.SaveActive();
            return true;
        }

        public IReadOnlyList<StatModifier> GetRunStartModifiers()
        {
            _modifiers.Clear();
            SaveData d = _provider.ActiveData;
            if (d == null) return _modifiers;
            for (int i = 0; i < _altar.Count; i++)
            {
                AltarUpgradeDefinition def = _altar[i];
                if (def == null) continue;
                int level = d.GetAltarLevel(def.Id);
                if (level <= 0) continue;
                float value = def.GetValueAtLevel(level);
                switch (def.Kind)
                {
                    case AltarEffectKind.MaxHealth: Add(StatType.MaxHealth, ModifierKind.Flat, value); break;
                    case AltarEffectKind.Damage: Add(StatType.Damage, ModifierKind.PercentAdd, value); break;
                    case AltarEffectKind.DashCharges: Add(StatType.DashCharges, ModifierKind.Flat, value); break;
                    case AltarEffectKind.Luck: Add(StatType.Luck, ModifierKind.Flat, value); break;
                }
            }
            return _modifiers;
        }

        public RunStartBonuses GetRunStartBonuses()
        {
            var bonuses = new RunStartBonuses();
            SaveData d = _provider.ActiveData;
            if (d == null) return bonuses;
            for (int i = 0; i < _altar.Count; i++)
            {
                AltarUpgradeDefinition def = _altar[i];
                if (def == null) continue;
                int level = d.GetAltarLevel(def.Id);
                if (level <= 0) continue;
                float value = def.GetValueAtLevel(level);
                switch (def.Kind)
                {
                    case AltarEffectKind.ExtraLife: bonuses.HasExtraLife = true; bonuses.ExtraLifeHealthFraction = value; break;
                    case AltarEffectKind.Reroll: bonuses.ExtraRerolls = (int)Math.Round(value); break;
                    case AltarEffectKind.StartingGold: bonuses.StartingGold = (int)Math.Round(value); break;
                    case AltarEffectKind.FountainHeal: bonuses.FountainHealBonus = value; break;
                }
            }
            return bonuses;
        }

        public bool IsWeaponUnlocked(string weaponId)
        {
            SaveData d = _provider.ActiveData;
            return d != null && d.unlockedWeapons.Contains(weaponId);
        }

        public bool UnlockWeapon(string weaponId)
        {
            SaveData d = _provider.ActiveData;
            if (d == null || !SaveData.AddUnique(d.unlockedWeapons, weaponId)) return false;
            Discover("weapon", weaponId);
            _save?.SaveActive();
            return true;
        }

        public bool TryBuyWeapon(string weaponId, int heartCost)
        {
            if (IsWeaponUnlocked(weaponId) || !TrySpend(Currency.BossHearts, heartCost)) return false;
            return UnlockWeapon(weaponId);
        }

        public bool Discover(string category, string id)
        {
            SaveData d = _provider.ActiveData;
            return d != null && SaveData.AddUnique(d.codex, category + ":" + id);
        }

        public bool IsDiscovered(string category, string id)
        {
            SaveData d = _provider.ActiveData;
            return d != null && d.codex.Contains(category + ":" + id);
        }

        private void Add(StatType stat, ModifierKind kind, float value)
        {
            if (value != 0f) _modifiers.Add(new StatModifier(stat, kind, value, 0, ModifierSourceId));
        }

        private static void RaiseChanged(Currency currency, int amount, int delta)
            => EventBus<CurrencyChangedEvent>.Raise(new CurrencyChangedEvent { Currency = currency, Amount = amount, Delta = delta });
    }
}
