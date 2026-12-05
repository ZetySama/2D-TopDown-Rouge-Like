using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Boss room root component. RoomController calls <see cref="StartEncounter"/> instead of starting a WaveDirector:
    /// spawns the boss from the pool, runs BossIntroDirector, hands control to BossBrain and, once BossHealthBridge reports the
    /// defeat, raises RoomClearedEvent so RoomController runs its normal cleared flow (banner, BossHeart reward, doors).
    /// Also records encounters / deaths in BossEncounterMemory and plays the "player died" replica.
    /// </summary>
    public sealed class BossEncounter : MonoBehaviour
    {
        [SerializeField] private BossDefinition _definition;
        [Tooltip("Boss prefab root (BossBrain). Spawned from the pool.")]
        [SerializeField] private BossBrain _bossPrefab;
        [SerializeField] private Transform _spawnPoint;
        [Tooltip("Parent for the boss and its summoned minions (inside the room prefab).")]
        [SerializeField] private Transform _enemyParent;
        [SerializeField] private DialoguePlayer _dialogue;
        [SerializeField] private BossIntroDirector _intro;
        [SerializeField] private BossArena _arena;

        private BossBrain _boss;
        private BossHealthBridge _bridge;
        private bool _running;
        private bool _fightActive;

        public bool IsRunning => _running;
        public BossBrain Boss => _boss;

        private void OnEnable() => EventBus<PlayerDiedEvent>.Subscribe(OnPlayerDied);

        private void OnDisable()
        {
            EventBus<PlayerDiedEvent>.Unsubscribe(OnPlayerDied);
            Unbind();
            _running = false;
            _fightActive = false;
        }

        /// <summary>Spawns the boss and starts the intro. Ignored when already running.</summary>
        public void StartEncounter()
        {
            if (_running) return;
            if (_definition == null || _bossPrefab == null || !Services.TryGet(out IPoolService pool))
            {
                Debug.LogError("[BossEncounter] Missing definition, boss prefab or pool service; clearing the room.", this);
                RaiseCleared(transform.position);
                return;
            }

            Vector3 position = _spawnPoint != null ? _spawnPoint.position : transform.position;
            _boss = pool.Spawn(_bossPrefab, position, Quaternion.identity, _enemyParent);
            if (!_boss.TryGetComponent(out _bridge))
            {
                Debug.LogError("[BossEncounter] Boss prefab has no BossHealthBridge.", this);
                return;
            }
            _running = true;
            _boss.Prepare(_definition, _dialogue, _arena, _enemyParent);
            _bridge.ResetForEncounter();
            _bridge.Defeated += OnDefeated;

            DialogueContext context = BossEncounterMemory.CreateContext(_definition.Id);
            BossEncounterMemory.RegisterEncounter(_definition.Id);
            _arena?.ApplyPhase(0);
            if (_intro != null) _intro.Run(_boss, _bridge, _dialogue, in context, OnIntroFinished);
            else
            {
                _bridge.PublishBar(true);
                OnIntroFinished();
                _boss.BeginFight();
            }
        }

        private void OnIntroFinished() => _fightActive = true;

        private void OnDefeated()
        {
            Vector3 position = _boss != null ? _boss.transform.position : transform.position;
            Unbind();
            _fightActive = false;
            _running = false;
            EventBus<BossDefeatedEvent>.Raise(new BossDefeatedEvent { BossId = _definition.Id, Position = position });
            RaiseCleared(position);
        }

        private static void RaiseCleared(Vector3 position)
        {
            EventBus<RoomClearedEvent>.Raise(new RoomClearedEvent { LastKillPosition = position, TotalEnemies = 1 });
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            if (!_fightActive || _definition == null) return;
            _fightActive = false;
            BossEncounterMemory.RegisterDeath(_definition.Id);
            if (_dialogue == null) return;
            DialogueContext ctx = BossEncounterMemory.CreateContext(_definition.Id);
            DialogueDefinition line = DialogueConditions.Select(_definition.PlayerDiedDialogues, in ctx);
            if (line != null) _dialogue.Play(line, false);
        }

        private void Unbind()
        {
            if (_bridge != null) _bridge.Defeated -= OnDefeated;
            _bridge = null;
        }
    }
}
