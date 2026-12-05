using EmberWick.Roguelite.Core;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Persistent Run-scene object that swaps room prefabs. On RoomEnteredEvent: wipe closes, the old room is removed, the
    /// new room prefab is created from the biome's RoomDefinition, the player is moved to its spawn, the camera confiner is
    /// updated, the wipe opens, then the room's flow begins. Instantiate/Destroy are allowed here (room-load exception).
    /// </summary>
    public sealed class RoomLoader : MonoBehaviour
    {
        [SerializeField] private Transform _roomParent;
        [SerializeField] private Transform _player;
        [SerializeField] private CinemachineConfiner2D _confiner;
        [Tooltip("Optional: warped with the player so the camera does not pan across the new room.")]
        [SerializeField] private CinemachineCamera _virtualCamera;
        [SerializeField] private ScreenTransition _transition;
        [Tooltip("Optional: receives the biome's lighting preset.")]
        [SerializeField] private Light2D _globalLight;

        private Rigidbody2D _playerBody;
        private RoomController _current;
        private RoomEnteredEvent _pending;
        private bool _busy;
        private bool _hasPending;
        private MusicId _music;
        private int _lightBiome = -1;
        private System.Action _onClosed;
        private System.Action _onOpened;

        public RoomController CurrentRoom => _current;
        public bool IsBusy => _busy;

        private void Awake()
        {
            _onClosed = OnClosed;
            _onOpened = OnOpened;
            CachePlayer();
        }

        private void OnEnable()
        {
            EventBus<RoomEnteredEvent>.Subscribe(OnRoomEntered);
            EventBus<PlayerSpawnedEvent>.Subscribe(OnPlayerSpawned);
        }

        private void OnDisable()
        {
            EventBus<RoomEnteredEvent>.Unsubscribe(OnRoomEntered);
            EventBus<PlayerSpawnedEvent>.Unsubscribe(OnPlayerSpawned);
        }

        public void SetPlayer(Transform player)
        {
            _player = player;
            CachePlayer();
        }

        private void CachePlayer()
        {
            _playerBody = _player != null && _player.TryGetComponent(out Rigidbody2D body) ? body : null;
        }

        private void OnPlayerSpawned(PlayerSpawnedEvent evt)
        {
            if (evt.Player != null) SetPlayer(evt.Player.transform);
        }

        private void OnRoomEntered(RoomEnteredEvent evt)
        {
            if (_busy)
            {
                _pending = evt;
                _hasPending = true;
                return;
            }
            _busy = true;
            _pending = evt;
            _hasPending = false;
            SetGameplayInput(false);
            if (_current == null || _transition == null) OnClosed();
            else _transition.Close(_onClosed);
        }

        private void OnClosed()
        {
            LoadRoom(_pending);
            if (_transition == null) OnOpened();
            else _transition.Open(_onOpened);
        }

        private void OnOpened()
        {
            SetGameplayInput(true);
            if (_current != null) _current.Begin();
            _busy = false;
            if (!_hasPending) return;
            _hasPending = false;
            OnRoomEntered(_pending);
        }

        private void LoadRoom(RoomEnteredEvent evt)
        {
            UnloadCurrent();
            if (!Services.TryGet(out IRunService run) || run.Graph == null)
            {
                Debug.LogError("[RoomLoader] IRunService is not available; cannot load room.", this);
                return;
            }
            RoomNode node = run.Graph.Get(evt.NodeId);
            System.Collections.Generic.IReadOnlyList<RoomNode> exits = run.GetExits();
            BiomeDefinition biome = run.CurrentBiome;
            if (biome == null) { Debug.LogError("[RoomLoader] Current biome asset is missing.", this); return; }

            int sockets = node.Type == RoomType.Boss ? 1 : exits.Count;
            RoomDefinition definition = biome.PickRoom(node.Type, node.Layer, node.Reward, sockets, node.VariantSeed);
            if (definition == null || definition.Prefab == null)
            {
                Debug.LogError($"[RoomLoader] No room prefab for {node.Type} (layer {node.Layer}) in biome '{biome.Id}'.", this);
                return;
            }

            _current = Instantiate(definition.Prefab, _roomParent);
            _current.transform.localPosition = Vector3.zero;
            _current.Initialize(node, exits, _player);
            ApplyBiome(biome, evt.BiomeIndex, node.Type);
            PlacePlayer(_current);
            ApplyCameraBounds(_current);
        }

        private void UnloadCurrent()
        {
            if (_current == null) return;
            if (Services.TryGet(out IPoolService pool)) pool.DespawnAll();
            GameObject old = _current.gameObject;
            _current = null;
            old.SetActive(false);
            Destroy(old);
        }

        private void PlacePlayer(RoomController room)
        {
            if (_player == null) return;
            Vector3 target = room.PlayerSpawnPosition;
            Vector3 delta = target - _player.position;
            _player.position = target;
            if (_playerBody != null)
            {
                _playerBody.position = target;
                _playerBody.linearVelocity = Vector2.zero;
            }
            if (_virtualCamera != null) _virtualCamera.OnTargetObjectWarped(_player, delta);
        }

        private void ApplyCameraBounds(RoomController room)
        {
            if (_confiner == null) return;
            _confiner.BoundingShape2D = room.CameraBounds;
            _confiner.InvalidateBoundingShapeCache();
        }

        private void ApplyBiome(BiomeDefinition biome, int biomeIndex, RoomType type)
        {
            if (_globalLight != null && _lightBiome != biomeIndex)
            {
                _globalLight.color = biome.GlobalLightColor;
                _globalLight.intensity = biome.GlobalLightIntensity;
                _lightBiome = biomeIndex;
            }
            MusicId music = type == RoomType.Boss ? biome.BossMusic : biome.Music;
            if (music == _music || !Services.TryGet(out IAudioService audio)) return;
            _music = music;
            audio.PlayMusic(music);
        }

        private void SetGameplayInput(bool enabled)
        {
            if (Services.TryGet(out IInputService input)) input.SetGameplayEnabled(enabled);
        }
    }
}
