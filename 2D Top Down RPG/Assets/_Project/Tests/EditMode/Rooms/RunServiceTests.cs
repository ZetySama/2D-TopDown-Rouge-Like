using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public class RunServiceTests
    {
        private RunService _run;
        private int _entered;
        private int _chosen;
        private int _started;
        private int _ended;
        private bool _lastVictory;
        private RoomEnteredEvent _lastEntered;

        [SetUp]
        public void SetUp()
        {
            EventBusRegistry.ClearAll();
            _entered = _chosen = _started = _ended = 0;
            _run = new RunService(new[] { RoomGraphParams.CreateDefault(), RoomGraphParams.CreateDefault() });
            EventBus<RoomEnteredEvent>.Subscribe(OnEntered);
            EventBus<RoomExitChosenEvent>.Subscribe(OnChosen);
            EventBus<RunStartedEvent>.Subscribe(OnStarted);
            EventBus<RunEndedEvent>.Subscribe(OnEnded);
        }

        [TearDown]
        public void TearDown()
        {
            _run.Dispose();
            EventBus<RoomEnteredEvent>.Unsubscribe(OnEntered);
            EventBus<RoomExitChosenEvent>.Unsubscribe(OnChosen);
            EventBus<RunStartedEvent>.Unsubscribe(OnStarted);
            EventBus<RunEndedEvent>.Unsubscribe(OnEnded);
        }

        private void OnEntered(RoomEnteredEvent e) { _entered++; _lastEntered = e; }
        private void OnChosen(RoomExitChosenEvent e) => _chosen++;
        private void OnStarted(RunStartedEvent e) => _started++;
        private void OnEnded(RunEndedEvent e) { _ended++; _lastVictory = e.Victory; }

        [Test]
        public void StartRun_EntersStartNode_AndRaisesEvents()
        {
            _run.StartRun(123);
            Assert.IsTrue(_run.IsActive);
            Assert.AreEqual(RoomType.Start, _run.CurrentNode.Type);
            Assert.AreEqual(1, _started);
            Assert.AreEqual(1, _entered);
            Assert.AreEqual(_run.CurrentNode.Id, _lastEntered.NodeId);
            Assert.AreEqual(1, _run.State.VisitedPath.Count);
            Assert.Greater(_run.GetExits().Count, 0);
        }

        [Test]
        public void ChooseExit_MovesToExit_AndTracksPath()
        {
            _run.StartRun(5);
            int target = _run.GetExits()[0].Id;
            Assert.IsTrue(_run.ChooseExit(target));
            Assert.AreEqual(target, _run.CurrentNode.Id);
            Assert.AreEqual(target, _run.State.CurrentNodeId);
            Assert.AreEqual(2, _run.State.VisitedPath.Count);
            Assert.AreEqual(1, _chosen);
            Assert.AreEqual(2, _entered);
        }

        [Test]
        public void ChooseExit_RejectsNonExit()
        {
            _run.StartRun(5);
            int bossId = _run.Graph.BossId;
            Assert.IsFalse(_run.ChooseExit(bossId));
            Assert.IsFalse(_run.ChooseExit(-1));
            Assert.AreEqual(_run.Graph.StartId, _run.CurrentNode.Id);
            Assert.AreEqual(0, _chosen);
        }

        [Test]
        public void WalkingAnyPath_ReachesBoss()
        {
            _run.StartRun(77);
            int guard = 0;
            while (_run.CurrentNode.Type != RoomType.Boss && guard++ < 32)
                Assert.IsTrue(_run.ChooseExit(_run.GetExits()[0].Id));
            Assert.AreEqual(RoomType.Boss, _run.CurrentNode.Type);
            Assert.AreEqual(0, _run.GetExits().Count);
        }

        [Test]
        public void CompleteBiome_AdvancesBiome_ThenEndsRunWithVictory()
        {
            _run.StartRun(9);
            WalkToBoss();
            _run.CompleteBiome();
            Assert.AreEqual(1, _run.State.BiomeIndex);
            Assert.AreEqual(RoomType.Start, _run.CurrentNode.Type);
            Assert.AreEqual(1, _run.State.VisitedPath.Count);
            WalkToBoss();
            _run.CompleteBiome();
            Assert.IsFalse(_run.IsActive);
            Assert.AreEqual(1, _ended);
            Assert.IsTrue(_lastVictory);
        }

        [Test]
        public void CompleteBiome_IgnoredOutsideBossRoom()
        {
            _run.StartRun(9);
            _run.CompleteBiome();
            Assert.AreEqual(0, _run.State.BiomeIndex);
            Assert.IsTrue(_run.IsActive);
        }

        [Test]
        public void PlayerDeath_EndsRunWithDefeat()
        {
            _run.StartRun(3);
            EventBus<PlayerDiedEvent>.Raise(new PlayerDiedEvent());
            Assert.IsFalse(_run.IsActive);
            Assert.AreEqual(1, _ended);
            Assert.IsFalse(_lastVictory);
        }

        [Test]
        public void GoldReward_AddsGold()
        {
            _run.StartRun(3);
            EventBus<RewardCollectedEvent>.Raise(new RewardCollectedEvent { Type = RewardType.Gold, Amount = 30 });
            Assert.AreEqual(30, _run.State.Gold);
        }

        [Test]
        public void Restore_RebuildsSameGraphAndPosition()
        {
            _run.StartRun(42);
            _run.ChooseExit(_run.GetExits()[0].Id);
            RunState saved = _run.Capture();
            int nodeCount = _run.Graph.Nodes.Count;
            int current = _run.CurrentNode.Id;

            var other = new RunService(new[] { RoomGraphParams.CreateDefault(), RoomGraphParams.CreateDefault() });
            other.Restore(saved);
            Assert.AreEqual(nodeCount, other.Graph.Nodes.Count);
            Assert.AreEqual(current, other.CurrentNode.Id);
            other.Dispose();
        }

        private void WalkToBoss()
        {
            int guard = 0;
            while (_run.CurrentNode.Type != RoomType.Boss && guard++ < 32) _run.ChooseExit(_run.GetExits()[0].Id);
            Assert.AreEqual(RoomType.Boss, _run.CurrentNode.Type);
        }
    }
}
