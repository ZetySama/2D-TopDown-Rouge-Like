using System;
using System.Collections.Generic;

namespace EmberWick.Roguelite.Core
{
    /// <summary>A single state of a <see cref="StateMachine{TId}"/>.</summary>
    public interface IState
    {
        void Enter();
        void Tick(float dt);
        void Exit();
    }

    /// <summary>
    /// Plain C# state machine keyed by an enum. Supports a base state plus a stack of overlay states
    /// (Push/Pop) where the base state stays entered but stops ticking. States without a registered
    /// <see cref="IState"/> are valid (pure id transitions). An optional allow-list restricts ChangeState/Push.
    /// </summary>
    public class StateMachine<TId> where TId : struct, Enum
    {
        private const int OverlayCapacity = 4;

        private readonly Dictionary<TId, IState> _states = new Dictionary<TId, IState>();
        private readonly List<TId> _overlays = new List<TId>(OverlayCapacity);
        private readonly HashSet<(TId, TId)> _allowed = new HashSet<(TId, TId)>();
        private readonly EqualityComparer<TId> _comparer = EqualityComparer<TId>.Default;
        private bool _started;

        /// <summary>Base (non-overlay) state.</summary>
        public TId Current { get; private set; }
        /// <summary>Topmost overlay, or the base state when no overlay is active.</summary>
        public TId Top => _overlays.Count > 0 ? _overlays[_overlays.Count - 1] : Current;
        public int OverlayDepth => _overlays.Count;
        /// <summary>True once any state has been entered.</summary>
        public bool IsStarted => _started;

        /// <summary>Raised after every change: (from, to). Fires for ChangeState, Push and Pop.</summary>
        public event Action<TId, TId> StateChanged;

        public void AddState(TId id, IState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            _states[id] = state;
        }

        /// <summary>Whitelists a transition. Once any transition is added, undeclared transitions are rejected.</summary>
        public void AllowTransition(TId from, TId to) => _allowed.Add((from, to));

        public bool CanTransition(TId from, TId to) => _allowed.Count == 0 || _allowed.Contains((from, to));

        /// <summary>Replaces the base state. Active overlays are popped first. Returns false if rejected or unchanged.</summary>
        public bool ChangeState(TId id)
        {
            if (_started && _overlays.Count == 0 && _comparer.Equals(Current, id)) return false;
            if (_started && !CanTransition(Current, id)) return false;

            while (_overlays.Count > 0) Pop();

            TId from = Current;
            if (_started && _states.TryGetValue(from, out IState oldState)) oldState.Exit();
            Current = id;
            _started = true;
            if (_states.TryGetValue(id, out IState newState)) newState.Enter();
            OnTransitioned(from, id);
            return true;
        }

        /// <summary>Pushes an overlay state (e.g. Paused). The state below stays entered but stops ticking.</summary>
        public bool Push(TId id)
        {
            TId from = Top;
            if (!CanTransition(from, id)) return false;
            _overlays.Add(id);
            if (_states.TryGetValue(id, out IState state)) state.Enter();
            OnTransitioned(from, id);
            return true;
        }

        /// <summary>Removes the topmost overlay. Returns false when no overlay is active.</summary>
        public bool Pop()
        {
            int last = _overlays.Count - 1;
            if (last < 0) return false;
            TId popped = _overlays[last];
            _overlays.RemoveAt(last);
            if (_states.TryGetValue(popped, out IState state)) state.Exit();
            OnTransitioned(popped, Top);
            return true;
        }

        /// <summary>Ticks only the topmost state.</summary>
        public void Tick(float dt)
        {
            if (!_started) return;
            if (_states.TryGetValue(Top, out IState state)) state.Tick(dt);
        }

        protected virtual void OnTransitioned(TId from, TId to) => StateChanged?.Invoke(from, to);
    }

    /// <summary>Game flow state machine. Every change is mirrored on <c>EventBus&lt;GameStateChangedEvent&gt;</c>.</summary>
    public sealed class GameStateMachine : StateMachine<GameStateId>
    {
        protected override void OnTransitioned(GameStateId from, GameStateId to)
        {
            base.OnTransitioned(from, to);
            EventBus<GameStateChangedEvent>.Raise(new GameStateChangedEvent { From = from, To = to });
        }
    }
}
