using System.Collections.Generic;
using UnityEngine;

namespace EmberWick.Roguelite.Core
{
    /// <summary>
    /// Prefab-keyed object pools. Instances live under this transform while pooled. Delayed despawns run on
    /// scaled time from a pre-allocated list (no coroutines, no per-call allocation after warm-up).
    /// </summary>
    public sealed class PoolService : MonoBehaviour, IPoolService
    {
        private const int InitialCapacity = 64;

        private struct Scheduled
        {
            public PooledObject Target;
            public int Version;
            public float DueTime;
        }

        private readonly Dictionary<GameObject, int> _prefabIds = new Dictionary<GameObject, int>();
        private readonly List<GameObject> _prefabs = new List<GameObject>(InitialCapacity);
        private readonly List<Stack<PooledObject>> _pools = new List<Stack<PooledObject>>(InitialCapacity);
        private readonly List<PooledObject> _active = new List<PooledObject>(InitialCapacity);
        private readonly List<Scheduled> _scheduled = new List<Scheduled>(InitialCapacity);
        private float _time;

        public int ActiveCount => _active.Count;

        public void Prewarm(Component prefab, int count)
        {
            if (prefab == null) return;
            int id = GetPrefabId(prefab.gameObject);
            for (int i = 0; i < count; i++)
            {
                PooledObject po = CreateInstance(id);
                Store(po);
            }
        }

        public T Spawn<T>(T prefab, Vector3 position, Quaternion rotation, Transform parent = null) where T : Component
        {
            int id = GetPrefabId(prefab.gameObject);
            Stack<PooledObject> stack = _pools[id];
            PooledObject po = null;
            while (stack.Count > 0 && po == null) po = stack.Pop();
            if (po == null) po = CreateInstance(id);

            Transform t = po.transform;
            t.SetParent(parent != null ? parent : transform, false);
            t.SetPositionAndRotation(position, rotation);
            po.InPool = false;
            po.SpawnVersion++;
            po.ActiveIndex = _active.Count;
            _active.Add(po);
            po.gameObject.SetActive(true);

            IPoolable[] poolables = po.Poolables;
            for (int i = 0; i < poolables.Length; i++) poolables[i].OnSpawned();
            return po.GetComponent<T>();
        }

        public void Despawn(Component instance) => Despawn(instance, 0f);

        public void Despawn(Component instance, float delay)
        {
            if (instance == null) return;
            PooledObject po = instance.GetComponent<PooledObject>();
            if (po == null || !ReferenceEquals(po.Owner, this))
            {
                Debug.LogWarning($"[PoolService] '{instance.name}' was not spawned from a pool; destroying it.", instance);
                Destroy(instance.gameObject);
                return;
            }
            if (po.InPool) return;

            if (delay <= 0f)
            {
                Release(po);
                return;
            }
            _scheduled.Add(new Scheduled { Target = po, Version = po.SpawnVersion, DueTime = _time + delay });
        }

        public void DespawnAll()
        {
            _scheduled.Clear();
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (i >= _active.Count) continue;
                PooledObject po = _active[i];
                if (po != null) Release(po);
            }
            _active.Clear();
        }

        private void Update()
        {
            _time += UnityEngine.Time.deltaTime;
            for (int i = _scheduled.Count - 1; i >= 0; i--)
            {
                if (i >= _scheduled.Count) continue;
                Scheduled s = _scheduled[i];
                if (_time < s.DueTime) continue;
                int last = _scheduled.Count - 1;
                _scheduled[i] = _scheduled[last];
                _scheduled.RemoveAt(last);
                if (s.Target != null && !s.Target.InPool && s.Target.SpawnVersion == s.Version) Release(s.Target);
            }
        }

        internal void Forget(PooledObject po)
        {
            if (po.ActiveIndex >= 0) RemoveActive(po);
        }

        private void Release(PooledObject po)
        {
            if (po.ActiveIndex >= 0) RemoveActive(po);
            IPoolable[] poolables = po.Poolables;
            for (int i = 0; i < poolables.Length; i++) poolables[i].OnDespawned();
            Store(po);
        }

        private void Store(PooledObject po)
        {
            po.InPool = true;
            po.gameObject.SetActive(false);
            po.transform.SetParent(transform, false);
            _pools[po.OriginPrefabId].Push(po);
        }

        private void RemoveActive(PooledObject po)
        {
            int index = po.ActiveIndex;
            int last = _active.Count - 1;
            if (index < 0 || index > last) { po.ActiveIndex = -1; return; }
            PooledObject moved = _active[last];
            _active[index] = moved;
            if (moved != null) moved.ActiveIndex = index;
            _active.RemoveAt(last);
            po.ActiveIndex = -1;
        }

        private int GetPrefabId(GameObject prefab)
        {
            if (_prefabIds.TryGetValue(prefab, out int id)) return id;
            id = _prefabs.Count;
            _prefabIds.Add(prefab, id);
            _prefabs.Add(prefab);
            _pools.Add(new Stack<PooledObject>(InitialCapacity));
            return id;
        }

        private PooledObject CreateInstance(int prefabId)
        {
            GameObject go = Instantiate(_prefabs[prefabId], transform);
            PooledObject po = go.GetComponent<PooledObject>();
            if (po == null) po = go.AddComponent<PooledObject>();
            po.Init(this, prefabId);
            return po;
        }
    }
}
