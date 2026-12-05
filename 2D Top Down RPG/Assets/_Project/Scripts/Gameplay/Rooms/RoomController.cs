using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Root of a hand-made room prefab. Holds door sockets, player spawn, camera bounds and tilemaps, and runs the room flow:
    /// player enters, doors lock (+ DoorLock sfx), WaveDirector starts, RoomClearedEvent, short delay, banner request,
    /// reward appears, doors open (+ DoorOpen sfx). Rooms without waves open their doors immediately.
    /// RoomLoader calls <see cref="Initialize"/> then <see cref="Begin"/>.
    /// </summary>
    public sealed class RoomController : MonoBehaviour
    {
        private static readonly Color ClearedBannerColor = new Color(1f, 0.84f, 0.45f);
        public const string ClearedBannerKey = "banner.room_cleared";
        private const int PercentDivisor = 100;

        private enum Phase { Idle, Ready, Locking, Fighting, ClearedDelay, Open }

        [Header("Layout")]
        [SerializeField] private DoorSocket[] _sockets;
        [SerializeField] private Transform _playerSpawn;
        [SerializeField] private Transform _rewardPoint;
        [Tooltip("BoxCollider2D / PolygonCollider2D (trigger) used as the Cinemachine confiner shape.")]
        [SerializeField] private Collider2D _cameraBounds;

        [Header("Tilemaps")]
        [SerializeField] private Tilemap _ground;
        [SerializeField] private Tilemap _groundDetail;
        [SerializeField] private Tilemap _walls;
        [SerializeField] private Tilemap _decor;
        [SerializeField] private Tilemap _overhead;

        [Header("Flow")]
        [Tooltip("Only for Combat / Elite / MiniBoss / Boss rooms.")]
        [SerializeField] private WaveDirector _waveDirector;
        [Tooltip("Boss rooms only: when set (and the node is a Boss room) this replaces the WaveDirector. Raises RoomClearedEvent when the boss is defeated.")]
        [SerializeField] private BossEncounter _bossEncounter;
        [SerializeField] private RewardPickup _rewardPickup;
        [SerializeField, Min(0f)] private float _lockDelay = 0.4f;
        [SerializeField, Min(0f)] private float _clearedDelay = 0.6f;
        [SerializeField, Min(0f)] private float _bannerHold = 1.2f;

        [Header("Reward amounts")]
        [SerializeField, Min(0)] private int _goldMin = 25;
        [SerializeField, Min(0)] private int _goldMax = 40;
        [Tooltip("Percent of max HP restored by a Heal reward in a normal room.")]
        [SerializeField, Min(0)] private int _healRewardPercent = 25;
        [Tooltip("Percent of max HP restored by a Fountain.")]
        [SerializeField, Min(0)] private int _fountainHealPercent = 35;
        [SerializeField, Min(0)] private int _emberShardsAmount = 3;

        private RoomNode _node;
        private Health _playerHealth;
        private Phase _phase;
        private float _timer;
        private bool _useBossEncounter;

        public int SocketCount => _sockets != null ? _sockets.Length : 0;
        public Vector3 PlayerSpawnPosition => _playerSpawn != null ? _playerSpawn.position : transform.position;
        public Collider2D CameraBounds => _cameraBounds;
        public Tilemap Ground => _ground;
        public Tilemap GroundDetail => _groundDetail;
        public Tilemap Walls => _walls;
        public Tilemap Decor => _decor;
        public Tilemap Overhead => _overhead;
        public RoomNode Node => _node;
        public bool IsCleared => _phase == Phase.Open;

        private void OnEnable()
        {
            EventBus<RoomClearedEvent>.Subscribe(OnRoomCleared);
            EventBus<RewardCollectedEvent>.Subscribe(OnRewardCollected);
        }

        private void OnDisable()
        {
            EventBus<RoomClearedEvent>.Unsubscribe(OnRoomCleared);
            EventBus<RewardCollectedEvent>.Unsubscribe(OnRewardCollected);
        }

        /// <summary>Assigns graph exits to door sockets (extra sockets are sealed) and locks everything until <see cref="Begin"/>.</summary>
        public void Initialize(RoomNode node, IReadOnlyList<RoomNode> exits, Transform player)
        {
            _node = node;
            _playerHealth = player != null && player.TryGetComponent(out Health health) ? health : null;
            if (_rewardPickup != null) _rewardPickup.Hide();

            int sockets = SocketCount;
            bool isBoss = node.Type == RoomType.Boss;
            int needed = isBoss ? 1 : exits.Count;
            if (needed > sockets) Debug.LogError($"[RoomController] Room '{name}' has {sockets} door sockets but node {node.Id} needs {needed}.", this);

            for (int i = 0; i < sockets; i++)
            {
                DoorView door = _sockets[i] != null ? _sockets[i].Door : null;
                if (door == null) continue;
                if (isBoss && i == 0) door.ConfigureBiomeExit(RewardType.None);
                else if (!isBoss && i < exits.Count) door.Configure(exits[i]);
                else door.Seal();
            }
            _phase = Phase.Ready;
        }

        /// <summary>Called once the player stands in the room and the screen transition has opened.</summary>
        public void Begin()
        {
            if (_phase != Phase.Ready) return;
            if (RoomResume.ConsumeCleared(_node.Id)) { OpenDoors(); return; } // resumed run: room already cleared
            _useBossEncounter = _node.Type == RoomType.Boss && _bossEncounter != null;
            if (_useBossEncounter || (_node.Type.HasWaves() && _waveDirector != null))
            {
                SlamDoors();
                PlaySfx(SfxId.DoorLock);
                _timer = _lockDelay;
                _phase = Phase.Locking;
                return;
            }
            if (_node.Type.HasWaves()) Debug.LogWarning($"[RoomController] '{name}' is a {_node.Type} room without a WaveDirector; opening doors.", this);
            ShowReward();
            OpenDoors();
        }

        private void Update()
        {
            switch (_phase)
            {
                case Phase.Locking:
                    _timer -= Time.deltaTime;
                    if (_timer > 0f) break;
                    _phase = Phase.Fighting;
                    if (_useBossEncounter) _bossEncounter.StartEncounter();
                    else _waveDirector.StartWaves();
                    break;
                case Phase.ClearedDelay:
                    _timer -= Time.deltaTime;
                    if (_timer > 0f) break;
                    FinishClear();
                    break;
            }
        }

        private void OnRoomCleared(RoomClearedEvent evt)
        {
            if (_phase != Phase.Fighting) return;
            _phase = Phase.ClearedDelay;
            _timer = _clearedDelay;
        }

        private void FinishClear()
        {
            PlaySfx(SfxId.RoomCleared);
            EventBus<RoomClearedBannerRequestEvent>.Raise(new RoomClearedBannerRequestEvent
            {
                NodeId = _node.Id, TextKey = ClearedBannerKey, Hold = _bannerHold
            });
            EventBus<ShowBannerEvent>.Raise(new ShowBannerEvent
            {
                Text = Loc.Get(ClearedBannerKey), Color = ClearedBannerColor, Hold = _bannerHold
            });
            ShowReward();
            OpenDoors();
        }

        private void OpenDoors()
        {
            _phase = Phase.Open;
            PlaySfx(SfxId.DoorOpen);
            for (int i = 0; i < SocketCount; i++)
            {
                DoorView door = _sockets[i] != null ? _sockets[i].Door : null;
                if (door != null) door.SetLocked(false, true);
            }
        }

        private void SlamDoors()
        {
            for (int i = 0; i < SocketCount; i++)
            {
                DoorView door = _sockets[i] != null ? _sockets[i].Door : null;
                if (door != null) door.PlayLockSlam();
            }
        }

        private void ShowReward()
        {
            if (_rewardPickup == null || _node.Reward == RewardType.None) return;
            Vector3 position = _rewardPoint != null ? _rewardPoint.position : transform.position;
            _rewardPickup.Show(_node.Reward, RewardAmount(_node), _node.Id, position);
            PlaySfx(SfxId.RewardAppear);
        }

        private int RewardAmount(RoomNode node)
        {
            switch (node.Reward)
            {
                case RewardType.Gold:
                    return Services.TryGet(out IRunService run) && run.Random != null
                        ? run.Random.Loot.Range(_goldMin, _goldMax + 1)
                        : _goldMin;
                case RewardType.Heal: return node.Type == RoomType.Fountain ? _fountainHealPercent : _healRewardPercent;
                case RewardType.EmberShards: return _emberShardsAmount;
                default: return 1;
            }
        }

        /// <summary>Heal reward amount is a percent of max HP.</summary>
        private void OnRewardCollected(RewardCollectedEvent evt)
        {
            if (_node == null || evt.NodeId != _node.Id || evt.Type != RewardType.Heal || _playerHealth == null) return;
            _playerHealth.Heal(_playerHealth.Max * evt.Amount / PercentDivisor);
        }

        private void PlaySfx(SfxId id)
        {
            if (Services.TryGet(out IAudioService audio)) audio.PlaySfx(id, transform.position);
        }
    }
}
