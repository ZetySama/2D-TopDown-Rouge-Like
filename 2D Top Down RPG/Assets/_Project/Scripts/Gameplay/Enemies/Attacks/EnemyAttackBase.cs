using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Base class with no-op defaults for IEnemyAttack. Subclasses override only the phases they need.</summary>
    public abstract class EnemyAttackBase : MonoBehaviour, IEnemyAttack
    {
        protected EnemyBrain Brain { get; private set; }
        protected EnemyDefinition Def => Brain.Definition;

        public virtual void Initialize(EnemyBrain brain) => Brain = brain;
        public virtual void ResetState() { }
        public virtual void BeginTelegraph(float duration) { }
        public virtual void TickTelegraph(float dt, float normalized) { }
        public virtual void BeginAttack(float duration) { }
        public virtual bool TickAttack(float dt, float normalized) => true;
        public virtual void BeginRecover() { }
        public virtual void Cancel() { }
        public virtual void OnOwnerDied() => Cancel();
        public virtual void TickDead(float dt) { }

        protected Vector2 DirectionToTarget()
        {
            Vector2 to = Brain.TargetPosition - Brain.Position;
            return to.sqrMagnitude > 0.0001f ? to.normalized : (Brain.FacingRight ? Vector2.right : Vector2.left);
        }

        protected static void SpawnVfx(PooledVfx prefab, Vector3 position)
        {
            if (prefab != null && Services.TryGet(out IPoolService pool)) pool.Spawn(prefab, position, Quaternion.identity);
        }
    }
}
