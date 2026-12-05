namespace EmberWick.Roguelite.Core
{
    /// <summary>Physics layer indices. Tools/Setup/Apply Project Settings writes these names into TagManager.</summary>
    public static class GameLayers
    {
        public const int Default = 0;
        public const int Player = 6;
        public const int Enemy = 7;
        public const int PlayerHurtbox = 8;
        public const int EnemyHurtbox = 9;
        public const int PlayerHitbox = 10;
        public const int EnemyHitbox = 11;
        public const int Projectile = 12;
        public const int Walls = 13;
        public const int Interactable = 14;
        public const int Pickup = 15;

        public static readonly string[] Names =
        {
            null, null, null, null, null, null,
            "Player", "Enemy", "PlayerHurtbox", "EnemyHurtbox", "PlayerHitbox", "EnemyHitbox",
            "Projectile", "Walls", "Interactable", "Pickup"
        };

        public static int Mask(int layer) => 1 << layer;
    }

    /// <summary>Sorting layer names, bottom to top.</summary>
    public static class SortingLayers
    {
        public const string Background = "Background";
        public const string Ground = "Ground";
        public const string GroundDetail = "GroundDetail";
        public const string Shadows = "Shadows";
        public const string Entities = "Entities";
        public const string Projectiles = "Projectiles";
        public const string Vfx = "VFX";
        public const string Overhead = "Overhead";
        public const string UI = "UI";

        public static readonly string[] Ordered = { Background, Ground, GroundDetail, Shadows, Entities, Projectiles, Vfx, Overhead, UI };
    }
}
