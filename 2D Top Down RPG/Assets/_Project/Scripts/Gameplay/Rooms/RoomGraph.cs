using System.Collections.Generic;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>One room slot in a biome graph. Plain data; the concrete prefab is chosen later from <see cref="VariantSeed"/>.</summary>
    public sealed class RoomNode
    {
        public int Id;
        public int Layer;
        public int IndexInLayer;
        public RoomType Type;
        public RewardType Reward;
        /// <summary>Deterministic seed used to pick the RoomDefinition variant for this node.</summary>
        public int VariantSeed;
        public readonly List<int> Exits = new List<int>(RoomGraph.MaxExits);
    }

    /// <summary>
    /// Layered, branching room graph of a single biome (Hades style): layer 0 is Start, last layer is Boss, every node
    /// has 1..3 exits into the next layer. Node ids are assigned layer by layer, so id order is topological order.
    /// </summary>
    public sealed class RoomGraph
    {
        public const int MaxExits = 3;
        public const int DefaultMaxShops = 1;
        public const int DefaultMaxFountains = 1;
        public const int DefaultMaxTreasure = 2;
        public const int DefaultEliteMinLayer = 3;

        private readonly List<RoomNode> _nodes = new List<RoomNode>(32);

        public IReadOnlyList<RoomNode> Nodes => _nodes;
        public int LayerCount { get; set; }
        public int StartId { get; set; }
        public int BossId { get; set; }
        public int MaxTreasure { get; set; } = DefaultMaxTreasure;
        public int EliteMinLayer { get; set; } = DefaultEliteMinLayer;

        public RoomNode Start => _nodes[StartId];
        public RoomNode Boss => _nodes[BossId];

        public RoomNode Add(RoomNode node)
        {
            node.Id = _nodes.Count;
            _nodes.Add(node);
            return node;
        }

        public RoomNode Get(int id) => _nodes[id];

        public bool TryGet(int id, out RoomNode node)
        {
            if (id >= 0 && id < _nodes.Count) { node = _nodes[id]; return true; }
            node = null;
            return false;
        }

        public int Count(RoomType type)
        {
            int n = 0;
            for (int i = 0; i < _nodes.Count; i++) if (_nodes[i].Type == type) n++;
            return n;
        }

        /// <summary>Convenience overload of <see cref="Validate(out string)"/>.</summary>
        public bool Validate() => Validate(out _);

        /// <summary>
        /// Checks structural rules: Start/Boss placement, 1..3 exits into the next layer, every node reachable from Start
        /// and able to reach Boss, and the type-count limits (Shop/Fountain max 1, Treasure max 2, Elite depth >= 3).
        /// </summary>
        public bool Validate(out string error)
        {
            error = null;
            int n = _nodes.Count;
            if (n < 2) { error = "graph has fewer than 2 nodes"; return false; }
            if (StartId != 0 || BossId != n - 1) { error = "start must be id 0 and boss the last id"; return false; }
            if (_nodes[StartId].Type != RoomType.Start || _nodes[StartId].Layer != 0) { error = "start node invalid"; return false; }
            if (_nodes[BossId].Type != RoomType.Boss || _nodes[BossId].Layer != LayerCount) { error = "boss node invalid"; return false; }

            for (int i = 0; i < n; i++)
            {
                RoomNode node = _nodes[i];
                if (node.Id != i) { error = $"node {i} has wrong id {node.Id}"; return false; }
                if (i != StartId && node.Type == RoomType.Start) { error = $"node {i} is a second Start"; return false; }
                if (i != BossId && node.Type == RoomType.Boss) { error = $"node {i} is a second Boss"; return false; }
                if (i == BossId)
                {
                    if (node.Exits.Count != 0) { error = "boss has exits"; return false; }
                    continue;
                }
                if (node.Exits.Count < 1 || node.Exits.Count > MaxExits) { error = $"node {i} has {node.Exits.Count} exits"; return false; }
                for (int e = 0; e < node.Exits.Count; e++)
                {
                    if (!TryGet(node.Exits[e], out RoomNode to) || to.Layer != node.Layer + 1) { error = $"node {i} has an invalid exit"; return false; }
                    for (int k = 0; k < e; k++) if (node.Exits[k] == node.Exits[e]) { error = $"node {i} has a duplicate exit"; return false; }
                }
                if (node.Type == RoomType.Elite && node.Layer < EliteMinLayer) { error = $"elite at layer {node.Layer}"; return false; }
            }

            // Reachability: ids are topologically ordered, so one forward and one backward sweep is enough.
            var fromStart = new bool[n];
            var toBoss = new bool[n];
            fromStart[StartId] = true;
            for (int i = 0; i < n; i++)
            {
                if (!fromStart[i]) continue;
                List<int> ex = _nodes[i].Exits;
                for (int e = 0; e < ex.Count; e++) fromStart[ex[e]] = true;
            }
            toBoss[BossId] = true;
            for (int i = n - 1; i >= 0; i--)
            {
                List<int> ex = _nodes[i].Exits;
                for (int e = 0; e < ex.Count; e++) if (toBoss[ex[e]]) { toBoss[i] = true; break; }
            }
            for (int i = 0; i < n; i++)
            {
                if (!fromStart[i]) { error = $"node {i} unreachable from start"; return false; }
                if (!toBoss[i]) { error = $"node {i} cannot reach boss"; return false; }
            }

            if (Count(RoomType.Shop) > DefaultMaxShops) { error = "too many shops"; return false; }
            if (Count(RoomType.Fountain) > DefaultMaxFountains) { error = "too many fountains"; return false; }
            if (Count(RoomType.Treasure) > MaxTreasure) { error = "too many treasure rooms"; return false; }
            return true;
        }
    }
}
