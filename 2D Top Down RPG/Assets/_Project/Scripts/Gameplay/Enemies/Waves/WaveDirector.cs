using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Runs a room's waves: glowing ground ring 0.8 s before each spawn, enemies from the pool, a cap on simultaneous
    /// enemies, then RoomClearedEvent + FeelDirector last-kill slow-mo. Counting lives in WaveProgress.
    /// Also makes sure an AttackTokenService is registered with the right limit for the room type.
    /// </summary>
    public sealed class WaveDirector : MonoBehaviour
    {
        private const int Capacity = 16;

        private struct PendingSpawn
        {
            public int WaveEntry;
            public Vector2 Position;
            public float TimeLeft;
        }

        [SerializeField] private List<WaveDefinition> _waves = new List<WaveDefinition>();
        [SerializeField] private Transform[] _spawnPoints;
        [SerializeField] private Transform _enemyParent;
        [SerializeField] private FeelDirector _feelDirector;
        [SerializeField] private bool _startOnEnable;

        [Header("Pacing")]
        [SerializeField] private int _maxAlive = 5;
        [Tooltip("Next wave starts once the previous one is fully spawned and at most this many enemies remain.")]
        [SerializeField] private int _advanceWhenAliveAtMost;
        [SerializeField] private float _spawnInterval = 0.3f;
        [SerializeField] private float _spawnJitter = 0.5f;

        [Header("Spawn telegraph")]
        [SerializeField] private TelegraphView _spawnRingPrefab;
        [SerializeField] private float _spawnTelegraphTime = 0.8f;
        [SerializeField] private float _spawnRingRadius = 0.9f;
        [SerializeField] private Color _spawnRingColor = new Color(1f, 0.85f, 0.4f, 0.9f);

        [Header("Attack tokens")]
        [SerializeField] private bool _eliteRoom;
        [SerializeField] private int _normalTokens = 3;
        [SerializeField] private int _eliteTokens = 4;

        private readonly WaveProgress _progress = new WaveProgress();
        private readonly List<int> _queue = new List<int>(Capacity);
        private readonly List<int> _sizes = new List<int>(Capacity);
        private readonly List<PendingSpawn> _pending = new List<PendingSpawn>(Capacity);
        private readonly List<GameObject> _tracked = new List<GameObject>(Capacity);
        private AttackTokenService _tokens;
        private bool _ownsTokens;
        private bool _running;
        private bool _waitingForWave;
        private float _waveDelayTimer;
        private float _spawnCooldown;
        private Vector3 _lastKillPosition;
        private int _lastSpawnPoint = -1;

        public bool IsRunning => _running;
        public WaveProgress Progress => _progress;

        private void OnEnable()
        {
            EventBus<EntityDiedEvent>.Subscribe(OnEntityDied);
            SetupTokens();
            if (_startOnEnable) StartWaves();
        }

        private void OnDisable()
        {
            EventBus<EntityDiedEvent>.Unsubscribe(OnEntityDied);
            if (_ownsTokens && _tokens != null) Services.Unregister(_tokens);
            _ownsTokens = false;
            _tokens = null;
            _running = false;
        }

        /// <summary>Begins the first wave. Safe to call again after the room was cleared or aborted.</summary>
        public void StartWaves()
        {
            _sizes.Clear();
            for (int i = 0; i < _waves.Count; i++) _sizes.Add(_waves[i].TotalEnemies);
            _progress.Configure(_sizes);
            _queue.Clear();
            _pending.Clear();
            _tracked.Clear();
            _spawnCooldown = 0f;
            _waitingForWave = false;
            _lastSpawnPoint = -1;
            SetupTokens();
            _running = _waves.Count > 0;
        }

        public void Abort()
        {
            _running = false;
            _pending.Clear();
            _tracked.Clear();
            _queue.Clear();
        }

        private void Update()
        {
            if (!_running) return;
            float dt = Time.deltaTime;
            TickPending(dt);

            if (!_waitingForWave && _queue.Count == 0 && _progress.CanAdvance(_advanceWhenAliveAtMost))
            {
                _waitingForWave = true;
                _waveDelayTimer = _waves[_progress.CurrentWave + 1].Delay;
            }
            if (_waitingForWave)
            {
                _waveDelayTimer -= dt;
                if (_waveDelayTimer <= 0f) BeginWave();
                return;
            }

            _spawnCooldown -= dt;
            if (_queue.Count > 0 && _spawnCooldown <= 0f && _progress.CanSpawn(_maxAlive))
            {
                _spawnCooldown = _spawnInterval;
                ScheduleNextSpawn();
            }
        }

        private void BeginWave()
        {
            _waitingForWave = false;
            if (!_progress.BeginNextWave()) return;
            WaveDefinition wave = _waves[_progress.CurrentWave];
            _queue.Clear();
            for (int e = 0; e < wave.Entries.Count; e++)
                for (int n = 0; n < wave.Entries[e].Count; n++) _queue.Add(e);
            EnemyRandom.Get().Shuffle(_queue);
            _spawnCooldown = 0f;
        }

        private void ScheduleNextSpawn()
        {
            int last = _queue.Count - 1;
            int entry = _queue[last];
            _queue.RemoveAt(last);
            Vector2 pos = PickSpawnPosition();
            _progress.NotifySpawnStarted();
            _pending.Add(new PendingSpawn { WaveEntry = entry, Position = pos, TimeLeft = _spawnTelegraphTime });
            if (_spawnRingPrefab != null && Services.TryGet(out IPoolService pool))
            {
                TelegraphView ring = pool.Spawn(_spawnRingPrefab, pos, Quaternion.identity);
                ring.ShowRing(pos, _spawnRingRadius, _spawnTelegraphTime, _spawnRingColor);
            }
        }

        private void TickPending(float dt)
        {
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                PendingSpawn p = _pending[i];
                p.TimeLeft -= dt;
                if (p.TimeLeft > 0f) { _pending[i] = p; continue; }
                _pending.RemoveAt(i);
                SpawnEnemy(p);
            }
        }

        private void SpawnEnemy(PendingSpawn p)
        {
            WaveEntry entry = _waves[_progress.CurrentWave].Entries[p.WaveEntry];
            if (entry.Prefab == null || !Services.TryGet(out IPoolService pool))
            {
                Debug.LogError("[WaveDirector] Missing enemy prefab or IPoolService; spawn skipped.", this);
                if (_progress.NotifyKilled()) RoomCleared();
                return;
            }
            EnemyBrain brain = pool.Spawn(entry.Prefab, p.Position, Quaternion.identity, _enemyParent);
            brain.Configure(entry.Definition, entry.Elite);
            brain.Alert();
            _tracked.Add(brain.gameObject);
        }

        private Vector2 PickSpawnPosition()
        {
            RunRandom rng = EnemyRandom.Get();
            Vector2 basePos = transform.position;
            if (_spawnPoints != null && _spawnPoints.Length > 0)
            {
                int index = rng.Range(0, _spawnPoints.Length);
                if (_spawnPoints.Length > 1 && index == _lastSpawnPoint) index = (index + 1) % _spawnPoints.Length;
                _lastSpawnPoint = index;
                basePos = _spawnPoints[index].position;
            }
            return basePos + new Vector2(rng.Range(-_spawnJitter, _spawnJitter), rng.Range(-_spawnJitter, _spawnJitter));
        }

        private void OnEntityDied(EntityDiedEvent evt)
        {
            if (!_running || evt.Team != Team.Enemy) return;
            int index = _tracked.IndexOf(evt.Entity);
            if (index < 0) return;
            _tracked.RemoveAt(index);
            _lastKillPosition = evt.Position;
            if (_progress.NotifyKilled()) RoomCleared();
        }

        private void RoomCleared()
        {
            _running = false;
            // Last-kill slow-mo is driven by FeelDirector listening to RoomClearedEvent.
            EventBus<RoomClearedEvent>.Raise(new RoomClearedEvent { LastKillPosition = _lastKillPosition, TotalEnemies = _progress.TotalSpawned });
        }

        private void SetupTokens()
        {
            int limit = _eliteRoom ? _eliteTokens : _normalTokens;
            if (Services.TryGet(out _tokens)) { _tokens.SetMaxTokens(limit); return; }
            _tokens = new AttackTokenService(limit);
            Services.Register(_tokens);
            _ownsTokens = true;
        }
    }
}
