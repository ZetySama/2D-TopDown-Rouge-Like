using System.Collections.Generic;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Gives meta systems access to the active slot's data without knowing the save service.</summary>
    public interface ISaveDataProvider
    {
        /// <summary>Data of the loaded slot, or null when no slot is active.</summary>
        SaveData ActiveData { get; }
    }

    /// <summary>Non-modifier bonuses the altar grants at run start.</summary>
    public struct RunStartBonuses
    {
        public bool HasExtraLife;
        /// <summary>Fraction of max health restored on revive.</summary>
        public float ExtraLifeHealthFraction;
        public int ExtraRerolls;
        public int StartingGold;
        /// <summary>Added to the fountain heal fraction (0.1 = +10 percentage points of the fountain's amount).</summary>
        public float FountainHealBonus;
    }

    /// <summary>Permanent progression on the active slot: currencies, altar, unlocks, codex.</summary>
    public interface IMetaProgressionService
    {
        IReadOnlyList<AltarUpgradeDefinition> AltarDefinitions { get; }
        int GetBalance(Currency currency);
        void AddCurrency(Currency currency, int amount);
        bool TrySpend(Currency currency, int amount);
        int GetAltarLevel(string id);
        bool CanUpgradeAltar(AltarUpgradeDefinition definition);
        bool TryUpgradeAltar(AltarUpgradeDefinition definition);
        /// <summary>Stat modifiers for the player at run start. The returned list is reused; do not keep it.</summary>
        IReadOnlyList<StatModifier> GetRunStartModifiers();
        RunStartBonuses GetRunStartBonuses();
        bool IsWeaponUnlocked(string weaponId);
        /// <summary>Permanently unlocks a weapon; true when it was newly unlocked.</summary>
        bool UnlockWeapon(string weaponId);
        /// <summary>Unlocks a weapon by spending Boss Hearts.</summary>
        bool TryBuyWeapon(string weaponId, int heartCost);
        /// <summary>Codex entry discovered; true when new. Category e.g. enemy/boss/weapon/boon/npc.</summary>
        bool Discover(string category, string id);
        bool IsDiscovered(string category, string id);
    }
}
