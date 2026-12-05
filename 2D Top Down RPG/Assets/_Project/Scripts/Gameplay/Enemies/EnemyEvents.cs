using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Raised when a dying enemy wants gold / ember drops spawned at <see cref="Position"/>.</summary>
    public struct LootDropRequestedEvent : IEvent
    {
        public Vector3 Position;
        public int Gold;
        public int Ember;
        public string EnemyId;
        public bool Elite;
    }

    /// <summary>Raised by WaveDirector once every wave has spawned and the last wave enemy is dead.</summary>
    public struct RoomClearedEvent : IEvent
    {
        public Vector3 LastKillPosition;
        public int TotalEnemies;
    }
}
