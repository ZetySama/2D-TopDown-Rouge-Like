using EmberWick.Roguelite.Core;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>One enemy group inside a wave.</summary>
    [Serializable]
    public sealed class WaveEntry
    {
        [SerializeField] private EnemyDefinition _definition;
        [SerializeField] private EnemyBrain _prefab;
        [SerializeField] private int _count = 1;
        [SerializeField] private bool _elite;

        public EnemyDefinition Definition => _definition;
        public EnemyBrain Prefab => _prefab;
        public int Count => _count;
        public bool Elite => _elite;
    }

    /// <summary>A wave: seconds to wait after the previous wave is (nearly) cleared, then its entries.</summary>
    [Serializable]
    public sealed class WaveDefinition
    {
        [SerializeField] private float _delay = 1f;
        [SerializeField] private List<WaveEntry> _entries = new List<WaveEntry>();

        public float Delay => _delay;
        public IReadOnlyList<WaveEntry> Entries => _entries;

        public int TotalEnemies
        {
            get
            {
                int total = 0;
                for (int i = 0; i < _entries.Count; i++) total += Mathf.Max(0, _entries[i].Count);
                return total;
            }
        }
    }
}
