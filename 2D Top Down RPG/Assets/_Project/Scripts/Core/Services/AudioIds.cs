namespace EmberWick.Roguelite.Core
{
    /// <summary>Sound effect ids. Phase 8 generates the manifest from this enum; never use string ids.</summary>
    public enum SfxId
    {
        None = 0,
        // Player
        SwordSwing1 = 100, SwordSwing2, SwordSwing3, SwordHit, SwordHeavyHit, Dash, PlayerHurt, PlayerDeath, Footstep, LowHealthHeartbeat,
        // Combat generic
        HitFlesh = 200, HitCrit, EnemyTelegraph, EnemyAttack, EnemyHurt, EnemyDeath, Explosion,
        // World
        DoorLock = 300, DoorOpen, RoomCleared, ChestOpen, GoldPickup, Heal, RewardAppear,
        // UI
        UiHover = 400, UiClick, UiBack, UiError, UiSave, CardReveal, CardSelect, Purchase
    }

    public enum MusicId
    {
        None = 0, Menu, Hub, ForestExplore, ForestCombat, BossGrumhal, Victory, DeathStinger, Credits
    }
}
