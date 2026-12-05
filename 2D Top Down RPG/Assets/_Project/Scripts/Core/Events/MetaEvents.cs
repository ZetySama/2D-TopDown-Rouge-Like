namespace EmberWick.Roguelite.Core
{
    public enum Currency { Gold = 0, EmberShards = 1, BossHearts = 2 }

    /// <summary>Raised whenever a currency balance changes (HUD, hub, shop).</summary>
    public struct CurrencyChangedEvent : IEvent { public Currency Currency; public int Amount; public int Delta; }

    /// <summary>Run summary for the death / victory screen.</summary>
    public struct RunSummaryEvent : IEvent
    {
        public bool Victory;
        public string KilledBy;
        public float DurationSeconds;
        public int RoomsCleared;
        public int DamageDealt;
        public int BoonCount;
        public int EmberShardsEarned;
    }

    /// <summary>UI → gameplay/flow: player confirmed "return to hub" (death screen) or similar navigation.</summary>
    public struct NavigationRequestEvent : IEvent { public GameStateId Target; }
}
