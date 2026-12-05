using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Grumhal "Kök Darbesi": roots burst from the ground one after another, the first exactly under the player and the
    /// rest scattered around that spot. Every burst gets a pooled ground ring that lasts the telegraph time (plus its
    /// sequence delay), then deals area damage.
    /// </summary>
    public sealed class RootEruptionAttack : BossAttackBase
    {
        private const int MaxEruptions = 12;
        private const float FullCircle = Mathf.PI * 2f;

        [SerializeField] private TelegraphView _ringPrefab;
        [SerializeField] private PooledVfx _eruptionVfx;
        [SerializeField, Range(1, MaxEruptions)] private int _count = 5;
        [SerializeField, Min(0.1f)] private float _radius = 1.4f;
        [Tooltip("Distance of the scattered bursts from the player's position.")]
        [SerializeField, Min(0f)] private float _spread = 3.5f;
        [Tooltip("Seconds between consecutive bursts.")]
        [SerializeField, Min(0.05f)] private float _stepDelay = 0.25f;
        [SerializeField, Min(0f)] private float _damage = 25f;
        [SerializeField, Min(0f)] private float _knockback = 1.5f;
        [SerializeField, Min(0f)] private float _shake = 0.6f;

        private readonly Vector2[] _points = new Vector2[MaxEruptions];
        private readonly bool[] _done = new bool[MaxEruptions];
        private readonly TelegraphView[] _rings = new TelegraphView[MaxEruptions];
        private readonly int[] _ringGenerations = new int[MaxEruptions];
        private AreaDamage _area;
        private float _elapsed;
        private int _remaining;

        public override BossAttackKind Kind => BossAttackKind.RootEruption;

        public override void Initialize(BossBrain boss)
        {
            base.Initialize(boss);
            _area = new AreaDamage(GameLayers.Mask(GameLayers.PlayerHurtbox));
        }

        public override void BeginTelegraph(float duration)
        {
            Vector2 center = Boss.TargetPosition;
            RunRandom rng = EnemyRandom.Get();
            float start = rng.Range(0f, FullCircle);
            _points[0] = center;
            for (int i = 1; i < _count; i++)
            {
                float angle = start + FullCircle * i / (_count - 1);
                _points[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _spread;
            }
            for (int i = 0; i < _count; i++)
            {
                _done[i] = false;
                ShowRing(i, _points[i], duration + i * _stepDelay);
            }
            _remaining = _count;
            Boss.Telegraph.FlashSprite(TelegraphColor, duration);
        }

        public override void BeginAttack() => _elapsed = 0f;

        public override bool TickAttack(float dt)
        {
            _elapsed += dt;
            for (int i = 0; i < _count; i++)
            {
                if (_done[i] || _elapsed < i * _stepDelay) continue;
                _done[i] = true;
                _remaining--;
                HideRing(i);
                Erupt(_points[i]);
            }
            return _remaining <= 0;
        }

        public override void Cancel()
        {
            _remaining = 0;
            Boss.Telegraph.CancelAll();
            for (int i = 0; i < _count; i++) HideRing(i);
        }

        private void ShowRing(int index, Vector2 point, float duration)
        {
            if (_ringPrefab == null || !Services.TryGet(out IPoolService pool)) return;
            TelegraphView ring = pool.Spawn(_ringPrefab, point, Quaternion.identity);
            ring.ShowRing(point, _radius, duration, TelegraphColor);
            _rings[index] = ring;
            _ringGenerations[index] = ring.Generation;
        }

        private void HideRing(int index)
        {
            TelegraphView ring = _rings[index];
            if (ring != null && ring.IsActive && ring.Generation == _ringGenerations[index]) ring.Hide();
            _rings[index] = null;
        }

        private void Erupt(Vector2 point)
        {
            DamageInfo info = Boss.CreateDamage(_damage, _knockback, Vector2.zero, DamageFlags.Heavy);
            _area.Apply(point, _radius, in info, transform);
            BossFx.SpawnVfx(_eruptionVfx, point);
            BossFx.Shake(_shake, Vector2.down);
        }
    }
}
