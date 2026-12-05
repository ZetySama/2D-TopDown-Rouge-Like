namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Kind of room a graph node represents. Values are stable: they are stored in saves.</summary>
    public enum RoomType
    {
        Combat = 0,
        Elite = 1,
        Treasure = 2,
        Shop = 3,
        Fountain = 4,
        Event = 5,
        MiniBoss = 6,
        Boss = 7,
        Start = 8
    }

    /// <summary>What the player is promised for clearing a room (shown as an icon on the door leading to it).</summary>
    public enum RewardType
    {
        None = 0,
        Boon = 1,
        Weapon = 2,
        Gold = 3,
        Heal = 4,
        EmberShards = 5,
        BossHeart = 6,
        Shop = 7
    }

    /// <summary>Helpers over <see cref="RoomType"/>.</summary>
    public static class RoomTypeExtensions
    {
        /// <summary>True when entering the room locks the doors and starts waves.</summary>
        public static bool HasWaves(this RoomType type)
        {
            return type == RoomType.Combat || type == RoomType.Elite || type == RoomType.MiniBoss || type == RoomType.Boss;
        }
    }
}
