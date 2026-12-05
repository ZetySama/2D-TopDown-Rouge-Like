using EmberWick.Roguelite.Core;
using System.Collections.Generic;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Limits how many enemies may be in Telegraph/Attack at once (fairness). Plain C#; register with Services.
    /// Owners are opaque objects (EnemyBrain). Acquire is idempotent per owner.
    /// </summary>
    public sealed class AttackTokenService
    {
        private const int InitialCapacity = 8;
        private readonly List<object> _holders = new List<object>(InitialCapacity);

        public int MaxTokens { get; private set; }
        public int InUse => _holders.Count;

        public AttackTokenService(int maxTokens) { MaxTokens = maxTokens < 0 ? 0 : maxTokens; }

        /// <summary>Changing the limit never revokes tokens already held.</summary>
        public void SetMaxTokens(int maxTokens) => MaxTokens = maxTokens < 0 ? 0 : maxTokens;

        public bool Has(object owner) => IndexOf(owner) >= 0;

        public bool TryAcquire(object owner)
        {
            if (owner == null) return false;
            if (IndexOf(owner) >= 0) return true;
            if (_holders.Count >= MaxTokens) return false;
            _holders.Add(owner);
            return true;
        }

        public void Release(object owner)
        {
            int i = IndexOf(owner);
            if (i < 0) return;
            int last = _holders.Count - 1;
            _holders[i] = _holders[last];
            _holders.RemoveAt(last);
        }

        public void Clear() => _holders.Clear();

        private int IndexOf(object owner)
        {
            for (int i = 0; i < _holders.Count; i++)
                if (ReferenceEquals(_holders[i], owner)) return i;
            return -1;
        }
    }
}
