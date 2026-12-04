using System;
using System.Collections.Generic;

namespace EmberWick.Roguelite.Core
{
    /// <summary>Marker for EventBus payloads. Events are structs so raising them never allocates.</summary>
    public interface IEvent { }

    /// <summary>
    /// Static, typed, allocation-free event channel. Every Subscribe must be paired with Unsubscribe
    /// (OnEnable/OnDisable). Handlers added or removed during Raise take effect on the next Raise.
    /// </summary>
    public static class EventBus<T> where T : struct, IEvent
    {
        private static readonly List<Action<T>> Handlers = new List<Action<T>>(8);
        private static Action<T>[] _snapshot = new Action<T>[8];
        private static int _raiseDepth;

        static EventBus() { EventBusRegistry.Register(Clear); }

        public static int HandlerCount => Handlers.Count;

        public static void Subscribe(Action<T> handler)
        {
            if (handler == null || Handlers.Contains(handler)) return;
            Handlers.Add(handler);
        }

        public static void Unsubscribe(Action<T> handler)
        {
            if (handler == null) return;
            Handlers.Remove(handler);
        }

        public static void Raise(in T evt)
        {
            int count = Handlers.Count;
            if (count == 0) return;
            // Nested raises of the same type get their own copy to stay re-entrant.
            Action<T>[] buffer = _raiseDepth == 0 ? EnsureSnapshot(count) : new Action<T>[count];
            Handlers.CopyTo(buffer);
            _raiseDepth++;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    try { buffer[i]?.Invoke(evt); }
                    catch (Exception e) { UnityEngine.Debug.LogException(e); }
                    buffer[i] = null;
                }
            }
            finally { _raiseDepth--; }
        }

        /// <summary>Removes every handler. Only Boot and tests call this.</summary>
        public static void Clear() => Handlers.Clear();

        private static Action<T>[] EnsureSnapshot(int count)
        {
            if (_snapshot.Length < count) _snapshot = new Action<T>[Math.Max(count, _snapshot.Length * 2)];
            return _snapshot;
        }
    }

    /// <summary>Registry of bus clear actions so Boot can reset every channel that was used.</summary>
    public static class EventBusRegistry
    {
        private static readonly List<Action> Clearers = new List<Action>();
        public static void Register(Action clear) { if (!Clearers.Contains(clear)) Clearers.Add(clear); }
        public static void ClearAll() { for (int i = 0; i < Clearers.Count; i++) Clearers[i](); }
    }
}
