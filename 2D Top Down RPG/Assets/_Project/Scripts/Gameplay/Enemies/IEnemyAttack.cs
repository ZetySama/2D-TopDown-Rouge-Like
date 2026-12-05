using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Per-type attack behaviour driven by EnemyBrain through the FSM phases. Implemented by MonoBehaviours on the enemy prefab.</summary>
    public interface IEnemyAttack
    {
        void Initialize(EnemyBrain brain);
        /// <summary>Clears per-life state; called when the enemy is spawned from or returned to the pool.</summary>
        void ResetState();
        void BeginTelegraph(float duration);
        void TickTelegraph(float dt, float normalized);
        void BeginAttack(float duration);
        /// <summary>Returns true when the active phase is finished before ActiveTime elapses.</summary>
        bool TickAttack(float dt, float normalized);
        void BeginRecover();
        /// <summary>Interrupt (stun, death, despawn): stop visuals, hitboxes and velocity.</summary>
        void Cancel();
        /// <summary>Owner died (Cancel is NOT called first): stop own visuals / hitboxes, optionally schedule death effects.</summary>
        void OnOwnerDied();
        void TickDead(float dt);
    }

    /// <summary>Gives enemies the player transform. Registered with Services by PlayerTargetTracker.</summary>
    public interface IPlayerTarget
    {
        Transform Player { get; }
    }
}
