using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public class RoomGraphGeneratorTests
    {
        private const int SeedCount = 1000;

        [Test]
        public void Generate_Validates_ForManySeeds()
        {
            for (int seed = 0; seed < SeedCount; seed++)
            {
                RoomGraph graph = RoomGraphGenerator.Generate(seed, 0, RoomGraphParams.CreateDefault());
                Assert.IsTrue(graph.Validate(out string error), $"seed {seed}: {error}");
            }
        }

        [Test]
        public void Generate_RespectsTypeLimits()
        {
            for (int seed = 0; seed < SeedCount; seed++)
            {
                RoomGraph graph = RoomGraphGenerator.Generate(seed, 0, RoomGraphParams.CreateDefault());
                Assert.LessOrEqual(graph.Count(RoomType.Shop), 1, $"seed {seed} shops");
                Assert.LessOrEqual(graph.Count(RoomType.Fountain), 1, $"seed {seed} fountains");
                int treasure = graph.Count(RoomType.Treasure);
                Assert.GreaterOrEqual(treasure, 1, $"seed {seed} treasure min");
                Assert.LessOrEqual(treasure, 2, $"seed {seed} treasure max");
                Assert.LessOrEqual(graph.Count(RoomType.MiniBoss), 1, $"seed {seed} miniboss");
                Assert.AreEqual(1, graph.Count(RoomType.Start));
                Assert.AreEqual(1, graph.Count(RoomType.Boss));
                for (int i = 0; i < graph.Nodes.Count; i++)
                    if (graph.Nodes[i].Type == RoomType.Elite) Assert.GreaterOrEqual(graph.Nodes[i].Layer, 3, $"seed {seed} elite depth");
            }
        }

        [Test]
        public void Generate_RoomsPerPath_WithinParams()
        {
            var p = RoomGraphParams.CreateDefault();
            for (int seed = 0; seed < SeedCount; seed++)
            {
                RoomGraph graph = RoomGraphGenerator.Generate(seed, 0, p);
                Assert.GreaterOrEqual(graph.LayerCount, p.MinRooms);
                Assert.LessOrEqual(graph.LayerCount, p.MaxRooms);
                Assert.AreEqual(graph.LayerCount, graph.Boss.Layer);
            }
        }

        [Test]
        public void Generate_SameSeed_SameGraph()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                RoomGraph a = RoomGraphGenerator.Generate(seed, 1, RoomGraphParams.CreateDefault());
                RoomGraph b = RoomGraphGenerator.Generate(seed, 1, RoomGraphParams.CreateDefault());
                Assert.AreEqual(a.Nodes.Count, b.Nodes.Count);
                for (int i = 0; i < a.Nodes.Count; i++)
                {
                    Assert.AreEqual(a.Nodes[i].Type, b.Nodes[i].Type);
                    Assert.AreEqual(a.Nodes[i].Reward, b.Nodes[i].Reward);
                    Assert.AreEqual(a.Nodes[i].VariantSeed, b.Nodes[i].VariantSeed);
                    CollectionAssert.AreEqual(a.Nodes[i].Exits, b.Nodes[i].Exits);
                }
            }
        }

        [Test]
        public void Generate_DifferentSeeds_ProduceDifferentGraphs()
        {
            int different = 0;
            RoomGraph first = RoomGraphGenerator.Generate(1, 0, RoomGraphParams.CreateDefault());
            for (int seed = 2; seed < 30; seed++)
            {
                RoomGraph other = RoomGraphGenerator.Generate(seed, 0, RoomGraphParams.CreateDefault());
                if (other.Nodes.Count != first.Nodes.Count) different++;
            }
            Assert.Greater(different, 0);
        }

        [Test]
        public void Validate_FailsWhenBossUnreachable()
        {
            RoomGraph graph = RoomGraphGenerator.Generate(7, 0, RoomGraphParams.CreateDefault());
            graph.Start.Exits.Clear();
            Assert.IsFalse(graph.Validate());
        }

        [Test]
        public void Validate_FailsWhenTooManyShops()
        {
            RoomGraph graph = RoomGraphGenerator.Generate(7, 0, RoomGraphParams.CreateDefault());
            int converted = 0;
            for (int i = 1; i < graph.Nodes.Count - 1 && converted < 2; i++)
            {
                if (graph.Nodes[i].Type == RoomType.Shop) { converted++; continue; }
                if (graph.Nodes[i].Type != RoomType.Combat) continue;
                graph.Nodes[i].Type = RoomType.Shop;
                converted++;
            }
            Assert.IsFalse(graph.Validate());
        }

        [Test]
        public void Rewards_AreAssignedByType()
        {
            RoomGraph graph = RoomGraphGenerator.Generate(11, 0, RoomGraphParams.CreateDefault());
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                RoomNode n = graph.Nodes[i];
                if (n.Type == RoomType.Start) Assert.AreEqual(RewardType.None, n.Reward);
                if (n.Type == RoomType.Boss) Assert.AreEqual(RewardType.BossHeart, n.Reward);
                if (n.Type == RoomType.Shop) Assert.AreEqual(RewardType.Shop, n.Reward);
                if (n.Type == RoomType.Fountain) Assert.AreEqual(RewardType.Heal, n.Reward);
            }
        }
    }
}
