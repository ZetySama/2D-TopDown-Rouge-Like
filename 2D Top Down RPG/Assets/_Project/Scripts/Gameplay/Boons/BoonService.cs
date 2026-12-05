using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Boon flow control for other systems (shop, meta).</summary>
    public interface IBoonService
    {
        bool IsOfferOpen { get; }
        int RerollsLeft { get; }
        PlayerBoonState State { get; }
        void AddRerolls(int count);
        /// <summary>Opens a boon offer right now (debug, boon shrines).</summary>
        void OpenOffer();
    }

    /// <summary>
    /// Listens for boon rewards, builds three seeded cards (BoonOfferEvent), slows then pauses time while the UI is open,
    /// applies the chosen card (BoonAcquiredEvent) and handles rerolls. UI only talks through the Core boon events.
    /// </summary>
    public sealed class BoonService : MonoBehaviour, IBoonService
    {
        [SerializeField] private BoonConfig _config;
        [Tooltip("Optional; otherwise taken from PlayerSpawnedEvent.")]
        [SerializeField] private PlayerBoonBridge _bridge;

        private readonly List<BoonOfferEntry> _entries = new List<BoonOfferEntry>(4);
        private readonly List<string> _offeredIds = new List<string>(16);
        private BoonOfferGenerator _generator;
        private RunRandomStreams _fallbackStreams;
        private BoonCardData[] _cards;
        private ITimeService _time;
        private IInputService _input;
        private bool _open;
        private bool _pausePending;
        private bool _paused;
        private bool _inputLocked;
        private float _pauseAt;
        private int _rerollsLeft;
        private int _offersMade;

        public bool IsOfferOpen => _open;
        public int RerollsLeft => _rerollsLeft;
        public PlayerBoonState State => _bridge != null ? _bridge.State : null;

        private void Awake()
        {
            _generator = new BoonOfferGenerator(_config.Catalog, _config.Offer);
            _rerollsLeft = _config.RerollsPerRun;
        }

        private void OnEnable()
        {
            Services.Register<IBoonService>(this);
            EventBus<RewardCollectedEvent>.Subscribe(OnReward);
            EventBus<BoonChosenEvent>.Subscribe(OnChosen);
            EventBus<BoonRerollRequestedEvent>.Subscribe(OnRerollRequested);
            EventBus<PlayerSpawnedEvent>.Subscribe(OnPlayerSpawned);
            EventBus<RunStartedEvent>.Subscribe(OnRunStarted);
        }

        private void OnDisable()
        {
            Services.Unregister<IBoonService>(this);
            EventBus<RewardCollectedEvent>.Unsubscribe(OnReward);
            EventBus<BoonChosenEvent>.Unsubscribe(OnChosen);
            EventBus<BoonRerollRequestedEvent>.Unsubscribe(OnRerollRequested);
            EventBus<PlayerSpawnedEvent>.Unsubscribe(OnPlayerSpawned);
            EventBus<RunStartedEvent>.Unsubscribe(OnRunStarted);
            Close();
        }

        public void AddRerolls(int count) => _rerollsLeft = Mathf.Max(0, _rerollsLeft + count);

        private void OnPlayerSpawned(PlayerSpawnedEvent evt)
        {
            if (evt.Player != null && evt.Player.TryGetComponent(out PlayerBoonBridge bridge)) _bridge = bridge;
        }

        private void OnRunStarted(RunStartedEvent evt)
        {
            _rerollsLeft = _config.RerollsPerRun;
            _offersMade = 0;
            if (_bridge != null) _bridge.ResetRun();
        }

        private void OnReward(RewardCollectedEvent evt)
        {
            if (evt.Type == RewardType.Boon) OpenOffer();
        }

        public void OpenOffer()
        {
            if (_open || _bridge == null) return;
            _open = true;
            _offeredIds.Clear();
            Generate();
            if (_entries.Count == 0) { _open = false; return; }
            Raise();
            SetInputLocked(true);
            if (_time == null) Services.TryGet(out _time);
            if (_time != null)
            {
                _time.RequestSlowMotion(_config.SlowMotionScale, _config.SlowMotionSeconds);
                _pausePending = true;
                _pauseAt = Time.unscaledTime + _config.SlowMotionSeconds;
            }
        }

        private void Update()
        {
            if (!_pausePending || Time.unscaledTime < _pauseAt) return;
            _pausePending = false;
            if (_time == null) return;
            _time.SetPaused(true);
            _paused = true;
        }

        private RunRandomStreams Streams
        {
            get
            {
                if (Services.TryGet(out RunRandomStreams streams)) return streams;
                return _fallbackStreams ?? (_fallbackStreams = new RunRandomStreams(Environment.TickCount));
            }
        }

        private void Generate()
        {
            var ctx = new OfferContext { Luck = _bridge.Stats.Get(StatType.Luck) };
            if (Services.TryGet(out IRunService run) && run.IsActive)
            {
                ctx.BiomeIndex = run.State != null ? run.State.BiomeIndex : 0;
                ctx.EliteRoom = run.CurrentNode != null && run.CurrentNode.Type == RoomType.Elite;
            }
            ctx.GuaranteeElement = _offersMade == 0 && ctx.BiomeIndex == 0;
            _generator.Generate(Streams.Boons, _bridge.State, in ctx, _offeredIds, _entries);
        }

        private void Raise()
        {
            _cards = new BoonCardData[_entries.Count];
            for (int i = 0; i < _entries.Count; i++)
            {
                BoonOfferEntry e = _entries[i];
                _cards[i] = e.Definition.BuildCard(e.Rarity, e.Level, e.IsUpgrade, _config.Offer.GetMultiplier(e.Rarity));
            }
            EventBus<BoonOfferEvent>.Raise(new BoonOfferEvent { Cards = _cards, RerollsLeft = _rerollsLeft });
        }

        private void OnRerollRequested(BoonRerollRequestedEvent evt)
        {
            if (!_open || _rerollsLeft <= 0) return;
            _rerollsLeft--;
            for (int i = 0; i < _entries.Count; i++) _offeredIds.Add(_entries[i].Definition.Id);
            Generate();
            if (_entries.Count == 0) { Close(); return; }
            Raise();
        }

        private void OnChosen(BoonChosenEvent evt)
        {
            if (!_open || evt.Index < 0 || evt.Index >= _entries.Count) return;
            BoonOfferEntry entry = _entries[evt.Index];
            BoonCardData card = _cards[evt.Index];
            _bridge.Acquire(entry.Definition, entry.Rarity);
            _offersMade++;
            Close();
            EventBus<BoonAcquiredEvent>.Raise(new BoonAcquiredEvent { Card = card });
        }

        private void Close()
        {
            _open = false;
            _pausePending = false;
            _offeredIds.Clear();
            SetInputLocked(false);
            if (_paused && _time != null) _time.SetPaused(false);
            _paused = false;
        }

        private void SetInputLocked(bool locked)
        {
            if (_inputLocked == locked) return;
            if (_input == null && !Services.TryGet(out _input)) return;
            _inputLocked = locked;
            _input.SetGameplayEnabled(!locked);
            _input.SetModalOpen(locked);
            if (locked) _input.SetUIEnabled(true);
        }
    }
}
