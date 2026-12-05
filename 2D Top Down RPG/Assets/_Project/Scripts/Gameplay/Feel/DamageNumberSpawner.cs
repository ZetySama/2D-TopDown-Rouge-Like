using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Spawns pooled DamageNumbers and merges rapid hits on one target (stacking window from FeelSettings).</summary>
    public sealed class DamageNumberSpawner
    {
        private const int StackCapacity = 32;

        private readonly FeelSettings _settings;
        private readonly DamageNumber _prefab;
        private readonly Transform _parent;
        private readonly DamageNumberStacker _stacker = new DamageNumberStacker(StackCapacity);
        private readonly DamageNumber[] _numbers = new DamageNumber[StackCapacity];
        private readonly int[] _tokens = new int[StackCapacity];
        private FeelRng _rng = new FeelRng(7u);
        private int _nextToken;

        public DamageNumberSpawner(FeelSettings settings, DamageNumber prefab, Transform parent)
        {
            _settings = settings; _prefab = prefab; _parent = parent;
        }

        public void Prewarm(IPoolService pool)
        {
            if (pool != null && _prefab != null) pool.Prewarm(_prefab, _settings.DamagePoolPrewarm);
        }

        public void Spawn(IPoolService pool, GameObject target, Vector3 position, int amount, in DamageNumberStyle style)
        {
            if (pool == null || _prefab == null || !_settings.DamageNumbersEnabled || amount <= 0) return;

            int key = target != null ? target.GetHashCode() : 0;
            int slot = _stacker.Add(key, Time.unscaledTime, _settings.DamageStackWindow, amount, out int total, out bool stacked);

            if (stacked)
            {
                DamageNumber existing = _numbers[slot];
                if (existing != null && existing.IsActive && existing.Token == _tokens[slot])
                {
                    DamageNumberStyle merged = style;
                    if (!style.Critical) merged.Scale = Mathf.Max(style.Scale, 1f);
                    existing.Restack(total, merged);
                    return;
                }
            }

            Vector3 origin = position + new Vector3(_rng.NextSigned() * _settings.DamageJitterX, _settings.DamageSpawnHeight, 0f);
            DamageNumber number = pool.Spawn(_prefab, origin, Quaternion.identity, _parent);
            int token = ++_nextToken;
            _numbers[slot] = number;
            _tokens[slot] = token;
            number.Begin(token, origin, total, style, _settings);
        }
    }
}
