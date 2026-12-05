using System;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>RewardType to icon sprite + tint mapping used by doors and reward pickups.</summary>
    [CreateAssetMenu(menuName = "EmberWick/Data/Reward Icon Set")]
    public sealed class RewardIconSet : ConfigBase
    {
        [Serializable]
        private struct Entry
        {
            public RewardType Type;
            public Sprite Icon;
            public Color Tint;
        }

        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();
        [SerializeField] private Color _fallbackTint = Color.white;

        /// <summary>Finds the entry for a reward. Icon may be null (placeholder: tint only).</summary>
        public bool TryGet(RewardType type, out Sprite icon, out Color tint)
        {
            for (int i = 0; i < _entries.Length; i++)
            {
                if (_entries[i].Type != type) continue;
                icon = _entries[i].Icon;
                tint = _entries[i].Tint;
                return true;
            }
            icon = null;
            tint = _fallbackTint;
            return false;
        }
    }
}
