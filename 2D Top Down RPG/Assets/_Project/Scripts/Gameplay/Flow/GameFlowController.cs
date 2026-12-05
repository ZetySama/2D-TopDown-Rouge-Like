using System.IO;
using EmberWick.Roguelite.Core;
using UnityEngine;
using UnityEngine.InputSystem.UI;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Root of the Boot scene (survives the whole session). Owns the <see cref="GameStateMachine"/> and the scene swaps
    /// Boot → MainMenu → SlotSelect → Hub → Run → Death → Hub, registers the persistent services (save, settings, meta,
    /// flow), tallies each run from events and pays out the run-end rewards (Ember Shards, Boss Hearts).
    /// Navigation: NavigationRequestEvent targets MainMenu, SlotSelect, Hub, Combat (= continue run if one is suspended,
    /// else new run) and RoomLoading (= always a new run).
    /// </summary>
    [DefaultExecutionOrder(-950)]
    public sealed class GameFlowController : MonoBehaviour, IGameFlow
    {
        private static GameFlowController s_instance;

        [SerializeField] private SaveService _save;
        [SerializeField] private MetaConfig _config;
        [SerializeField] private ScreenTransition _transition;
        [SerializeField] private InputService _input;
        [SerializeField] private bool _autoStart = true;

        private readonly RunTally _tally = new RunTally();
        private GameStateMachine _machine;
        private SettingsService _settings;
        private MetaProgressionService _meta;
        private RunRewardCalculator _rewards;
        private SceneLoader _loader;
        private GameObject _lastHitSource;
        private RoomType _roomType;
        private int _biomeIndex;
        private bool _resumeRequested;
        private bool _resuming;
        private bool _summaryPending;
        private float _summaryTimer;
        private RunSummaryEvent _summary;

        /// <summary>True while a Boot-scene flow owns the session: Bootstrapper then keeps services/events on scene unload.</summary>
        public static bool KeepServices => s_instance != null;

        public GameStateId State => _machine != null && _machine.IsStarted ? _machine.Current : GameStateId.None;
        public bool IsLoading => _loader != null && _loader.IsLoading;
        public RunTally Tally => _tally;

        private void Awake()
        {
            if (s_instance != null && s_instance != this) { Destroy(gameObject); return; }
            s_instance = this;
            if (transform.parent == null) DontDestroyOnLoad(gameObject);

            _machine = new GameStateMachine();
            _loader = new SceneLoader(_transition);
            _settings = new SettingsService(Application.persistentDataPath);
            _rewards = new RunRewardCalculator(_config != null ? _config.Economy : null);
            _meta = new MetaProgressionService(_save, _save, _config != null ? _config.Altar : null);

            Services.Register<ISettingsService>(_settings);
            Services.Register<IMetaProgressionService>(_meta);
            Services.Register<IGameFlow>(this);
            EnsurePersistentInput();
            SettingsApplier.ApplyAll(_settings);
        }

        private void EnsurePersistentInput()
        {
            InputSystemUIInputModule uiModule = GetComponentInChildren<InputSystemUIInputModule>(true);
            if (uiModule != null) uiModule.deselectOnBackgroundClick = false;
            if (_input == null) _input = GetComponentInChildren<InputService>(true);
            if (_input == null && uiModule != null && uiModule.actionsAsset != null)
            {
                _input = gameObject.AddComponent<InputService>();
                _input.Initialize(uiModule.actionsAsset);
            }
            if (_input != null && !Services.Has<IInputService>())
                Services.Register<IInputService>(_input);
        }

        private void OnEnable()
        {
            if (s_instance != this) return;
            _settings.Changed += OnSettingChanged;
            _save.SlotChanged += OnSlotChanged;
            _meta.Subscribe();
            EventBus<NavigationRequestEvent>.Subscribe(OnNavigation);
            EventBus<RunStartedEvent>.Subscribe(OnRunStarted);
            EventBus<RunEndedEvent>.Subscribe(OnRunEnded);
            EventBus<RoomEnteredEvent>.Subscribe(OnRoomEntered);
            EventBus<RoomClearedEvent>.Subscribe(OnRoomCleared);
            EventBus<RewardCollectedEvent>.Subscribe(OnReward);
            EventBus<LootDropRequestedEvent>.Subscribe(OnLootDrop);
            EventBus<DamageAppliedEvent>.Subscribe(OnDamage);
        }

        private void OnDisable()
        {
            if (s_instance != this) return;
            _settings.Changed -= OnSettingChanged;
            if (_save != null) _save.SlotChanged -= OnSlotChanged;
            _meta.Dispose();
            EventBus<NavigationRequestEvent>.Unsubscribe(OnNavigation);
            EventBus<RunStartedEvent>.Unsubscribe(OnRunStarted);
            EventBus<RunEndedEvent>.Unsubscribe(OnRunEnded);
            EventBus<RoomEnteredEvent>.Unsubscribe(OnRoomEntered);
            EventBus<RoomClearedEvent>.Unsubscribe(OnRoomCleared);
            EventBus<RewardCollectedEvent>.Unsubscribe(OnReward);
            EventBus<LootDropRequestedEvent>.Unsubscribe(OnLootDrop);
            EventBus<DamageAppliedEvent>.Unsubscribe(OnDamage);
        }

        private void OnDestroy()
        {
            if (s_instance != this) return;
            s_instance = null;
            Services.Unregister<ISettingsService>(_settings);
            Services.Unregister<IMetaProgressionService>(_meta);
            Services.Unregister<IGameFlow>(this);
            if (_input != null) Services.Unregister<IInputService>(_input);
        }

        private void Start()
        {
            if (s_instance != this) return;
            _machine.ChangeState(GameStateId.Boot);
            if (_autoStart) GoTo(GameStateId.MainMenu);
        }

        private void Update()
        {
            if (!_summaryPending) return;
            _summaryTimer -= Time.unscaledDeltaTime;
            if (_summaryTimer > 0f) return;
            _summaryPending = false;
            _machine.ChangeState(_summary.Victory ? GameStateId.Victory : GameStateId.Death);
            EventBus<RunSummaryEvent>.Raise(_summary);
        }

        private void OnApplicationQuit()
        {
            if (_settings != null) _settings.Save();
        }

        // ---- IGameFlow ----

        public void StartNewRun()
        {
            SaveData data = _save.ActiveData;
            if (data != null) { data.hasSuspendedRun = false; data.suspendedRun = new SuspendedRunData(); }
            _resumeRequested = false;
            _resuming = false;
            LoadRun();
        }

        public void ContinueRun()
        {
            SaveData data = _save.ActiveData;
            if (data == null || !data.hasSuspendedRun) { StartNewRun(); return; }
            _resumeRequested = true;
            _resuming = true;
            LoadRun();
        }

        public bool ConsumeResumeRequest()
        {
            bool value = _resumeRequested;
            _resumeRequested = false;
            return value;
        }

        public void GoTo(GameStateId target)
        {
            if (IsLoading) return;
            switch (target)
            {
                case GameStateId.MainMenu:
                    if (_loader.Current == SceneNames.MainMenu) _machine.ChangeState(GameStateId.MainMenu);
                    else LoadScene(SceneNames.MainMenu, GameStateId.MainMenu, true);
                    break;
                case GameStateId.SlotSelect:
                    if (_loader.Current == SceneNames.MainMenu) _machine.ChangeState(GameStateId.SlotSelect);
                    else LoadScene(SceneNames.MainMenu, GameStateId.SlotSelect, true);
                    break;
                case GameStateId.Hub:
                    if (_save.ActiveData == null) { GoTo(GameStateId.SlotSelect); break; }
                    LoadScene(SceneNames.Hub, GameStateId.Hub, true);
                    break;
                case GameStateId.Combat: ContinueRun(); break;
                case GameStateId.RoomLoading: StartNewRun(); break;
            }
        }

        // ---- navigation ----

        private void OnNavigation(NavigationRequestEvent evt) => GoTo(evt.Target);

        private void OnSlotChanged(int slot)
        {
            if (slot >= 0 && _machine.Current == GameStateId.SlotSelect) GoTo(GameStateId.Hub);
        }

        private void LoadRun()
        {
            if (_save.ActiveData == null || IsLoading) return;
            LoadScene(SceneNames.Run, GameStateId.Combat, false);
        }

        private async void LoadScene(string scene, GameStateId state, bool saveFirst)
        {
            if (saveFirst) _save.SaveActive();
            _summaryPending = false;
            if (_input != null)
            {
                _input.SetModalOpen(false);
                _input.SetGameplayEnabled(true);
                _input.SetUIEnabled(true);
            }
            await _loader.LoadAsync(scene, () => _machine.ChangeState(state));
        }

        // ---- run tally and rewards ----

        private void OnRunStarted(RunStartedEvent evt)
        {
            SaveData data = _save.ActiveData;
            _tally.Reset();
            _tally.StartTime = Time.time;
            _tally.ActiveCurseLevels = data != null ? data.activeCurse : 0;
            _lastHitSource = null;
            if (data == null) return;
            if (!_resuming) data.stats.runCount++;
        }

        private void OnRoomEntered(RoomEnteredEvent evt)
        {
            _roomType = evt.Type;
            _biomeIndex = evt.BiomeIndex;
        }

        private void OnRoomCleared(RoomClearedEvent evt)
        {
            SaveData data = _save.ActiveData;
            if (_roomType != RoomType.Boss || data == null) return;
            bool firstEver = !data.stats.bossBiomesKilled.Contains(_biomeIndex);
            if (firstEver) data.stats.bossBiomesKilled.Add(_biomeIndex);
            data.stats.bossKills++;
            _tally.AddBoss(_biomeIndex, firstEver);
        }

        private void OnReward(RewardCollectedEvent evt)
        {
            if (evt.Type == RewardType.BossHeart && _tally.ConsumeHeart()) _meta.AddCurrency(Currency.BossHearts, 1);
        }

        private void OnLootDrop(LootDropRequestedEvent evt)
        {
            if (evt.Elite) _tally.AddElite();
        }

        private void OnDamage(DamageAppliedEvent evt)
        {
            if (!evt.Result.Applied) return;
            if (evt.TargetTeam == Team.Enemy && evt.Info.SourceTeam == Team.Player) _tally.AddDamage(evt.Result.FinalAmount);
            else if (evt.TargetTeam == Team.Player) _lastHitSource = evt.Info.Source;
        }

        private void OnRunEnded(RunEndedEvent evt)
        {
            SaveData data = _save.ActiveData;
            if (data == null) return;
            _resuming = false;

            int rooms = evt.RoomsVisited;
            int biome = _biomeIndex;
            if (Services.TryGet(out IRunService run) && run.State != null)
            {
                rooms = run.State.RoomsCleared;
                biome = run.State.BiomeIndex;
            }

            RunRewardResult reward = _rewards.Calculate(new RunRewardInput
            {
                RoomsCleared = rooms,
                ElitesKilled = _tally.ElitesKilled,
                BossesKilled = _tally.BossesKilled,
                FirstTimeBossKills = _tally.FirstTimeBossKills,
                Victory = evt.Victory,
                ActiveCurseLevels = _tally.ActiveCurseLevels
            });
            _meta.AddCurrency(Currency.EmberShards, reward.Shards);

            data.stats.roomsCleared += rooms;
            data.stats.furthestBiome = Mathf.Max(data.stats.furthestBiome, biome);
            if (evt.Victory) data.stats.victoryCount++; else data.stats.deathCount++;
            data.hasSuspendedRun = false;
            data.suspendedRun = new SuspendedRunData();
            _save.SaveActive();

            int boons = Services.TryGet(out IBoonService boonService) && boonService.State != null ? boonService.State.Count : 0;
            _summary = new RunSummaryEvent
            {
                Victory = evt.Victory,
                KilledBy = evt.Victory ? string.Empty : ResolveKiller(),
                DurationSeconds = _tally.ElapsedSeconds(Time.time),
                RoomsCleared = rooms,
                DamageDealt = Mathf.RoundToInt(_tally.DamageDealt),
                BoonCount = boons,
                EmberShardsEarned = reward.Shards
            };
            _summaryPending = true;
            _summaryTimer = _config != null ? _config.DeathScreenDelay : 0f;
        }

        private string ResolveKiller()
        {
            if (_lastHitSource == null) return string.Empty;
            string name = _lastHitSource.name;
            const string cloneSuffix = "(Clone)";
            return name.EndsWith(cloneSuffix) ? name.Substring(0, name.Length - cloneSuffix.Length) : name;
        }

        private void OnSettingChanged(string key) => SettingsApplier.Apply(_settings, key);
    }
}
