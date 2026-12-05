using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Raised when a boss fight is fully over (defeat sequence and dialogue finished).</summary>
    public struct BossDefeatedEvent : IEvent
    {
        public string BossId;
        public Vector3 Position;
    }
}
