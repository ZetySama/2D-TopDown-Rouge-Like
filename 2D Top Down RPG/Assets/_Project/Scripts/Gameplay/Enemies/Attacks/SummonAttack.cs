using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>spore_mother: green ring telegraph, then summons minions around itself (never more than SummonMaxAlive alive).</summary>
    public sealed class SummonAttack : EnemyAttackBase
    {
        private const int MinionCapacity = 8;
        private const float FullCircle = Mathf.PI * 2f;

        [SerializeField] private EnemyBrain _minionPrefab;
        [SerializeField] private EnemyDefinition _minionDefinition;
        [SerializeField] private float _spawnDistance = 1.1f;
        [SerializeField] private PooledVfx _summonVfx;

        private readonly List<EnemyBrain> _minions = new List<EnemyBrain>(MinionCapacity);

        public int AliveMinions
        {
            get { Prune(); return _minions.Count; }
        }

        public override void ResetState() => _minions.Clear();

        public override void BeginTelegraph(float duration)
        {
            Brain.Telegraph.ShowRing(Brain.Position, Def.AreaRadius, duration, Def.TelegraphColor);
            Brain.Telegraph.FlashSprite(Def.TelegraphColor, duration);
        }

        public override void BeginAttack(float duration)
        {
            if (_minionPrefab == null || !Services.TryGet(out IPoolService pool)) return;
            Prune();
            int toSpawn = Mathf.Min(Def.SummonCount, Def.SummonMaxAlive - _minions.Count);
            if (toSpawn <= 0) return;

            RunRandom rng = EnemyRandom.Get();
            float startAngle = rng.Range(0f, FullCircle);
            for (int i = 0; i < toSpawn; i++)
            {
                float angle = startAngle + FullCircle * i / toSpawn;
                Vector2 pos = Brain.Position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _spawnDistance;
                EnemyBrain minion = pool.Spawn(_minionPrefab, pos, Quaternion.identity);
                minion.Configure(_minionDefinition, false);
                minion.Summoner = this;
                _minions.Add(minion);
                SpawnVfx(_summonVfx, pos);
            }
        }

        public override void Cancel() => Brain.Telegraph.CancelAll();

        public override void OnOwnerDied()
        {
            Brain.Telegraph.CancelAll();
            for (int i = _minions.Count - 1; i >= 0; i--)
            {
                EnemyBrain m = _minions[i];
                if (m != null && ReferenceEquals(m.Summoner, this)) m.Kill();
            }
            _minions.Clear();
        }

        private void Prune()
        {
            for (int i = _minions.Count - 1; i >= 0; i--)
            {
                EnemyBrain m = _minions[i];
                if (m == null || m.IsDead || !m.gameObject.activeInHierarchy || !ReferenceEquals(m.Summoner, this))
                    _minions.RemoveAt(i);
            }
        }
    }
}
