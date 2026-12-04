using UnityEngine;

namespace EmberWick.Roguelite.Core
{
    /// <summary>Raised by Health after damage was applied. FeelDirector, damage numbers and audio listen to this.</summary>
    public struct DamageAppliedEvent : IEvent
    {
        public DamageInfo Info;
        public DamageResult Result;
        public GameObject Target;
        public Team TargetTeam;
        public Vector3 Position;
    }

    public struct EntityDiedEvent : IEvent
    {
        public GameObject Entity;
        public Team Team;
        public Vector3 Position;
        public DamageInfo KillingBlow;
    }

    /// <summary>Raised when an attack starts its active window (for swing SFX, trails, camera nudge).</summary>
    public struct AttackPerformedEvent : IEvent
    {
        public GameObject Attacker;
        public Team Team;
        public int ComboIndex;
        public bool Heavy;
        public Vector2 Direction;
        public Vector3 Position;
    }
}
