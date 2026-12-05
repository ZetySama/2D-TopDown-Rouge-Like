using System.Collections.Generic;
using EmberWick.Roguelite.EditorTools.VisualQa;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests.EditorTools
{
    public class QaMetricsTests
    {
        private static int[,] Filled(int w, int h, int v)
        {
            var a = new int[w, h];
            for (int x = 0; x < w; x++) for (int y = 0; y < h; y++) a[x, y] = v;
            return a;
        }

        private static bool[,] Grid(params string[] rows)
        {
            // rows[0] is y = 0; '#' = true.
            int h = rows.Length, w = rows[0].Length;
            var g = new bool[w, h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) g[x, y] = rows[y][x] == '#';
            return g;
        }

        [Test] public void Run_Horizontal()
        {
            var c = Filled(6, 3, -1);
            for (int x = 1; x <= 4; x++) c[x, 1] = 7;
            Assert.AreEqual(4, QaMetrics.LongestIdenticalRun(c, out int id));
            Assert.AreEqual(7, id);
        }

        [Test] public void Run_Vertical()
        {
            var c = Filled(3, 6, -1);
            for (int y = 0; y < 5; y++) c[2, y] = 3;
            Assert.AreEqual(5, QaMetrics.LongestIdenticalRun(c, out int id));
            Assert.AreEqual(3, id);
        }

        [Test] public void Run_IgnoresEmptyAndBreaksOnDifferentId()
        {
            var empty = Filled(4, 4, -1);
            Assert.AreEqual(0, QaMetrics.LongestIdenticalRun(empty, out int none));
            Assert.AreEqual(-1, none);
            var c = Filled(5, 1, -1);
            c[0, 0] = 1; c[1, 0] = 1; c[2, 0] = 2; c[3, 0] = 1; c[4, 0] = 1;
            Assert.AreEqual(2, QaMetrics.LongestIdenticalRun(c, out _));
        }

        [Test] public void LargestRect_LShape()
        {
            var g = Grid("###",
                         "###",
                         "#..",
                         "#..");
            // x=0 column is 4 tall (area 4); 3x2 block at top is area 6.
            var r = QaMetrics.LargestFreeRect(g);
            Assert.AreEqual(6, r.width * r.height);
            Assert.AreEqual(new RectInt(0, 0, 3, 2), r);
        }

        [Test] public void LargestRect_Empty_And_Full()
        {
            var r0 = QaMetrics.LargestFreeRect(new bool[4, 4]);
            Assert.AreEqual(0, r0.width * r0.height);
            var full = new bool[5, 3];
            for (int x = 0; x < 5; x++) for (int y = 0; y < 3; y++) full[x, y] = true;
            Assert.AreEqual(new RectInt(0, 0, 5, 3), QaMetrics.LargestFreeRect(full));
        }

        [Test] public void Cv_PerfectGrid_IsZero()
        {
            var pts = new List<Vector2>();
            for (int x = 0; x < 3; x++) for (int y = 0; y < 3; y++) pts.Add(new Vector2(x * 2, y * 2));
            Assert.AreEqual(0f, QaMetrics.NearestNeighbourCv(pts), 1e-4f);
        }

        [Test] public void Cv_Clustered_IsHigherThanGrid()
        {
            var pts = new List<Vector2>
            {
                new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(20, 20), new Vector2(20.5f, 20)
            , new Vector2(10, 0)};
            Assert.Greater(QaMetrics.NearestNeighbourCv(pts), 0.5f);
        }

        [Test] public void Cv_FewPoints_IsZero()
            => Assert.AreEqual(0f, QaMetrics.NearestNeighbourCv(new List<Vector2> { Vector2.zero, Vector2.one }));

        [Test] public void Density_EdgeHeavy_AboveOne()
        {
            var bounds = new RectInt(0, 0, 10, 10);
            var core = new RectInt(3, 3, 4, 4);
            // 8 points in the 84-cell ring, 1 in the 16-cell core: (8/84) / (1/16) ≈ 1.52.
            var pts = new List<Vector2>
            {
                new Vector2(0.5f, 0.5f), new Vector2(9.5f, 9.5f), new Vector2(1.5f, 8.5f), new Vector2(8.5f, 1.5f),
                new Vector2(0.5f, 5.5f), new Vector2(9.5f, 4.5f), new Vector2(5.5f, 0.5f), new Vector2(4.5f, 9.5f),
                new Vector2(4.5f, 4.5f)
            };
            Assert.Greater(QaMetrics.EdgeToCoreDensity(pts, core, bounds), 1f);
        }

        [Test] public void Density_InsideEmpty_Infinity_Or_Zero()
        {
            var bounds = new RectInt(0, 0, 10, 10);
            var core = new RectInt(3, 3, 4, 4);
            Assert.IsTrue(float.IsPositiveInfinity(QaMetrics.EdgeToCoreDensity(new List<Vector2> { Vector2.zero }, core, bounds)));
            Assert.AreEqual(0f, QaMetrics.EdgeToCoreDensity(new List<Vector2>(), core, bounds));
        }

        [Test] public void Reachable_WallBlocks()
        {
            var g = Grid("#.#",
                         "#.#",
                         "#.#");
            var res = QaMetrics.Reachable(g, new Vector2Int(0, 0), new List<Vector2Int> { new Vector2Int(2, 2) });
            Assert.IsFalse(res[0]);
        }

        [Test] public void Reachable_ExitOnWallEdge_ReachedViaNeighbour()
        {
            var g = Grid("####",
                         "####"); // '#' = walkable
            // Exit sits at x = 4, outside the walkable array range but adjacent to (3,0).
            var res = QaMetrics.Reachable(g, new Vector2Int(0, 0), new List<Vector2Int> { new Vector2Int(4, 0), new Vector2Int(0, 2) });
            Assert.IsTrue(res[0]);
            Assert.IsTrue(res[1]);
        }

        [Test] public void Reachable_OutOfRangeStart_AllFalse()
        {
            var g = Grid("...");
            var res = QaMetrics.Reachable(g, new Vector2Int(9, 9), new List<Vector2Int> { new Vector2Int(1, 0) });
            Assert.IsFalse(res[0]);
        }

        [Test] public void IsWarm_Orange_True_Blue_False_Grey_False()
        {
            Assert.IsTrue(QaMetrics.IsWarm(new Color(1f, 0.6f, 0.2f), 0.02f, 0.16f));
            Assert.IsFalse(QaMetrics.IsWarm(new Color(0.2f, 0.4f, 1f), 0.02f, 0.16f));
            Assert.IsFalse(QaMetrics.IsWarm(new Color(0.5f, 0.5f, 0.5f), 0.02f, 0.16f));
        }
    }
}
