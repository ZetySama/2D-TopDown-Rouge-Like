using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Builds a layered branching room graph from a seeded <see cref="RunRandom"/>. Pure C#, deterministic: same RNG state
    /// and params give the same graph. Structure: Start layer, middle layers of 1..3 nodes, Boss layer; each node links to
    /// 1..3 nodes of the next layer, so a path to the boss always exists.
    /// </summary>
    public static class RoomGraphGenerator
    {
        private const int MinLayers = 3;
        private const ulong BiomeSalt = 0x9E3779B97F4A7C15UL;
        private const int SeedBits = 32;
        private const float HalfChance = 0.5f;
        private const int RewardChoices = 4;

        /// <summary>RNG used to (re)build the graph of a biome. Independent of the run streams so a loaded run rebuilds the same graph.</summary>
        public static RunRandom CreateRandom(int runSeed, int biomeIndex)
        {
            var rng = new RunRandom();
            ulong seed = ((ulong)(uint)runSeed << SeedBits) ^ ((ulong)(uint)(biomeIndex + 1) * BiomeSalt);
            rng.SeedWide(seed);
            return rng;
        }

        public static RoomGraph Generate(int runSeed, int biomeIndex, RoomGraphParams p)
            => Generate(CreateRandom(runSeed, biomeIndex), p);

        public static RoomGraph Generate(RunRandom rng, RoomGraphParams p)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            p = p ?? RoomGraphParams.CreateDefault();

            int layers = Math.Max(MinLayers, rng.Range(p.MinRooms, Math.Max(p.MinRooms, p.MaxRooms) + 1));
            int maxWidth = Math.Max(1, Math.Min(p.MaxWidth, RoomGraph.MaxExits));
            int[] widths = BuildWidths(rng, p, layers, maxWidth);

            var graph = new RoomGraph
            {
                LayerCount = layers,
                MaxTreasure = p.MaxTreasure,
                EliteMinLayer = p.EliteMinLayer
            };
            var byLayer = new List<RoomNode>[layers + 1];
            for (int l = 0; l <= layers; l++)
            {
                byLayer[l] = new List<RoomNode>(widths[l]);
                for (int i = 0; i < widths[l]; i++)
                {
                    RoomNode node = graph.Add(new RoomNode { Layer = l, IndexInLayer = i, Type = RoomType.Combat });
                    byLayer[l].Add(node);
                }
            }
            graph.StartId = 0;
            graph.BossId = graph.Nodes.Count - 1;
            graph.Start.Type = RoomType.Start;
            graph.Boss.Type = RoomType.Boss;

            for (int l = 0; l < layers; l++) Connect(rng, p, byLayer[l], byLayer[l + 1]);

            AssignTypes(rng, p, graph, byLayer, widths);
            AssignRewards(rng, p, graph);
            for (int i = 0; i < graph.Nodes.Count; i++) graph.Nodes[i].VariantSeed = (int)(rng.NextULong() & 0x7FFFFFFF);
            return graph;
        }

        private static int[] BuildWidths(RunRandom rng, RoomGraphParams p, int layers, int maxWidth)
        {
            var widths = new int[layers + 1];
            widths[0] = 1;
            widths[layers] = 1;
            for (int l = 1; l < layers; l++)
                widths[l] = maxWidth > 1 && rng.Chance(p.BranchChance) ? rng.Range(2, maxWidth + 1) : 1;

            int middle = layers - 1;
            int wanted = maxWidth > 1 ? Math.Min(p.MinWideLayers, middle) : 0;
            var narrow = new List<int>(middle);
            int wide = 0;
            for (int l = 1; l < layers; l++) { if (widths[l] >= 2) wide++; else narrow.Add(l); }
            while (wide < wanted && narrow.Count > 0)
            {
                int pick = rng.Range(0, narrow.Count);
                widths[narrow[pick]] = 2;
                narrow.RemoveAt(pick);
                wide++;
            }
            return widths;
        }

        private static void Connect(RunRandom rng, RoomGraphParams p, List<RoomNode> from, List<RoomNode> to)
        {
            int a = from.Count;
            int b = to.Count;
            var incoming = new int[b];
            var primary = new int[a];
            for (int j = 0; j < a; j++)
            {
                if (a == 1)
                {
                    for (int k = 0; k < b; k++) Link(from[j], to[k], incoming);
                    primary[j] = b / 2;
                    continue;
                }
                int main = (int)Math.Round(j * (b - 1) / (double)(a - 1));
                primary[j] = main;
                Link(from[j], to[main], incoming);
                if (b > 1 && rng.Chance(p.BranchChance))
                {
                    int extra = main + (rng.Chance(HalfChance) ? 1 : -1);
                    if (extra < 0 || extra >= b) extra = main + (main == 0 ? 1 : -1);
                    Link(from[j], to[extra], incoming);
                }
            }
            for (int k = 0; k < b; k++)
            {
                if (incoming[k] > 0) continue;
                int best = 0;
                int bestDist = int.MaxValue;
                for (int j = 0; j < a; j++)
                {
                    int dist = Math.Abs(primary[j] - k);
                    if (dist < bestDist && from[j].Exits.Count < RoomGraph.MaxExits) { bestDist = dist; best = j; }
                }
                Link(from[best], to[k], incoming);
            }
        }

        private static void Link(RoomNode from, RoomNode to, int[] incoming)
        {
            if (from.Exits.Contains(to.Id)) return;
            from.Exits.Add(to.Id);
            incoming[to.IndexInLayer]++;
        }

        private static void AssignTypes(RunRandom rng, RoomGraphParams p, RoomGraph graph, List<RoomNode>[] byLayer, int[] widths)
        {
            int layers = graph.LayerCount;
            var specials = new int[layers + 1];

            int treasure = rng.Range(p.MinTreasure, Math.Max(p.MinTreasure, p.MaxTreasure) + 1);
            for (int i = 0; i < treasure; i++) PlaceSpecial(rng, byLayer, widths, specials, RoomType.Treasure, 2, layers - 1);
            if (rng.Chance(p.ShopChance)) PlaceSpecial(rng, byLayer, widths, specials, RoomType.Shop, 2, layers - 1);
            if (rng.Chance(p.FountainChance)) PlaceSpecial(rng, byLayer, widths, specials, RoomType.Fountain, Math.Max(1, layers / 2), layers - 1);
            for (int i = 0; i < p.MaxEvents; i++)
                if (rng.Chance(p.EventChance)) PlaceSpecial(rng, byLayer, widths, specials, RoomType.Event, 2, layers - 1);

            int elites = 0;
            for (int l = Math.Max(1, p.EliteMinLayer); l < layers && elites < p.MaxElites; l++)
            {
                for (int i = 0; i < byLayer[l].Count && elites < p.MaxElites; i++)
                {
                    RoomNode node = byLayer[l][i];
                    if (node.Type != RoomType.Combat || !rng.Chance(p.EliteChance)) continue;
                    node.Type = RoomType.Elite;
                    elites++;
                }
            }
            if (rng.Chance(p.MiniBossChance))
            {
                var candidates = new List<RoomNode>(8);
                for (int l = Math.Max(1, p.MiniBossMinLayer); l < layers; l++)
                    for (int i = 0; i < byLayer[l].Count; i++)
                        if (byLayer[l][i].Type == RoomType.Combat) candidates.Add(byLayer[l][i]);
                if (candidates.Count > 0) candidates[rng.Range(0, candidates.Count)].Type = RoomType.MiniBoss;
            }
        }

        /// <summary>Turns a random free node of a wide layer into <paramref name="type"/>; every layer keeps at least one combat-type node.</summary>
        private static bool PlaceSpecial(RunRandom rng, List<RoomNode>[] byLayer, int[] widths, int[] specials, RoomType type, int minLayer, int maxLayer)
        {
            var candidates = new List<RoomNode>(16);
            for (int l = minLayer; l <= maxLayer; l++)
            {
                if (widths[l] < 2 || specials[l] >= widths[l] - 1) continue;
                for (int i = 0; i < byLayer[l].Count; i++)
                    if (byLayer[l][i].Type == RoomType.Combat) candidates.Add(byLayer[l][i]);
            }
            if (candidates.Count == 0) return false;
            RoomNode node = candidates[rng.Range(0, candidates.Count)];
            node.Type = type;
            specials[node.Layer]++;
            return true;
        }

        private static void AssignRewards(RunRandom rng, RoomGraphParams p, RoomGraph graph)
        {
            var weights = new float[RewardChoices] { p.CombatBoonWeight, p.CombatGoldWeight, p.CombatHealWeight, p.CombatEmberWeight };
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                RoomNode node = graph.Nodes[i];
                switch (node.Type)
                {
                    case RoomType.Start: node.Reward = RewardType.None; break;
                    case RoomType.Boss: node.Reward = RewardType.BossHeart; break;
                    case RoomType.Elite: node.Reward = RewardType.Boon; break;
                    case RoomType.Event: node.Reward = RewardType.Boon; break;
                    case RoomType.Shop: node.Reward = RewardType.Shop; break;
                    case RoomType.Fountain: node.Reward = RewardType.Heal; break;
                    case RoomType.Treasure:
                        node.Reward = rng.Chance(p.WeaponChanceInTreasure) ? RewardType.Weapon : RewardType.Boon;
                        break;
                    case RoomType.MiniBoss:
                        node.Reward = rng.Chance(p.BossHeartChanceInMiniBoss) ? RewardType.BossHeart : RewardType.Boon;
                        break;
                    default:
                        switch (rng.WeightedIndex(weights))
                        {
                            case 1: node.Reward = RewardType.Gold; break;
                            case 2: node.Reward = RewardType.Heal; break;
                            case 3: node.Reward = RewardType.EmberShards; break;
                            default: node.Reward = RewardType.Boon; break;
                        }
                        break;
                }
            }
        }
    }
}
