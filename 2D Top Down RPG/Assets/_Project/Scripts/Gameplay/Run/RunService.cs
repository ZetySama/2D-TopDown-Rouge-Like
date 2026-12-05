using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Plain C# run owner. Builds the biome graph from the seed, tracks the current node and visited path, and raises
    /// run/room events. Listens to player health, death and reward events to keep <see cref="RunState"/> current.
    /// </summary>
    public sealed class RunService : IRunService, IDisposable
    {
        private readonly IReadOnlyList<RoomGraphParams> _graphParams;
        private readonly IReadOnlyList<BiomeDefinition> _biomes;
        private readonly List<RoomNode> _exits = new List<RoomNode>(RoomGraph.MaxExits);
        private RunRandomStreams _streams;
        private bool _subscribed;

        public RunService(IReadOnlyList<RoomGraphParams> graphParams, IReadOnlyList<BiomeDefinition> biomes = null)
        {
            _graphParams = graphParams ?? throw new ArgumentNullException(nameof(graphParams));
            if (_graphParams.Count == 0) throw new ArgumentException("At least one biome is required.", nameof(graphParams));
            _biomes = biomes;
        }

        /// <summary>Creates a service whose graph params come from the given biome assets.</summary>
        public static RunService FromBiomes(IReadOnlyList<BiomeDefinition> biomes)
        {
            var list = new List<RoomGraphParams>(biomes.Count);
            for (int i = 0; i < biomes.Count; i++) list.Add(biomes[i].Graph);
            return new RunService(list, biomes);
        }

        public bool IsActive { get; private set; }
        public RunState State { get; private set; } = new RunState();
        public RoomGraph Graph { get; private set; }
        public RunRandomStreams Random => _streams;
        public int BiomeCount => _graphParams.Count;
        public RoomNode CurrentNode => Graph != null ? Graph.Get(State.CurrentNodeId) : null;

        public BiomeDefinition CurrentBiome
            => _biomes != null && State.BiomeIndex < _biomes.Count ? _biomes[State.BiomeIndex] : null;

        public void StartRun(int seed)
        {
            Unsubscribe();
            _streams = new RunRandomStreams(seed);
            State = new RunState { Seed = seed, BiomeIndex = 0 };
            BuildGraph();
            IsActive = true;
            Subscribe();
            EventBus<RunStartedEvent>.Raise(new RunStartedEvent { Seed = seed, BiomeIndex = 0 });
            EnterNode(Graph.StartId, false);
        }

        public void Restore(RunState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            Unsubscribe();
            _streams = new RunRandomStreams(state.Seed);
            _streams.SetState(state.Rng);
            State = state;
            BuildGraph();
            IsActive = true;
            Subscribe();
            EventBus<RunStartedEvent>.Raise(new RunStartedEvent { Seed = state.Seed, BiomeIndex = state.BiomeIndex });
            RaiseEntered(CurrentNode);
        }

        public IReadOnlyList<RoomNode> GetExits()
        {
            _exits.Clear();
            RoomNode node = CurrentNode;
            if (!IsActive || node == null) return _exits;
            for (int i = 0; i < node.Exits.Count; i++) _exits.Add(Graph.Get(node.Exits[i]));
            return _exits;
        }

        public bool ChooseExit(int nodeId)
        {
            RoomNode current = CurrentNode;
            if (!IsActive || current == null || !current.Exits.Contains(nodeId)) return false;
            RoomNode next = Graph.Get(nodeId);
            EventBus<RoomExitChosenEvent>.Raise(new RoomExitChosenEvent
            {
                FromNodeId = current.Id, ToNodeId = next.Id, ToType = next.Type, ToReward = next.Reward
            });
            State.RoomsCleared++;
            EnterNode(next.Id, true);
            return true;
        }

        public void CompleteBiome()
        {
            if (!IsActive || CurrentNode == null || CurrentNode.Type != RoomType.Boss) return;
            State.RoomsCleared++;
            if (State.BiomeIndex + 1 >= BiomeCount) { EndRun(true); return; }
            State.BiomeIndex++;
            State.VisitedPath.Clear();
            BuildGraph();
            EnterNode(Graph.StartId, false);
        }

        public void EndRun(bool victory)
        {
            if (!IsActive) return;
            IsActive = false;
            Unsubscribe();
            EventBus<RunEndedEvent>.Raise(new RunEndedEvent
            {
                Victory = victory, Seed = State.Seed, RoomsVisited = State.VisitedPath.Count, Gold = State.Gold
            });
        }

        public void AddGold(int amount) => State.Gold = Math.Max(0, State.Gold + amount);

        public RunState Capture()
        {
            if (_streams != null) State.Rng = _streams.GetState();
            return State;
        }

        public void Dispose() => Unsubscribe();

        private void BuildGraph()
        {
            int biome = Math.Min(State.BiomeIndex, _graphParams.Count - 1);
            Graph = RoomGraphGenerator.Generate(State.Seed, biome, _graphParams[biome]);
        }

        private void EnterNode(int nodeId, bool markVisited)
        {
            State.CurrentNodeId = nodeId;
            if (markVisited || State.VisitedPath.Count == 0) State.VisitedPath.Add(nodeId);
            RaiseEntered(Graph.Get(nodeId));
        }

        private void RaiseEntered(RoomNode node)
        {
            EventBus<RoomEnteredEvent>.Raise(new RoomEnteredEvent
            {
                NodeId = node.Id, Type = node.Type, Reward = node.Reward, BiomeIndex = State.BiomeIndex, Depth = node.Layer
            });
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            EventBus<PlayerHealthChangedEvent>.Subscribe(OnPlayerHealth);
            EventBus<PlayerDiedEvent>.Subscribe(OnPlayerDied);
            EventBus<RewardCollectedEvent>.Subscribe(OnRewardCollected);
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            EventBus<PlayerHealthChangedEvent>.Unsubscribe(OnPlayerHealth);
            EventBus<PlayerDiedEvent>.Unsubscribe(OnPlayerDied);
            EventBus<RewardCollectedEvent>.Unsubscribe(OnRewardCollected);
        }

        private void OnPlayerHealth(PlayerHealthChangedEvent evt)
        {
            State.PlayerHp = evt.Current;
            State.PlayerMaxHp = evt.Max;
        }

        private void OnPlayerDied(PlayerDiedEvent evt) => EndRun(false);

        private void OnRewardCollected(RewardCollectedEvent evt)
        {
            if (evt.Type == RewardType.Gold) AddGold(evt.Amount);
        }
    }
}
