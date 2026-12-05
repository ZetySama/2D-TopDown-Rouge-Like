using System.Collections.Generic;
using NUnit.Framework;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Tests
{
    public class StateMachineTests
    {
        private sealed class LogState : IState
        {
            private readonly string _name;
            private readonly List<string> _log;
            public LogState(string name, List<string> log) { _name = name; _log = log; }
            public void Enter() => _log.Add(_name + ":enter");
            public void Tick(float dt) => _log.Add(_name + ":tick");
            public void Exit() => _log.Add(_name + ":exit");
        }

        private readonly List<GameStateChangedEvent> _events = new List<GameStateChangedEvent>();
        private void OnChanged(GameStateChangedEvent e) => _events.Add(e);

        [SetUp]
        public void SetUp()
        {
            _events.Clear();
            EventBus<GameStateChangedEvent>.Clear();
            EventBus<GameStateChangedEvent>.Subscribe(OnChanged);
        }

        [TearDown]
        public void TearDown()
        {
            Services.Reset();
            EventBus<GameStateChangedEvent>.Clear();
        }

        [Test]
        public void ChangeState_CallsExitEnterAndRaisesEvent()
        {
            var log = new List<string>();
            var sm = new GameStateMachine();
            sm.AddState(GameStateId.Hub, new LogState("hub", log));
            sm.AddState(GameStateId.Combat, new LogState("combat", log));
            Assert.IsTrue(sm.ChangeState(GameStateId.Hub));
            Assert.IsTrue(sm.ChangeState(GameStateId.Combat));
            CollectionAssert.AreEqual(new[] { "hub:enter", "hub:exit", "combat:enter" }, log);
            Assert.AreEqual(2, _events.Count);
            Assert.AreEqual(GameStateId.None, _events[0].From);
            Assert.AreEqual(GameStateId.Hub, _events[1].From);
            Assert.AreEqual(GameStateId.Combat, _events[1].To);
        }

        [Test]
        public void ChangeState_SameState_ReturnsFalse()
        {
            var sm = new GameStateMachine();
            sm.ChangeState(GameStateId.Hub);
            Assert.IsFalse(sm.ChangeState(GameStateId.Hub));
        }

        [Test]
        public void PushPop_OverlayKeepsBaseAndStopsItsTick()
        {
            var log = new List<string>();
            var sm = new GameStateMachine();
            sm.AddState(GameStateId.Combat, new LogState("combat", log));
            sm.AddState(GameStateId.Paused, new LogState("paused", log));
            sm.ChangeState(GameStateId.Combat);
            log.Clear();
            Assert.IsTrue(sm.Push(GameStateId.Paused));
            sm.Tick(0.1f);
            Assert.IsTrue(sm.Pop());
            sm.Tick(0.1f);
            CollectionAssert.AreEqual(new[] { "paused:enter", "paused:tick", "paused:exit", "combat:tick" }, log);
            Assert.AreEqual(GameStateId.Combat, sm.Top);
            Assert.AreEqual(GameStateId.Paused, _events[1].To);
            Assert.AreEqual(GameStateId.Paused, _events[2].From);
            Assert.AreEqual(GameStateId.Combat, _events[2].To);
        }

        [Test]
        public void Pop_WithoutOverlay_ReturnsFalse()
        {
            Assert.IsFalse(new GameStateMachine().Pop());
        }

        [Test]
        public void TransitionTable_BlocksInvalid()
        {
            var sm = new GameStateMachine();
            sm.ChangeState(GameStateId.Hub);
            sm.AllowTransition(GameStateId.Hub, GameStateId.RoomLoading);
            Assert.IsFalse(sm.ChangeState(GameStateId.Death));
            Assert.AreEqual(GameStateId.Hub, sm.Current);
            Assert.IsTrue(sm.ChangeState(GameStateId.RoomLoading));
        }
    }
}
