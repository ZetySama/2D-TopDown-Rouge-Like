using UnityEngine;

namespace EmberWick.Roguelite.Core
{
    public struct PlayerSpawnedEvent : IEvent { public GameObject Player; }
    public struct PlayerHealthChangedEvent : IEvent { public float Current; public float Max; public float Delta; }
    public struct PlayerDashedEvent : IEvent { public GameObject Player; public Vector2 From; public Vector2 Direction; public float Duration; }
    public struct PlayerDashChargesChangedEvent : IEvent { public int Current; public int Max; }
    public struct PlayerDiedEvent : IEvent { public Vector3 Position; }
}
