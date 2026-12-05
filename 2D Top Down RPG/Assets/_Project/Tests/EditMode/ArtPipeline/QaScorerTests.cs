using System.Linq;
using EmberWick.Roguelite.EditorTools.VisualQa;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests.EditorTools
{
    public class QaScorerTests
    {
        private const int W = 20, H = 14;

        private static readonly Color Warm = new Color(1f, 0.6f, 0.2f);

        private static QaRoomData CleanRoom()
        {
            var room = new QaRoomData { RoomName = "Clean", Bounds = new RectInt(0, 0, W, H), Spawn = new Vector2Int(10, 7) };
            room.Free = new bool[W, H];
            room.Walkable = new bool[W, H];
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    room.Walkable[x, y] = true;
                    room.Free[x, y] = x >= 1 && x < W - 1 && y >= 1 && y < H - 1;
                }
            room.Exits.Add(new Vector2Int(0, 7));

            var ground = new QaTileLayer { Name = "Ground", SortingLayer = "Ground", IsFill = true, Cells = new int[W, H] };
            var edges = new QaTileLayer { Name = "Edges", SortingLayer = "Ground", Cells = new int[W, H] };
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) edges.Cells[x, y] = (x + y) % 3;
            room.Layers.Add(ground);
            room.Layers.Add(edges);

            // Irregular points hugging the border, one in the core. CV is about 0.78.
            foreach (var p in new[]
            {
                new Vector2(1.5f, 0.5f), new Vector2(2.5f, 0.5f), new Vector2(6.5f, 0.5f), new Vector2(7.5f, 0.5f),
                new Vector2(13.5f, 0.5f), new Vector2(3.5f, 13.5f), new Vector2(4.5f, 13.5f), new Vector2(10.5f, 13.5f),
                new Vector2(17.5f, 13.5f), new Vector2(0.5f, 6.5f), new Vector2(10f, 7f)
            }) room.DecorPoints.Add(p);

            room.ObjectNames.Add("CampFire_01");
            room.Lights.Add(new QaLight { IsGlobal = true, Intensity = 0.8f, Color = Color.white });
            room.Lights.Add(new QaLight { Position = new Vector2(3, 3), Color = Warm, Intensity = 1f });
            room.Lights.Add(new QaLight { Position = new Vector2(15, 9), Color = Warm, Intensity = 1f });
            return room;
        }

        private static QaFinding? Find(QaRoomReport r, string rule)
        {
            foreach (var f in r.Findings) if (f.Rule == rule) return f;
            return null;
        }

        [Test] public void CleanRoom_Scores100_AndPasses()
        {
            var report = QaScorer.Score(CleanRoom(), new ArtRules());
            var bad = report.Findings.Where(f => f.Severity != QaSeverity.Info).Select(f => f.Rule + ": " + f.Message);
            Assert.AreEqual(100, report.Score, string.Join("\n", bad));
            Assert.IsTrue(report.Passed);
        }

        [Test] public void SmallCore_Fails()
        {
            var room = CleanRoom();
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) room.Free[x, y] = x >= 5 && x < 10 && y >= 5 && y < 10;
            var f = Find(QaScorer.Score(room, new ArtRules()), "composition.combat_core");
            Assert.IsNotNull(f);
            Assert.AreEqual(QaSeverity.Fail, f.Value.Severity);
        }

        [Test] public void SwappedOrientationCore_Passes()
        {
            var room = CleanRoom();
            // 7 wide x 10 tall with minimum 10 x 7.
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) room.Free[x, y] = x >= 2 && x < 9 && y >= 2 && y < 12;
            Assert.IsNull(Find(QaScorer.Score(room, new ArtRules()), "composition.combat_core"));
        }

        [Test] public void IdenticalRun_WarnsOnNonFillOnly()
        {
            var room = CleanRoom();
            for (int x = 0; x < 8; x++) room.Layers[1].Cells[x, 0] = 1;
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) room.Layers[0].Cells[x, y] = 0; // fill: ignored
            var r = QaScorer.Score(room, new ArtRules());
            var runs = r.Findings.Where(f => f.Rule == "composition.identical_run").ToList();
            Assert.AreEqual(1, runs.Count);
            Assert.AreEqual(QaSeverity.Warning, runs[0].Severity);
            StringAssert.Contains("Edges", runs[0].Message);
        }

        [Test] public void DensityGradient_Warns_WhenCoreIsBusier()
        {
            var room = CleanRoom();
            room.DecorPoints.Clear();
            for (int i = 0; i < 4; i++) room.DecorPoints.Add(new Vector2(5 + i, 7));
            room.DecorPoints.Add(new Vector2(0.5f, 0.5f));
            var f = Find(QaScorer.Score(room, new ArtRules()), "composition.density_gradient");
            Assert.IsNotNull(f);
            Assert.AreEqual(QaSeverity.Warning, f.Value.Severity);
        }

        [Test] public void Scatter_Grid_Warns()
        {
            var room = CleanRoom();
            room.DecorPoints.Clear();
            for (int x = 0; x < 3; x++) for (int y = 0; y < 3; y++) room.DecorPoints.Add(new Vector2(x * 2, y * 2));
            Assert.IsNotNull(Find(QaScorer.Score(room, new ArtRules()), "composition.scatter_grid"));
        }

        [Test] public void Scatter_Noise_Warns_WithLowCeiling()
        {
            var room = CleanRoom();
            var rules = new ArtRules();
            rules.composition.maxScatterCv = 0.1f;
            Assert.IsNotNull(Find(QaScorer.Score(room, rules), "composition.scatter_noise"));
        }

        [Test] public void Scatter_FewPoints_Ignored()
        {
            var room = CleanRoom();
            room.DecorPoints.RemoveRange(7, room.DecorPoints.Count - 7);
            var r = QaScorer.Score(room, new ArtRules());
            Assert.IsNull(Find(r, "composition.scatter_grid"));
            Assert.IsNull(Find(r, "composition.scatter_noise"));
        }

        [Test] public void Focal_Missing_Fails()
        {
            var room = CleanRoom();
            room.ObjectNames.Clear();
            room.ObjectNames.Add("campfire_lowercase");
            var f = Find(QaScorer.Score(room, new ArtRules()), "composition.focal");
            Assert.IsNotNull(f);
            Assert.AreEqual(QaSeverity.Fail, f.Value.Severity);
        }

        [Test] public void Exit_Unreachable_Fails_PerExit()
        {
            var room = CleanRoom();
            for (int y = 0; y < H; y++) room.Walkable[5, y] = false;
            room.Exits.Add(new Vector2Int(1, 3));
            var r = QaScorer.Score(room, new ArtRules());
            Assert.AreEqual(2, r.Findings.Count(f => f.Rule == "layout.exits_reachable" && f.Severity == QaSeverity.Fail));
            Assert.IsFalse(r.Passed);
        }

        [Test] public void Exit_Rule_Disabled_NoFinding()
        {
            var room = CleanRoom();
            for (int y = 0; y < H; y++) room.Walkable[5, y] = false;
            var rules = new ArtRules();
            rules.composition.exitsMustBeReachable = false;
            Assert.IsNull(Find(QaScorer.Score(room, rules), "layout.exits_reachable"));
        }

        [Test] public void Lighting_GlobalOutOfRange_Warns_AndNoGlobal_IsInfo()
        {
            var room = CleanRoom();
            room.Lights[0].Intensity = 1.5f;
            var f = Find(QaScorer.Score(room, new ArtRules()), "lighting.global");
            Assert.AreEqual(QaSeverity.Warning, f.Value.Severity);

            room.Lights.RemoveAt(0);
            f = Find(QaScorer.Score(room, new ArtRules()), "lighting.global");
            Assert.AreEqual(QaSeverity.Info, f.Value.Severity);
        }

        [Test] public void Lighting_PointCount_And_Warm()
        {
            var room = CleanRoom();
            room.Lights.RemoveAt(2);
            var r = QaScorer.Score(room, new ArtRules());
            Assert.AreEqual(QaSeverity.Warning, Find(r, "lighting.point_count").Value.Severity);
            Assert.AreEqual(QaSeverity.Warning, Find(r, "lighting.warm").Value.Severity);
        }

        [Test] public void Catalog_Uncataloged_Warns_WithCount()
        {
            var room = CleanRoom();
            room.UncatalogedSprites.Add("a#0,0,16,16");
            room.UncatalogedSprites.Add("b#0,0,16,16");
            var f = Find(QaScorer.Score(room, new ArtRules()), "catalog.uncataloged");
            Assert.AreEqual(QaSeverity.Warning, f.Value.Severity);
            Assert.AreEqual(2f, f.Value.Measured);
        }

        [Test] public void Sorting_TilemapLayer_FailsWhenNotAllowed_IgnoresUnlisted()
        {
            var room = CleanRoom();
            room.Layers[1].SortingLayer = "Entities";
            var rules = new ArtRules();
            rules.sorting.tilemapLayers = new[] { "Edges:Ground|Walls" };
            var r = QaScorer.Score(room, rules);
            Assert.AreEqual(QaSeverity.Fail, Find(r, "sorting.layer").Value.Severity);

            room.Layers[1].SortingLayer = "Walls";
            Assert.IsNull(Find(QaScorer.Score(room, rules), "sorting.layer"));

            rules.sorting.tilemapLayers = new[] { "Other:Ground" };
            room.Layers[1].SortingLayer = "Entities";
            Assert.IsNull(Find(QaScorer.Score(room, rules), "sorting.layer"));
        }

        [Test] public void Sorting_PropViolations_Warn()
        {
            var room = CleanRoom();
            room.PropLayerViolations.Add("Barrel");
            Assert.AreEqual(QaSeverity.Warning, Find(QaScorer.Score(room, new ArtRules()), "sorting.prop_layer").Value.Severity);
        }

        [Test] public void Score_UsesPenaltyWeights_AndClampsAtZero()
        {
            var room = CleanRoom();
            room.ObjectNames.Clear();               // 1 fail
            room.UncatalogedSprites.Add("x");       // 1 warning
            var r = QaScorer.Score(room, new ArtRules());
            Assert.AreEqual(100 - QaScorer.FailPenalty - QaScorer.WarningPenalty, r.Score);

            for (int i = 0; i < 20; i++) room.Exits.Add(new Vector2Int(-5, -5));
            Assert.AreEqual(0, QaScorer.Score(room, new ArtRules()).Score);
        }

        [Test] public void NullLists_AreSkippedWithInfo_NotThrown()
        {
            var room = new QaRoomData { RoomName = "Bare", Bounds = new RectInt(0, 0, 4, 4) };
            room.Free = null; room.Walkable = null; room.Layers = null; room.DecorPoints = null;
            room.ObjectNames = null; room.Lights = null; room.UncatalogedSprites = null; room.PropLayerViolations = null;
            QaRoomReport r = null;
            Assert.DoesNotThrow(() => r = QaScorer.Score(room, new ArtRules()));
            Assert.IsTrue(r.Findings.Any(f => f.Severity == QaSeverity.Info && f.Message.Contains("skipped")));
        }

        [Test] public void ArtRulesLoader_Parse_RoundTrip_NestedAndArrays()
        {
            const string json = "{\"version\":2,\"pixel\":{\"ppu\":32},\"palette\":{\"anchors\":[\"#112233\",\"#445566\"]}," +
                                "\"composition\":{\"maxIdenticalRun\":9,\"focalNamePrefixes\":[\"A_\",\"B_\"]}," +
                                "\"sorting\":{\"tilemapLayers\":[\"Walls:Entities|Walls\"],\"propLayer\":\"Props\"}}";
            var rules = ArtRulesLoader.Parse(json);
            Assert.AreEqual(2, rules.version);
            Assert.AreEqual(32, rules.pixel.ppu);
            CollectionAssert.AreEqual(new[] { "#112233", "#445566" }, rules.palette.anchors);
            Assert.AreEqual(9, rules.composition.maxIdenticalRun);
            CollectionAssert.AreEqual(new[] { "A_", "B_" }, rules.composition.focalNamePrefixes);
            Assert.AreEqual("Walls:Entities|Walls", rules.sorting.tilemapLayers[0]);
            Assert.AreEqual("Props", rules.sorting.propLayer);
        }

        [Test] public void ArtRulesLoader_Parse_BadInput_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => ArtRulesLoader.Parse(null));
            Assert.Throws<System.ArgumentException>(() => ArtRulesLoader.Parse("  "));
            Assert.Throws<System.ArgumentException>(() => ArtRulesLoader.Parse("{not json"));
        }
    }
}
