using System;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Presentation model of one Altar of Power row. Filled by the hub controller from the meta progression service.</summary>
    [Serializable]
    public struct AltarEntryData
    {
        public string Id;
        public string DisplayName;
        public string Description;
        /// <summary>Purchased tiers (0..MaxLevel).</summary>
        public int Level;
        public int MaxLevel;
        /// <summary>Ember Shard (KP) cost of the next tier.</summary>
        public int Cost;
        /// <summary>Extra Boss Heart (BK) cost of the next tier, 0 when none.</summary>
        public int BossHeartCost;
        public bool CanAfford;
        public bool Locked;

        public bool IsMaxed => MaxLevel > 0 && Level >= MaxLevel;
        public bool CanPurchase => !Locked && !IsMaxed && CanAfford;
    }
}
