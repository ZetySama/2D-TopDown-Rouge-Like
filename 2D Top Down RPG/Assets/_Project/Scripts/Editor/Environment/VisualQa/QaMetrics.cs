using System;
using System.Collections.Generic;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools.VisualQa
{
    /// <summary>Pure geometric/statistical helpers of the visual QA pipeline (no scene access, unit-tested).</summary>
    public static class QaMetrics
    {
        /// <summary>Minimum HSV saturation for a colour to count as having a hue at all.</summary>
        private const float MinWarmSaturation = 0.15f;

        /// <summary>Longest straight horizontal or vertical run of the same id (&gt;= 0). Returns 0 and tileId -1 if none.</summary>
        public static int LongestIdenticalRun(int[,] cells, out int tileId)
        {
            tileId = -1;
            if (cells == null) return 0;
            int w = cells.GetLength(0), h = cells.GetLength(1);
            int best = 0;
            for (int y = 0; y < h; y++)
            {
                int run = 0, prev = -1;
                for (int x = 0; x < w; x++)
                {
                    int id = cells[x, y];
                    run = (id >= 0 && id == prev) ? run + 1 : (id >= 0 ? 1 : 0);
                    prev = id;
                    if (run > best) { best = run; tileId = id; }
                }
            }
            for (int x = 0; x < w; x++)
            {
                int run = 0, prev = -1;
                for (int y = 0; y < h; y++)
                {
                    int id = cells[x, y];
                    run = (id >= 0 && id == prev) ? run + 1 : (id >= 0 ? 1 : 0);
                    prev = id;
                    if (run > best) { best = run; tileId = id; }
                }
            }
            return best;
        }

        /// <summary>Largest-area axis-aligned rectangle of true cells (histogram + stack, O(w*h)). Array coords.</summary>
        public static RectInt LargestFreeRect(bool[,] free)
        {
            if (free == null) return new RectInt(0, 0, 0, 0);
            int w = free.GetLength(0), h = free.GetLength(1);
            if (w == 0 || h == 0) return new RectInt(0, 0, 0, 0);

            var heights = new int[w];
            var stack = new int[w + 1];
            int bestArea = 0, bx = 0, by = 0, bw = 0, bh = 0;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++) heights[x] = free[x, y] ? heights[x] + 1 : 0;

                int sp = 0;
                for (int x = 0; x <= w; x++)
                {
                    int cur = x == w ? 0 : heights[x];
                    while (sp > 0 && heights[stack[sp - 1]] >= cur)
                    {
                        int height = heights[stack[--sp]];
                        int left = sp == 0 ? 0 : stack[sp - 1] + 1;
                        int width = x - left;
                        int area = height * width;
                        if (area > bestArea)
                        {
                            bestArea = area; bx = left; bw = width; bh = height; by = y - height + 1;
                        }
                    }
                    stack[sp++] = x;
                }
            }
            return bestArea == 0 ? new RectInt(0, 0, 0, 0) : new RectInt(bx, by, bw, bh);
        }

        /// <summary>Coefficient of variation (stddev/mean) of nearest-neighbour distances; 0 for fewer than 3 points.</summary>
        public static float NearestNeighbourCv(IReadOnlyList<Vector2> points)
        {
            if (points == null || points.Count < 3) return 0f;
            int n = points.Count;
            var dists = new double[n];
            double sum = 0;
            for (int i = 0; i < n; i++)
            {
                float min = float.MaxValue;
                for (int j = 0; j < n; j++)
                {
                    if (i == j) continue;
                    float d = Vector2.Distance(points[i], points[j]);
                    if (d < min) min = d;
                }
                dists[i] = min;
                sum += min;
            }
            double mean = sum / n;
            if (mean <= 0) return 0f;
            double var = 0;
            for (int i = 0; i < n; i++) { double d = dists[i] - mean; var += d * d; }
            return (float)(Math.Sqrt(var / n) / mean);
        }

        /// <summary>(density outside core) / (density inside core). Inside empty: +inf if outside has points, else 0.</summary>
        public static float EdgeToCoreDensity(IReadOnlyList<Vector2> points, RectInt core, RectInt bounds)
        {
            int inside = 0, outside = 0;
            if (points != null)
            {
                for (int i = 0; i < points.Count; i++)
                {
                    Vector2 p = points[i];
                    if (p.x >= core.xMin && p.x < core.xMax && p.y >= core.yMin && p.y < core.yMax) inside++;
                    else outside++;
                }
            }
            if (inside == 0) return outside > 0 ? float.PositiveInfinity : 0f;
            float coreArea = core.width * core.height;
            float outsideArea = bounds.width * bounds.height - coreArea;
            if (coreArea <= 0f || outsideArea <= 0f) return 0f;
            float insideDensity = inside / coreArea;
            float outsideDensity = outside / outsideArea;
            return outsideDensity / insideDensity;
        }

        /// <summary>4-neighbour flood fill. A target is reached if it or any 4-neighbour of it is reached.</summary>
        public static bool[] Reachable(bool[,] walkable, Vector2Int start, IReadOnlyList<Vector2Int> targets)
        {
            int count = targets == null ? 0 : targets.Count;
            var result = new bool[count];
            if (walkable == null) return result;
            int w = walkable.GetLength(0), h = walkable.GetLength(1);
            if (start.x < 0 || start.y < 0 || start.x >= w || start.y >= h) return result;

            var visited = new bool[w, h];
            var queue = new Queue<Vector2Int>();
            if (walkable[start.x, start.y])
            {
                visited[start.x, start.y] = true;
                queue.Enqueue(start);
            }
            while (queue.Count > 0)
            {
                Vector2Int c = queue.Dequeue();
                TryVisit(c.x + 1, c.y);
                TryVisit(c.x - 1, c.y);
                TryVisit(c.x, c.y + 1);
                TryVisit(c.x, c.y - 1);
            }

            for (int i = 0; i < count; i++)
            {
                Vector2Int t = targets[i];
                result[i] = Visited(t.x, t.y) || Visited(t.x + 1, t.y) || Visited(t.x - 1, t.y)
                            || Visited(t.x, t.y + 1) || Visited(t.x, t.y - 1);
            }
            return result;

            void TryVisit(int x, int y)
            {
                if (x < 0 || y < 0 || x >= w || y >= h || visited[x, y] || !walkable[x, y]) return;
                visited[x, y] = true;
                queue.Enqueue(new Vector2Int(x, y));
            }

            bool Visited(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && visited[x, y];
        }

        /// <summary>True if the colour's HSV hue lies in [hueMin, hueMax] and saturation exceeds 0.15.</summary>
        public static bool IsWarm(Color c, float hueMin, float hueMax)
        {
            Color.RGBToHSV(c, out float hue, out float sat, out _);
            return sat > MinWarmSaturation && hue >= hueMin && hue <= hueMax;
        }
    }
}
