using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Base for boss attacks: stores the owning BossBrain and shared timing fields; subclasses override the phases they use.</summary>
    public abstract class BossAttackBase : MonoBehaviour, IBossAttack
    {
        [SerializeField, Min(0.1f)] private float _telegraphTime = 1f;
        [SerializeField, Min(0f)] private float _recoverTime = 1f;
        [SerializeField] private Color _telegraphColor = new Color(1f, 0.3f, 0.2f, 0.8f);

        protected BossBrain Boss { get; private set; }

        public abstract BossAttackKind Kind { get; }
        public float TelegraphTime => _telegraphTime;
        public virtual float RecoverTime => _recoverTime;
        protected Color TelegraphColor => _telegraphColor;

        public virtual void Initialize(BossBrain boss) => Boss = boss;
        public virtual void BeginTelegraph(float duration) { }
        public virtual void TickTelegraph(float dt, float normalized) { }
        public virtual void BeginAttack() { }
        public virtual bool TickAttack(float dt) => true;
        public virtual void Cancel() { }
        public virtual void OnBossDied() => Cancel();
    }
}
