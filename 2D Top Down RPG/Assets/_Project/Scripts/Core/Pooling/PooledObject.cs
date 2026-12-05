using UnityEngine;

namespace EmberWick.Roguelite.Core
{
    /// <summary>Added by <see cref="PoolService"/> to every pooled instance; caches its IPoolable components once.</summary>
    public sealed class PooledObject : MonoBehaviour
    {
        private PoolService _owner;
        private IPoolable[] _poolables;

        internal PoolService Owner => _owner;
        public int OriginPrefabId { get; private set; }
        public bool InPool { get; internal set; }
        /// <summary>Incremented on every spawn; lets delayed despawns detect a reused instance.</summary>
        public int SpawnVersion { get; internal set; }
        internal int ActiveIndex { get; set; } = -1;
        public IPoolable[] Poolables => _poolables;

        internal void Init(PoolService owner, int prefabId)
        {
            _owner = owner;
            OriginPrefabId = prefabId;
            _poolables = GetComponents<IPoolable>();
        }

        private void OnDestroy()
        {
            if (_owner != null) _owner.Forget(this);
        }
    }
}
