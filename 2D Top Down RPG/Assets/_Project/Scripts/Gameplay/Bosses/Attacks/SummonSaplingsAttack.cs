using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Grumhal "Filiz Çağır": green ring telegraph, then pooled minions around the boss (capped). Alive minions die with the boss.</summary>
    public sealed class SummonSaplingsAttack : BossAttackBase
    {
        private const int Capacity = 8;
        private const float FullCircle = Mathf.PI * 2f;

        [SerializeField] private EnemyBrain _minionPrefab;
        [SerializeField] private EnemyDefinition _minionDefinition;
        [SerializeField] private PooledVfx _summonVfx;
        [SerializeField, Range(1, Capacity)] private int _count = 3;
        [SerializeField, Range(1, Capacity)] private int _maxAlive = 4;
        [SerializeField, Min(0.5f)] private float _ringRadius = 3f;
        [SerializeField, Min(0.5f)] private float _spawnDistance = 2.2f;

        private readonly List<EnemyBrain> _minions = new List<EnemyBrain>(Capacity);

        public override BossAttackKind Kind => BossAttackKind.SummonSaplings;

        public override void BeginTelegraph(float duration)
        {
            Boss.Telegraph.ShowRing(Boss.Position, _ringRadius, duration, TelegraphColor);
            Boss.Telegraph.FlashSprite(TelegraphColor, duration);
        }

        public override void BeginAttack()
        {
            if (_minionPrefab == null || !Services.TryGet(out IPoolService pool)) return;
            Prune();
            int toSpawn = Mathf.Min(_count, _maxAlive - _minions.Count);
            if (toSpawn <= 0) return;
            float start = EnemyRandom.Get().Range(0f, FullCircle);
            for (int i = 0; i < toSpawn; i++)
            {
                float angle = start + FullCircle * i / toSpawn;
                Vector2 pos = Boss.Position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _spawnDistance;
                EnemyBrain minion = pool.Spawn(_minionPrefab, pos, Quaternion.identity, Boss.SummonParent);
                minion.Configure(_minionDefinition, false);
                minion.Summoner = this;
                minion.Alert();
                _minions.Add(minion);
                BossFx.SpawnVfx(_summonVfx, pos);
            }
        }

        public override void Cancel() => Boss.Telegraph.CancelAll();

        public override void OnBossDied()
        {
            Boss.Telegraph.CancelAll();
            for (int i = _minions.Count - 1; i >= 0; i--)
            {
                EnemyBrain m = _minions[i];
                if (m != null && !m.IsDead && ReferenceEquals(m.Summoner, this)) m.Kill();
            }
            _minions.Clear();
        }

        private void Prune()
        {
            for (int i = _minions.Count - 1; i >= 0; i--)
            {
                EnemyBrain m = _minions[i];
                if (m == null || m.IsDead || !m.gameObject.activeInHierarchy || !ReferenceEquals(m.Summoner, this)) _minions.RemoveAt(i);
            }
        }
    }
}
