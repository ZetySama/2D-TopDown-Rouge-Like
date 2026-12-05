using System;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Tunable inputs of <see cref="RoomGraphGenerator"/> (embedded in BiomeDefinition). Defaults follow GDD 2.2/2.3.</summary>
    [Serializable]
    public sealed class RoomGraphParams
    {
        /// <summary>Rooms along a path before the boss, Start included.</summary>
        public int MinRooms = 6;
        public int MaxRooms = 8;
        /// <summary>Chance a layer is wider than 1 / an extra edge is added.</summary>
        public float BranchChance = 0.55f;
        public int MaxWidth = 3;
        /// <summary>Layers (excluding Start and Boss) forced to have at least 2 nodes, so side rooms always have a slot.</summary>
        public int MinWideLayers = 2;

        public int MinTreasure = 1;
        public int MaxTreasure = 2;
        public float ShopChance = 0.8f;
        public float FountainChance = 0.8f;
        public float EventChance = 0.35f;
        public int MaxEvents = 1;
        public int EliteMinLayer = 3;
        public float EliteChance = 0.25f;
        public int MaxElites = 2;
        public float MiniBossChance = 0.3f;
        public int MiniBossMinLayer = 2;

        public float WeaponChanceInTreasure = 0.5f;
        public float BossHeartChanceInMiniBoss = 0.5f;
        public float CombatBoonWeight = 50f;
        public float CombatGoldWeight = 25f;
        public float CombatHealWeight = 15f;
        public float CombatEmberWeight = 10f;

        public static RoomGraphParams CreateDefault() => new RoomGraphParams();
    }
}
