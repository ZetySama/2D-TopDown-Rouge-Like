using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Raised once when a new run (or a restored run) begins.</summary>
    public struct RunStartedEvent : IEvent { public int Seed; public int BiomeIndex; }

    /// <summary>Raised when the run ends (boss of the last biome cleared, or the player died).</summary>
    public struct RunEndedEvent : IEvent { public bool Victory; public int Seed; public int RoomsVisited; public int Gold; }

    /// <summary>Raised when a graph node becomes the current room. RoomLoader reacts by loading its prefab.</summary>
    public struct RoomEnteredEvent : IEvent
    {
        public int NodeId;
        public RoomType Type;
        public RewardType Reward;
        public int BiomeIndex;
        /// <summary>Graph layer of the node (0 = start).</summary>
        public int Depth;
    }

    /// <summary>Raised the moment the player picks a door, before the next room loads (autosave / audio hook).</summary>
    public struct RoomExitChosenEvent : IEvent
    {
        public int FromNodeId;
        public int ToNodeId;
        public RoomType ToType;
        public RewardType ToReward;
    }

    /// <summary>Asks the UI to show the room-cleared banner (UI listens and drives BannerView).</summary>
    public struct RoomClearedBannerRequestEvent : IEvent
    {
        public int NodeId;
        public string TextKey;
        public float Hold;
    }

    /// <summary>Raised when a reward pickup is taken. Boon selection (Phase 4) and RunService gold listen to this.</summary>
    public struct RewardCollectedEvent : IEvent
    {
        public RewardType Type;
        public int Amount;
        public int NodeId;
    }
}
