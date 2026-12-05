using System;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Designer data for one hand-made room prefab: type, biome, selection weight and depth range.</summary>
    [CreateAssetMenu(menuName = "EmberWick/Data/Room")]
    public sealed class RoomDefinition : ConfigBase
    {
        [SerializeField] private string _id;
        [SerializeField] private RoomType _type = RoomType.Combat;
        [SerializeField] private RoomController _prefab;
        [SerializeField] private string _biomeId;
        [SerializeField, Min(0f)] private float _weight = 1f;
        [Tooltip("Graph layer range this room may appear in (inclusive). Max < 0 means no upper limit.")]
        [SerializeField, Min(0)] private int _minDepth;
        [SerializeField] private int _maxDepth = -1;
        [Tooltip("Rewards this room can host. Empty = any.")]
        [SerializeField] private RewardType[] _allowedRewards = Array.Empty<RewardType>();

        public string Id => _id;
        public RoomType Type => _type;
        public RoomController Prefab => _prefab;
        public string BiomeId => _biomeId;
        public float Weight => _weight;
        public int MinDepth => _minDepth;
        public int MaxDepth => _maxDepth;

        public bool AllowsDepth(int depth) => depth >= _minDepth && (_maxDepth < 0 || depth <= _maxDepth);

        public bool AllowsReward(RewardType reward)
        {
            if (_allowedRewards == null || _allowedRewards.Length == 0) return true;
            for (int i = 0; i < _allowedRewards.Length; i++) if (_allowedRewards[i] == reward) return true;
            return false;
        }
    }
}
