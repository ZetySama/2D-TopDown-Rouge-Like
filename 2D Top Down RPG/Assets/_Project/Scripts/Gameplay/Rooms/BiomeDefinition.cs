using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Designer data for a biome (region): room pool, boss room, graph size, lighting preset and music.</summary>
    [CreateAssetMenu(menuName = "EmberWick/Data/Biome")]
    public sealed class BiomeDefinition : ConfigBase
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayNameKey;
        [SerializeField] private List<RoomDefinition> _rooms = new List<RoomDefinition>();
        [SerializeField] private RoomDefinition _bossRoom;
        [Tooltip("Graph shape: rooms per run (min/max 6-8), branching chance, special room limits.")]
        [SerializeField] private RoomGraphParams _graph = new RoomGraphParams();

        [Header("Lighting preset (applied to the global Light2D)")]
        [SerializeField] private Color _globalLightColor = Color.white;
        [SerializeField, Min(0f)] private float _globalLightIntensity = 1f;

        [Header("Music")]
        [SerializeField] private MusicId _music = MusicId.ForestExplore;
        [SerializeField] private MusicId _bossMusic = MusicId.BossGrumhal;

        public string Id => _id;
        public string DisplayNameKey => _displayNameKey;
        public IReadOnlyList<RoomDefinition> Rooms => _rooms;
        public RoomDefinition BossRoom => _bossRoom;
        public RoomGraphParams Graph => _graph;
        public int RoomsPerRunMin => _graph.MinRooms;
        public int RoomsPerRunMax => _graph.MaxRooms;
        public float BranchChance => _graph.BranchChance;
        public Color GlobalLightColor => _globalLightColor;
        public float GlobalLightIntensity => _globalLightIntensity;
        public MusicId Music => _music;
        public MusicId BossMusic => _bossMusic;

        /// <summary>
        /// Picks a room for a graph node, weighted and deterministic for a given <paramref name="variantSeed"/>.
        /// Filters by type, depth, allowed reward and door socket count; relaxes depth, then reward, then socket count
        /// when nothing matches. Returns null only when no room of the type exists.
        /// </summary>
        public RoomDefinition PickRoom(RoomType type, int depth, RewardType reward, int requiredSockets, int variantSeed)
        {
            if (type == RoomType.Boss) return _bossRoom;
            var rng = new RunRandom(variantSeed);
            for (int relax = 0; relax < 4; relax++)
            {
                float total = 0f;
                for (int i = 0; i < _rooms.Count; i++) total += Weigh(_rooms[i], type, depth, reward, requiredSockets, relax);
                if (total <= 0f) continue;
                float roll = rng.NextFloat() * total;
                RoomDefinition last = null;
                for (int i = 0; i < _rooms.Count; i++)
                {
                    float w = Weigh(_rooms[i], type, depth, reward, requiredSockets, relax);
                    if (w <= 0f) continue;
                    last = _rooms[i];
                    if (roll < w) return last;
                    roll -= w;
                }
                return last;
            }
            // Biome has no room of this type yet (e.g. Event, MiniBoss): fall back to a combat room so the run never stalls.
            if (type != RoomType.Combat) return PickRoom(RoomType.Combat, depth, reward, requiredSockets, variantSeed);
            return null;
        }

        // relax 0: everything must match, 1: ignore depth, 2: also ignore reward, 3: also ignore socket count.
        private static float Weigh(RoomDefinition room, RoomType type, int depth, RewardType reward, int requiredSockets, int relax)
        {
            if (room == null || room.Type != type || room.Prefab == null) return 0f;
            if (relax < 1 && !room.AllowsDepth(depth)) return 0f;
            if (relax < 2 && !room.AllowsReward(reward)) return 0f;
            if (relax < 3 && room.Prefab.SocketCount < requiredSockets) return 0f;
            return room.Weight > 0f ? room.Weight : 0f;
        }
    }
}
