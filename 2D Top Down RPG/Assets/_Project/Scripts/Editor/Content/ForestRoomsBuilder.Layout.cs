using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Gameplay;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    internal enum DoorSide { North, East, West }

    internal enum ClusterTheme { Forest, Rocks, Camp, Grave, Wood, Ruin }

    /// <summary>Boolean grid over a cell rectangle; reads outside the rectangle return false.</summary>
    internal sealed class CellMap
    {
        public readonly int MinX, MinY, Width, Height;
        private readonly bool[] _d;

        public CellMap(int minX, int minY, int w, int h)
        {
            MinX = minX; MinY = minY; Width = w; Height = h;
            _d = new bool[w * h];
        }

        public bool In(int x, int y) => x >= MinX && y >= MinY && x < MinX + Width && y < MinY + Height;
        public bool Get(int x, int y) => In(x, y) && _d[(y - MinY) * Width + (x - MinX)];
        public void Set(int x, int y, bool v) { if (In(x, y)) _d[(y - MinY) * Width + (x - MinX)] = v; }
    }

    /// <summary>Opening in the tree line. Along = first of the three columns (north) or rows (east/west).</summary>
    internal struct DoorSpec
    {
        public DoorSide Side;
        public int Along;
        public DoorSpec(DoorSide side, int along) { Side = side; Along = along; }
    }

    internal struct DoorInfo
    {
        public DoorSide Side;
        public Vector2 Socket;  // centre of the opening mouth (barrier foot)
        public Vector2 Front;   // floor cell centre just in front of the mouth
        public Vector2 Inward;  // unit vector pointing into the room
    }

    internal struct PropPlacement
    {
        public PropKind Kind;
        public Vector2 Pos;
        public bool Flip;
        public Color Tone;   // multiplied into the sprite colour (plateau darkening, +-5% variation); white when unset
        public PropPlacement(PropKind kind, float x, float y, bool flip = false) : this(kind, x, y, flip, Color.white) { }
        public PropPlacement(PropKind kind, float x, float y, bool flip, Color tone) { Kind = kind; Pos = new Vector2(x, y); Flip = flip; Tone = tone; }
    }

    /// <summary>Path polyline: starts at a door front (Door >= 0) or at Via[0]; ends at End.</summary>
    internal sealed class PathSpec
    {
        public int Door;
        public Vector2[] Via;
        public Vector2 End;
        public PathSpec(int door, Vector2 end, params Vector2[] via) { Door = door; End = end; Via = via; }
    }

    internal struct WaveGroup
    {
        public string Id;
        public int Count;
        public bool Elite;
        public WaveGroup(string id, int count, bool elite = false) { Id = id; Count = count; Elite = elite; }
    }

    internal struct LightSpec
    {
        public Vector2 Pos;
        public Color Color;
        public float Radius;
        public float Intensity;
        public bool Flicker;
        public LightSpec(float x, float y, Color color, float radius, float intensity, bool flicker = true)
        {
            Pos = new Vector2(x, y); Color = color; Radius = radius; Intensity = intensity; Flicker = flicker;
        }
    }

    internal struct MarkerSpec
    {
        public string Name;
        public Vector2 Pos;
        public MarkerSpec(string name, float x, float y) { Name = name; Pos = new Vector2(x, y); }
    }

    /// <summary>
    /// Hand-authored description of one forest room. Cell (0,0) is the room centre: the north opening covers columns -1..1 and the
    /// east/west openings rows -1..1. <see cref="ForestRoomsBuilder"/> turns the spec into a plan and a prefab.
    /// </summary>
    internal sealed class RoomSpec
    {
        public string Name;
        public RoomType Type;
        public int MinX, MaxX, MinY, MaxY;
        public Func<int, int, bool> Shape;
        public RectInt[] Holes = new RectInt[0];          // raised blocks (cliff plateaus) cut out of the floor
        public DoorSpec[] Doors;
        public Vector2Int PlayerSpawn;
        public Vector2Int Reward;
        public Vector4 Lake;                               // cx, cy, rx, ry (world units); rx <= 0 means no lake
        public RectInt[] Pools = new RectInt[0];
        public RectInt[] Fords = new RectInt[0];           // shallow crossings: water look, walkable, stepping stones
        public RectInt[] Stone = new RectInt[0];           // ruin paving
        public Vector3[] StoneDisks = new Vector3[0];      // x, y, radius
        public RectInt[] Carpets = new RectInt[0];
        public Vector3[] Plazas = new Vector3[0];          // dirt disks: x, y, radius
        public PathSpec[] Paths = new PathSpec[0];
        public Vector3[] ObstacleClusters = new Vector3[0]; // x, y, tree count
        public PropPlacement[] Extras = new PropPlacement[0];
        public LightSpec[] Lights = new LightSpec[0];
        public MarkerSpec[] Markers = new MarkerSpec[0];
        public ClusterTheme[] Themes = { ClusterTheme.Forest, ClusterTheme.Rocks };
        public int Clusters = 7;
        public int PlateauTrees = 50;
        public float Roughness = 0.5f;
        public float DecorChance = 0.09f;
        public Vector2Int ArenaHalf = new Vector2Int(6, 4);
        public Color GroundTint = Color.white;
        public Color WallTint = Color.white;
        public Color PropTint = Color.white;
        public WaveGroup[][] Waves;
        public bool EliteRoom;
        public int MaxAlive = 5;
        public int SpawnCount = 8;
        public int MinDepth;
        public int MaxDepth = -1;
        public float Weight = 1f;
    }

    /// <summary>Computed geometry of a room: grids, doors, spawn points and prop placements.</summary>
    internal sealed class RoomPlan
    {
        public RoomSpec Spec;
        public CellMap Floor, Water, Ford, Gap, Path, Stone, Carpet, Reserved, Occupied;
        public int FillMinX, FillMaxX, FillMinY, FillMaxY;
        public readonly List<DoorInfo> Doors = new List<DoorInfo>();
        public readonly List<Vector2> EnemySpawns = new List<Vector2>();
        public readonly List<PropPlacement> Props = new List<PropPlacement>();
        public readonly List<Vector3Int> Decor = new List<Vector3Int>();
        public readonly Dictionary<Vector2Int, int> GapDepth = new Dictionary<Vector2Int, int>(); // gap cell -> 1..Thickness from the mouth
        public int[] FloorDist; // chebyshev distance of every fill cell to the floor (0 on floor), capped
        public int[] SolidDist; // chebyshev distance of every fill cell to a non-walkable cell, capped
        public bool Failed;

        public bool Walk(int x, int y) => Floor.Get(x, y) && !Water.Get(x, y);
        public int Index(int x, int y) => (y - FillMinY) * (FillMaxX - FillMinX + 1) + (x - FillMinX);
        public bool InFill(int x, int y) => x >= FillMinX && x <= FillMaxX && y >= FillMinY && y <= FillMaxY;
        public int FloorD(int x, int y) => InFill(x, y) ? FloorDist[Index(x, y)] : DistCap;
        public int SolidD(int x, int y) => InFill(x, y) ? SolidDist[Index(x, y)] : 0;

        public const int DistCap = 9;
        public const int Thickness = 3;
        public const int FillMargin = 8;
    }

    public static partial class ForestRoomsBuilder
    {
        private const float FloorCellCenter = 0.5f;
        private const int DoorWidth = 3;

        // ------------------------------------------------------------------ shape helpers

        private static bool Box(int x, int y, int minX, int maxX, int minY, int maxY) => x >= minX && x <= maxX && y >= minY && y <= maxY;

        private static bool Oval(int x, int y, float rx, float ry)
        {
            float ex = x / rx, ey = y / ry;
            return ex * ex + ey * ey <= 1f;
        }

        /// <summary>Rectangle with its four corners cut diagonally by <paramref name="r"/> cells.</summary>
        private static bool RoundBox(int x, int y, int minX, int maxX, int minY, int maxY, int r)
        {
            if (!Box(x, y, minX, maxX, minY, maxY)) return false;
            int dx = Mathf.Min(x - minX, maxX - x), dy = Mathf.Min(y - minY, maxY - y);
            return dx + dy >= r;
        }

        private static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(seed * 83492791);
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        // ------------------------------------------------------------------ plan

        private static RoomPlan MakePlan(RoomSpec s, int seed)
        {
            var rng = new System.Random(seed);
            var p = new RoomPlan { Spec = s };
            int m = RoomPlan.FillMargin;
            p.FillMinX = s.MinX - m; p.FillMaxX = s.MaxX + m; p.FillMinY = s.MinY - m; p.FillMaxY = s.MaxY + m;
            int w = p.FillMaxX - p.FillMinX + 1, h = p.FillMaxY - p.FillMinY + 1;
            p.Floor = NewMap(p, w, h); p.Water = NewMap(p, w, h); p.Ford = NewMap(p, w, h); p.Gap = NewMap(p, w, h);
            p.Path = NewMap(p, w, h); p.Stone = NewMap(p, w, h); p.Carpet = NewMap(p, w, h);
            p.Reserved = NewMap(p, w, h); p.Occupied = NewMap(p, w, h);

            for (int y = s.MinY; y <= s.MaxY; y++)
                for (int x = s.MinX; x <= s.MaxX; x++)
                    if (s.Shape(x, y)) p.Floor.Set(x, y, true);
            Erode(p, s, seed);
            for (int i = 0; i < s.Holes.Length; i++) CutRect(p, s.Holes[i]);
            RemoveSpikes(p);
            FixDiagonals(p);
            RemoveSpikes(p);
            for (int i = 0; i < s.Doors.Length; i++) FlattenDoor(p, s.Doors[i]);
            for (int i = 0; i < s.Doors.Length; i++) AddDoor(p, s.Doors[i]);

            CarveWater(p, s, rng);
            ComputeDistances(p);
            Reserve(p, new Vector2(s.PlayerSpawn.x + FloorCellCenter, s.PlayerSpawn.y + FloorCellCenter), 3f);
            Reserve(p, new Vector2(s.Reward.x + FloorCellCenter, s.Reward.y + FloorCellCenter), 2.5f);
            for (int i = 0; i < p.Doors.Count; i++)
            {
                Reserve(p, p.Doors[i].Front, 3.2f);
                Reserve(p, p.Doors[i].Front + p.Doors[i].Inward * 1.6f, 2f);
            }
            if (!p.Walk(s.PlayerSpawn.x, s.PlayerSpawn.y)) FailPlan(p, "player spawn is not walkable");
            if (!p.Walk(s.Reward.x, s.Reward.y)) FailPlan(p, "reward cell is not walkable");

            RegisterExtras(p, s);
            CarvePaths(p, s, rng);
            FillStone(p, s);
            FillCarpets(p, s);
            if (s.Waves != null) PickEnemySpawns(p, s);
            PlaceClusters(p, s, rng);
            PlaceObstacles(p, s, rng);
            PlacePlateau(p, s, rng);
            for (int i = 0; i < s.Extras.Length; i++) p.Props.Add(s.Extras[i]);
            PlaceDecor(p, s, rng);
            return p;
        }

        private static CellMap NewMap(RoomPlan p, int w, int h) => new CellMap(p.FillMinX, p.FillMinY, w, h);

        private static void FailPlan(RoomPlan p, string message)
        {
            p.Failed = true;
            Fail(p.Spec.Name + ": " + message);
        }

        // ------------------------------------------------------------------ irregular borders and raised blocks

        private static bool NearDoorLine(RoomSpec s, int x, int y)
        {
            const int reach = 5;
            for (int i = 0; i < s.Doors.Length; i++)
            {
                int c = s.Doors[i].Along + 1;
                switch (s.Doors[i].Side)
                {
                    case DoorSide.North: if (Mathf.Abs(x - c) <= reach && y >= s.MaxY - reach) return true; break;
                    case DoorSide.East: if (Mathf.Abs(y - c) <= reach && x >= s.MaxX - reach) return true; break;
                    default: if (Mathf.Abs(y - c) <= reach && x <= s.MinX + reach) return true; break;
                }
            }
            return false;
        }

        private static bool ErodeProtected(RoomSpec s, int x, int y)
        {
            if (Mathf.Abs(x) <= s.ArenaHalf.x + 1 && Mathf.Abs(y) <= s.ArenaHalf.y + 1) return true;
            if (Mathf.Abs(x - s.PlayerSpawn.x) <= 3 && Mathf.Abs(y - s.PlayerSpawn.y) <= 3) return true;
            if (Mathf.Abs(x - s.Reward.x) <= 3 && Mathf.Abs(y - s.Reward.y) <= 3) return true;
            return NearDoorLine(s, x, y);
        }

        private static int OutsideDistance(RoomPlan p, int x, int y, int max)
        {
            for (int r = 1; r <= max; r++)
                for (int oy = -r; oy <= r; oy++)
                    for (int ox = -r; ox <= r; ox++)
                    {
                        if (Mathf.Max(Mathf.Abs(ox), Mathf.Abs(oy)) != r) continue;
                        if (!p.Floor.Get(x + ox, y + oy)) return r;
                    }
            return max + 1;
        }

        /// <summary>Bites into the floor edge (more bites right at the edge) so the border has bays and headlands instead of a ruler line.</summary>
        private static void Erode(RoomPlan p, RoomSpec s, int seed)
        {
            if (s.Roughness <= 0f) return;
            var remove = new List<Vector2Int>();
            for (int y = s.MinY; y <= s.MaxY; y++)
                for (int x = s.MinX; x <= s.MaxX; x++)
                {
                    if (!p.Floor.Get(x, y) || ErodeProtected(s, x, y)) continue;
                    int d = OutsideDistance(p, x, y, 3);
                    if (d > 3) continue;
                    float prob = s.Roughness * (d == 1 ? 0.45f : d == 2 ? 0.2f : 0.07f);
                    if (Hash01(x, y, seed) < prob) remove.Add(new Vector2Int(x, y));
                }
            for (int i = 0; i < remove.Count; i++) p.Floor.Set(remove[i].x, remove[i].y, false);

            // Smooth: fill 1-cell notches, drop 1-cell spikes.
            for (int pass = 0; pass < 2; pass++)
            {
                var fill = new List<Vector2Int>();
                for (int y = s.MinY; y <= s.MaxY; y++)
                    for (int x = s.MinX; x <= s.MaxX; x++)
                        if (!p.Floor.Get(x, y) && s.Shape(x, y) && Neighbours4(p.Floor, x, y) >= 3 ) fill.Add(new Vector2Int(x, y));
                for (int i = 0; i < fill.Count; i++) p.Floor.Set(fill[i].x, fill[i].y, true);
            }
            RemoveSpikes(p);
        }

        private static int Neighbours4(CellMap map, int x, int y)
        {
            return (map.Get(x + 1, y) ? 1 : 0) + (map.Get(x - 1, y) ? 1 : 0) + (map.Get(x, y + 1) ? 1 : 0) + (map.Get(x, y - 1) ? 1 : 0);
        }

        private static void RemoveSpikes(RoomPlan p)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                var remove = new List<Vector2Int>();
                for (int y = p.Spec.MinY; y <= p.Spec.MaxY; y++)
                    for (int x = p.Spec.MinX; x <= p.Spec.MaxX; x++)
                        if (p.Floor.Get(x, y) && Neighbours4(p.Floor, x, y) <= 1) remove.Add(new Vector2Int(x, y));
                for (int i = 0; i < remove.Count; i++) p.Floor.Set(remove[i].x, remove[i].y, false);
            }
        }

        /// <summary>
        /// Floor cells that only touch diagonally (a checkerboard 2x2) make the cliff rule tile pick broken corner pieces: fill the
        /// neighbour with more floor around it so every edge is a clean 4-connected line.
        /// </summary>
        private static void FixDiagonals(RoomPlan p)
        {
            RoomSpec s = p.Spec;
            for (int pass = 0; pass < 3; pass++)
            {
                var fill = new List<Vector2Int>();
                for (int y = s.MinY; y < s.MaxY; y++)
                    for (int x = s.MinX; x < s.MaxX; x++)
                    {
                        bool a = p.Floor.Get(x, y), b = p.Floor.Get(x + 1, y), c = p.Floor.Get(x, y + 1), d = p.Floor.Get(x + 1, y + 1);
                        if (a && d && !b && !c)
                            fill.Add(Neighbours4(p.Floor, x + 1, y) >= Neighbours4(p.Floor, x, y + 1) ? new Vector2Int(x + 1, y) : new Vector2Int(x, y + 1));
                        else if (b && c && !a && !d)
                            fill.Add(Neighbours4(p.Floor, x, y) >= Neighbours4(p.Floor, x + 1, y + 1) ? new Vector2Int(x, y) : new Vector2Int(x + 1, y + 1));
                    }
                if (fill.Count == 0) return;
                for (int i = 0; i < fill.Count; i++) p.Floor.Set(fill[i].x, fill[i].y, true);
            }
        }

        private static void CutRect(RoomPlan p, RectInt r)
        {
            for (int y = r.yMin; y < r.yMax; y++)
                for (int x = r.xMin; x < r.xMax; x++)
                    p.Floor.Set(x, y, false);
        }

        // ------------------------------------------------------------------ openings

        private static int TopOfColumn(RoomPlan p, int x)
        {
            for (int y = p.Spec.MaxY; y >= p.Spec.MinY; y--) if (p.Floor.Get(x, y)) return y;
            return int.MinValue;
        }

        private static int EdgeOfRow(RoomPlan p, int y, bool right)
        {
            if (right) { for (int x = p.Spec.MaxX; x >= p.Spec.MinX; x--) if (p.Floor.Get(x, y)) return x; }
            else { for (int x = p.Spec.MinX; x <= p.Spec.MaxX; x++) if (p.Floor.Get(x, y)) return x; }
            return int.MinValue;
        }

        /// <summary>Makes the three columns/rows of an opening end on the same line so the gap sits on a flat edge.</summary>
        private static void FlattenDoor(RoomPlan p, DoorSpec d)
        {
            int a = d.Along;
            if (d.Side == DoorSide.North)
            {
                int hi = int.MinValue, lo = int.MaxValue;
                for (int k = 0; k < DoorWidth; k++)
                {
                    int t = TopOfColumn(p, a + k);
                    if (t == int.MinValue) continue;
                    hi = Mathf.Max(hi, t); lo = Mathf.Min(lo, t);
                }
                if (hi == int.MinValue) return;
                for (int k = 0; k < DoorWidth; k++)
                    for (int y = lo; y <= hi; y++) p.Floor.Set(a + k, y, true);
            }
            else
            {
                bool east = d.Side == DoorSide.East;
                int target = east ? int.MinValue : int.MaxValue;
                var edges = new int[DoorWidth];
                for (int k = 0; k < DoorWidth; k++)
                {
                    edges[k] = EdgeOfRow(p, a + k, east);
                    if (edges[k] != int.MinValue) target = east ? Mathf.Max(target, edges[k]) : Mathf.Min(target, edges[k]);
                }
                if (target == int.MinValue || target == int.MaxValue) return;
                for (int k = 0; k < DoorWidth; k++)
                {
                    int from = edges[k] == int.MinValue ? (east ? target - 1 : target + 1) : edges[k];
                    int lo = Mathf.Min(from, target), hi = Mathf.Max(from, target);
                    for (int x = lo; x <= hi; x++) p.Floor.Set(x, a + k, true);
                }
            }
        }

        private static void AddDoor(RoomPlan p, DoorSpec d)
        {
            int t = RoomPlan.Thickness;
            var info = new DoorInfo { Side = d.Side };
            int a = d.Along;
            float centre = a + DoorWidth * 0.5f;
            if (d.Side == DoorSide.North)
            {
                int y0 = TopOfColumn(p, a), y1 = TopOfColumn(p, a + 1), y2 = TopOfColumn(p, a + 2);
                if (y0 == int.MinValue || y0 != y1 || y1 != y2) { FailPlan(p, "north opening at column " + a + " is not on a flat edge"); return; }
                for (int dy = 1; dy <= t; dy++)
                    for (int k = 0; k < DoorWidth; k++) { p.Gap.Set(a + k, y0 + dy, true); p.Path.Set(a + k, y0 + dy, true); p.GapDepth[new Vector2Int(a + k, y0 + dy)] = dy; }
                info.Socket = new Vector2(centre, y0 + 1f);
                info.Front = new Vector2(centre, y0 + FloorCellCenter);
                info.Inward = Vector2.down;
            }
            else
            {
                bool east = d.Side == DoorSide.East;
                int x0 = EdgeOfRow(p, a, east), x1 = EdgeOfRow(p, a + 1, east), x2 = EdgeOfRow(p, a + 2, east);
                if (x0 == int.MinValue || x0 != x1 || x1 != x2) { FailPlan(p, d.Side + " opening at row " + a + " is not on a flat edge"); return; }
                for (int dx = 1; dx <= t; dx++)
                {
                    int x = east ? x0 + dx : x0 - dx;
                    for (int k = 0; k < DoorWidth; k++) { p.Gap.Set(x, a + k, true); p.Path.Set(x, a + k, true); p.GapDepth[new Vector2Int(x, a + k)] = dx; }
                }
                info.Socket = new Vector2(east ? x0 + 1f : x0, centre);
                info.Front = new Vector2(x0 + FloorCellCenter, centre);
                info.Inward = east ? Vector2.left : Vector2.right;
            }
            p.Doors.Add(info);
        }

        // ------------------------------------------------------------------ water and distances

        private static void CarveWater(RoomPlan p, RoomSpec s, System.Random rng)
        {
            if (s.Lake.z > 0f)
            {
                float phase = (float)rng.NextDouble() * 6.28f;
                for (int y = s.MinY; y <= s.MaxY; y++)
                    for (int x = s.MinX; x <= s.MaxX; x++)
                    {
                        float dx = x + FloorCellCenter - s.Lake.x, dy = y + FloorCellCenter - s.Lake.y;
                        float ang = Mathf.Atan2(dy / s.Lake.w, dx / s.Lake.z);
                        float k = 1f + 0.10f * Mathf.Sin(3f * ang + phase) + 0.06f * Mathf.Sin(5f * ang + 1.3f);
                        float ex = dx / (s.Lake.z * k), ey = dy / (s.Lake.w * k);
                        if (ex * ex + ey * ey <= 1f && p.Floor.Get(x, y)) p.Water.Set(x, y, true);
                    }
            }
            for (int i = 0; i < s.Pools.Length; i++)
                for (int y = s.Pools[i].yMin; y < s.Pools[i].yMax; y++)
                    for (int x = s.Pools[i].xMin; x < s.Pools[i].xMax; x++)
                        if (p.Floor.Get(x, y)) p.Water.Set(x, y, true);
            for (int i = 0; i < s.Fords.Length; i++)
                for (int y = s.Fords[i].yMin; y < s.Fords[i].yMax; y++)
                    for (int x = s.Fords[i].xMin; x < s.Fords[i].xMax; x++)
                        if (p.Water.Get(x, y)) { p.Water.Set(x, y, false); p.Ford.Set(x, y, true); }
        }

        private static void ComputeDistances(RoomPlan p)
        {
            int w = p.FillMaxX - p.FillMinX + 1, h = p.FillMaxY - p.FillMinY + 1;
            p.FloorDist = new int[w * h];
            p.SolidDist = new int[w * h];
            int cap = RoomPlan.DistCap;
            for (int y = p.FillMinY; y <= p.FillMaxY; y++)
                for (int x = p.FillMinX; x <= p.FillMaxX; x++)
                {
                    int fd = cap, sd = cap;
                    for (int r = 0; r <= cap && (fd == cap || sd == cap); r++)
                    {
                        for (int oy = -r; oy <= r; oy++)
                            for (int ox = -r; ox <= r; ox++)
                            {
                                if (Mathf.Max(Mathf.Abs(ox), Mathf.Abs(oy)) != r) continue;
                                int cx = x + ox, cy = y + oy;
                                if (fd == cap && p.Floor.Get(cx, cy)) fd = r;
                                if (sd == cap && !p.Walk(cx, cy)) sd = r;
                            }
                    }
                    p.FloorDist[p.Index(x, y)] = fd;
                    p.SolidDist[p.Index(x, y)] = sd;
                }
        }

        private static void Reserve(RoomPlan p, Vector2 center, float radius)
        {
            int r = Mathf.CeilToInt(radius);
            for (int y = Mathf.FloorToInt(center.y) - r; y <= Mathf.FloorToInt(center.y) + r; y++)
                for (int x = Mathf.FloorToInt(center.x) - r; x <= Mathf.FloorToInt(center.x) + r; x++)
                    if (Vector2.Distance(new Vector2(x + FloorCellCenter, y + FloorCellCenter), center) <= radius) p.Reserved.Set(x, y, true);
        }

        private static void RegisterExtras(RoomPlan p, RoomSpec s)
        {
            for (int i = 0; i < s.Extras.Length; i++)
            {
                Vector2 pos = s.Extras[i].Pos;
                p.Occupied.Set(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y), true);
                Reserve(p, pos, 1.3f);
            }
        }

        // ------------------------------------------------------------------ paths, paving, carpets

        private static void CarvePaths(RoomPlan p, RoomSpec s, System.Random rng)
        {
            for (int i = 0; i < s.Paths.Length; i++)
            {
                PathSpec ps = s.Paths[i];
                var pts = new List<Vector2>();
                if (ps.Door >= 0)
                {
                    if (ps.Door >= p.Doors.Count) continue;
                    pts.Add(p.Doors[ps.Door].Front);
                }
                pts.AddRange(ps.Via);
                pts.Add(ps.End);
                for (int k = 0; k + 1 < pts.Count; k++) CarveSegment(p, pts[k], pts[k + 1], rng);
            }
            for (int i = 0; i < s.Plazas.Length; i++)
            {
                Vector3 pl = s.Plazas[i];
                int r = Mathf.CeilToInt(pl.z);
                for (int y = Mathf.FloorToInt(pl.y) - r; y <= Mathf.FloorToInt(pl.y) + r; y++)
                    for (int x = Mathf.FloorToInt(pl.x) - r; x <= Mathf.FloorToInt(pl.x) + r; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + FloorCellCenter, y + FloorCellCenter), new Vector2(pl.x, pl.y));
                        float wob = 0.35f * Mathf.Sin(x * 1.7f + y * 2.3f);
                        if (d <= pl.z + wob && p.Walk(x, y) && !p.Ford.Get(x, y)) p.Path.Set(x, y, true);
                    }
            }
            for (int pass = 0; pass < 3; pass++) PrunePath(p);
        }

        private static void CarveSegment(RoomPlan p, Vector2 a, Vector2 b, System.Random rng)
        {
            float dist = Vector2.Distance(a, b);
            if (dist < 0.01f) return;
            Vector2 dir = (b - a) / dist, perp = new Vector2(-dir.y, dir.x);
            float amp = Mathf.Min(1.8f, dist * 0.15f), phase = (float)rng.NextDouble() * 6.28f, freq = 1.5f + (float)rng.NextDouble();
            int steps = Mathf.CeilToInt(dist * 3f);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                Vector2 pt = a + dir * (dist * t) + perp * (Mathf.Sin(t * Mathf.PI * freq * 2f + phase) * amp * Mathf.Sin(t * Mathf.PI));
                float radius = 1.45f + 0.3f * Mathf.Sin(i * 0.35f + phase);
                int r = Mathf.CeilToInt(radius);
                for (int y = Mathf.FloorToInt(pt.y) - r; y <= Mathf.FloorToInt(pt.y) + r; y++)
                    for (int x = Mathf.FloorToInt(pt.x) - r; x <= Mathf.FloorToInt(pt.x) + r; x++)
                        if (Vector2.Distance(new Vector2(x + FloorCellCenter, y + FloorCellCenter), pt) <= radius && p.Walk(x, y) && !p.Ford.Get(x, y)) p.Path.Set(x, y, true);
            }
        }

        private static void PrunePath(RoomPlan p)
        {
            var remove = new List<Vector2Int>();
            for (int y = p.FillMinY; y <= p.FillMaxY; y++)
                for (int x = p.FillMinX; x <= p.FillMaxX; x++)
                {
                    if (!p.Path.Get(x, y) || p.Gap.Get(x, y)) continue;
                    if (Neighbours4(p.Path, x, y) < 2) remove.Add(new Vector2Int(x, y));
                }
            for (int i = 0; i < remove.Count; i++) p.Path.Set(remove[i].x, remove[i].y, false);
        }

        private static void FillStone(RoomPlan p, RoomSpec s)
        {
            for (int i = 0; i < s.Stone.Length; i++)
                for (int y = s.Stone[i].yMin; y < s.Stone[i].yMax; y++)
                    for (int x = s.Stone[i].xMin; x < s.Stone[i].xMax; x++)
                        if (p.Walk(x, y) && !p.Ford.Get(x, y)) { p.Path.Set(x, y, true); }
            for (int i = 0; i < s.StoneDisks.Length; i++)
            {
                Vector3 d = s.StoneDisks[i];
                int r = Mathf.CeilToInt(d.z) + 1;
                for (int y = Mathf.FloorToInt(d.y) - r; y <= Mathf.FloorToInt(d.y) + r; y++)
                    for (int x = Mathf.FloorToInt(d.x) - r; x <= Mathf.FloorToInt(d.x) + r; x++)
                    {
                        float dist = Vector2.Distance(new Vector2(x + FloorCellCenter, y + FloorCellCenter), new Vector2(d.x, d.y));
                        float wob = 0.45f * Mathf.Sin(x * 1.3f + y * 2.1f);
                        if (dist <= d.z + wob && p.Walk(x, y) && !p.Ford.Get(x, y)) { p.Path.Set(x, y, true); }
                    }
            }
            // Drop stone cells with fewer than two stone neighbours so the paving has clean edges.
            for (int pass = 0; pass < 2; pass++)
            {
                var remove = new List<Vector2Int>();
                for (int y = p.FillMinY; y <= p.FillMaxY; y++)
                    for (int x = p.FillMinX; x <= p.FillMaxX; x++)
                        if (p.Stone.Get(x, y) && Neighbours4(p.Stone, x, y) < 2) remove.Add(new Vector2Int(x, y));
                for (int i = 0; i < remove.Count; i++) p.Stone.Set(remove[i].x, remove[i].y, false);
            }
        }

        private static void FillCarpets(RoomPlan p, RoomSpec s)
        {
            for (int i = 0; i < s.Carpets.Length; i++)
                for (int y = s.Carpets[i].yMin; y < s.Carpets[i].yMax; y++)
                    for (int x = s.Carpets[i].xMin; x < s.Carpets[i].xMax; x++)
                        if (p.Walk(x, y)) { p.Carpet.Set(x, y, true); p.Path.Set(x, y, false); p.Stone.Set(x, y, false); }
        }

        // ------------------------------------------------------------------ enemy spawns

        private static void PickEnemySpawns(RoomPlan p, RoomSpec s)
        {
            var player = new Vector2(s.PlayerSpawn.x + FloorCellCenter, s.PlayerSpawn.y + FloorCellCenter);
            for (float minPlayer = 8f; minPlayer >= 4f && p.EnemySpawns.Count < s.SpawnCount; minPlayer -= 1f)
            {
                p.EnemySpawns.Clear();
                var cands = new List<Vector2>();
                for (int y = s.MinY; y <= s.MaxY; y++)
                    for (int x = s.MinX; x <= s.MaxX; x++)
                    {
                        if (!p.Walk(x, y) || p.SolidD(x, y) < 3 || NearOccupied(p, x, y)) continue;
                        var c = new Vector2(x + FloorCellCenter, y + FloorCellCenter);
                        if (Vector2.Distance(c, player) < minPlayer) continue;
                        bool nearDoor = false;
                        for (int i = 0; i < p.Doors.Count; i++) if (Vector2.Distance(c, p.Doors[i].Front) < 4f) nearDoor = true;
                        if (!nearDoor) cands.Add(c);
                    }
                // Farthest-point sampling: deterministic and well spread.
                while (p.EnemySpawns.Count < s.SpawnCount && cands.Count > 0)
                {
                    int best = -1; float bestScore = -1f;
                    for (int i = 0; i < cands.Count; i++)
                    {
                        float score = Vector2.Distance(cands[i], player);
                        for (int k = 0; k < p.EnemySpawns.Count; k++) score = Mathf.Min(score, Vector2.Distance(cands[i], p.EnemySpawns[k]));
                        if (score > bestScore) { bestScore = score; best = i; }
                    }
                    if (best < 0 || (p.EnemySpawns.Count > 0 && bestScore < 3.5f)) break;
                    p.EnemySpawns.Add(cands[best]);
                    cands.RemoveAt(best);
                }
            }
            for (int i = 0; i < p.EnemySpawns.Count; i++) Reserve(p, p.EnemySpawns[i], 1.8f);
            if (p.EnemySpawns.Count < 2) FailPlan(p, "could not find enemy spawn points");
        }

        private static bool NearOccupied(RoomPlan p, int x, int y)
        {
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                    if (p.Occupied.Get(x + ox, y + oy)) return true;
            return false;
        }

        // ------------------------------------------------------------------ props

        private static PropKind RandomTree(System.Random rng)
        {
            int r = rng.Next(10);
            return r < 3 ? PropKind.TreeA : r < 6 ? PropKind.TreeB : r < 8 ? PropKind.TreeC : PropKind.TreeD;
        }

        private static bool IsSoft(PropKind k)
        {
            return k == PropKind.Bush || k == PropKind.BushTall || k == PropKind.Skull || k == PropKind.Bones || k == PropKind.Pit;
        }

        private static bool IsTree(PropKind k) => k == PropKind.TreeA || k == PropKind.TreeB || k == PropKind.TreeC || k == PropKind.TreeD;

        private static bool FarFromSolids(RoomPlan p, Vector2 pos, float min)
        {
            for (int i = 0; i < p.Props.Count; i++)
            {
                if (IsSoft(p.Props[i].Kind)) continue;
                if (Vector2.Distance(p.Props[i].Pos, pos) < min) return false;
            }
            return true;
        }

        private static PropKind ThemeItem(ClusterTheme theme, System.Random rng)
        {
            int roll = rng.Next(100);
            switch (theme)
            {
                case ClusterTheme.Forest: return roll < 55 ? RandomTree(rng) : roll < 80 ? PropKind.Bush : PropKind.BushTall;
                case ClusterTheme.Rocks: return roll < 35 ? PropKind.RockS : roll < 60 ? PropKind.RockM : roll < 80 ? PropKind.RockL : PropKind.LogMoss;
                case ClusterTheme.Camp:
                    return roll < 20 ? PropKind.Barrel : roll < 40 ? PropKind.Crate : roll < 55 ? PropKind.CrateS : roll < 68 ? PropKind.Jar
                        : roll < 80 ? PropKind.Bucket : roll < 92 ? PropKind.Log : PropKind.StumpA;
                case ClusterTheme.Grave:
                    return roll < 55 ? PropKind.Grave : roll < 72 ? PropKind.Skull : roll < 84 ? PropKind.Bones : roll < 94 ? PropKind.RockS : PropKind.Bush;
                case ClusterTheme.Wood:
                    return roll < 25 ? PropKind.StumpA : roll < 45 ? PropKind.StumpB : roll < 65 ? PropKind.Log : roll < 82 ? PropKind.LogLong : PropKind.LogMoss;
                default:
                    return roll < 35 ? PropKind.RockS : roll < 55 ? PropKind.Bush : roll < 75 ? PropKind.Pillar : roll < 90 ? PropKind.Grave : PropKind.RockM;
            }
        }

        private static void PlaceClusters(RoomPlan p, RoomSpec s, System.Random rng)
        {
            var centers = new List<Vector2>();
            var cands = new List<Vector2Int>();
            for (int y = s.MinY; y <= s.MaxY; y++)
                for (int x = s.MinX; x <= s.MaxX; x++)
                    if (p.Walk(x, y) && !p.Reserved.Get(x, y) && p.SolidD(x, y) >= 1 && p.SolidD(x, y) <= 3) cands.Add(new Vector2Int(x, y));
            Shuffle(cands, rng);
            for (int i = 0; i < cands.Count && centers.Count < s.Clusters; i++)
            {
                var c = new Vector2(cands[i].x + FloorCellCenter, cands[i].y + FloorCellCenter);
                bool ok = true;
                for (int k = 0; k < centers.Count; k++) if (Vector2.Distance(centers[k], c) < 6.5f) ok = false;
                if (!ok) continue;
                centers.Add(c);
                ClusterTheme theme = s.Themes[rng.Next(s.Themes.Length)];
                int count = 3 + rng.Next(3);
                for (int n = 0; n < count; n++) TryPlaceClusterItem(p, c, theme, rng);
            }
        }

        private static void TryPlaceClusterItem(RoomPlan p, Vector2 center, ClusterTheme theme, System.Random rng)
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float ang = (float)rng.NextDouble() * 6.28f, rad = (float)rng.NextDouble() * 2.2f;
                Vector2 pos = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rad;
                int cx = Mathf.FloorToInt(pos.x), cy = Mathf.FloorToInt(pos.y);
                if (!p.Walk(cx, cy) || p.Reserved.Get(cx, cy) || p.Occupied.Get(cx, cy) || p.SolidD(cx, cy) < 1) continue;
                PropKind kind = ThemeItem(theme, rng);
                bool solid = !IsSoft(kind);
                float spacing = IsTree(kind) ? 1.8f : kind == PropKind.RockL || kind == PropKind.LogLong ? 2.0f : 1.2f;
                if (solid && (p.Path.Get(cx, cy) || p.Stone.Get(cx, cy) || !FarFromSolids(p, pos, spacing))) continue;
                p.Props.Add(new PropPlacement(kind, cx + FloorCellCenter + ((float)rng.NextDouble() - 0.5f) * 0.4f, cy + 0.25f, rng.Next(2) == 0));
                p.Occupied.Set(cx, cy, true);
                return;
            }
        }

        private static void PlaceObstacles(RoomPlan p, RoomSpec s, System.Random rng)
        {
            for (int i = 0; i < s.ObstacleClusters.Length; i++)
            {
                Vector3 o = s.ObstacleClusters[i];
                int count = Mathf.RoundToInt(o.z);
                float offset = (float)rng.NextDouble() * 6.28f;
                for (int n = 0; n < count; n++)
                {
                    float ang = offset + n * 6.28f / count;
                    var pos = new Vector2(o.x + Mathf.Cos(ang) * 1.5f, o.y + Mathf.Sin(ang) * 1.1f);
                    p.Props.Add(new PropPlacement(RandomTree(rng), pos.x, pos.y));
                    p.Occupied.Set(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y), true);
                }
                p.Props.Add(new PropPlacement(PropKind.BushTall, o.x, o.y));
            }
        }

        private const float PlateauTreeSpacing = 1.75f;
        private const float PlateauSmallSpacing = 1.1f;
        private const float PlateauDensity = 1.4f;
        private const float PlateauJitter = 0.6f;
        private const float GateClearAlong = 5.6f;
        private const float GateClearDepthFront = 6.6f;
        private const float GateClearDepthSide = 4.6f;
        private const float PlateauToneNear = 0.9f;
        private const float PlateauToneFar = 0.4f;
        private const float ToneJitter = 0.1f;   // +-5% brightness variation

        /// <summary>True when <paramref name="pos"/> lies in front of / behind a gate (towers, lintel and the opening must stay free of props).</summary>
        private static bool NearGate(RoomPlan p, Vector2 pos)
        {
            for (int k = 0; k < p.Doors.Count; k++)
            {
                DoorInfo d = p.Doors[k];
                Vector2 outward = -d.Inward;
                Vector2 rel = pos - d.Socket;
                float depth = Vector2.Dot(rel, outward);
                float along = Mathf.Abs(Vector2.Dot(rel, new Vector2(-outward.y, outward.x)));
                float maxDepth = d.Side == DoorSide.North ? GateClearDepthFront : GateClearDepthSide;
                if (along <= GateClearAlong && depth >= -1f && depth <= maxDepth) return true;
            }
            return false;
        }

        /// <summary>Plateau colour: dark and slightly cool away from the cliff, +-5% deterministic variation, occasional cool/warm hue family.</summary>
        private static Color PlateauTone(int x, int y, int depth)
        {
            float t = Mathf.Clamp01((depth - 1) / 6f);
            float v = Mathf.Lerp(PlateauToneNear, PlateauToneFar, t) * (1f + (Hash01(x, y, 4242) - 0.5f) * ToneJitter);
            float hue = Hash01(x, y, 777);
            Color family = hue < 0.22f ? new Color(0.78f, 0.95f, 0.95f) : hue < 0.3f ? new Color(1f, 0.94f, 0.8f) : Color.white;
            return new Color(v * family.r, v * family.g, v * family.b, 1f);
        }

        private static PropKind PlateauSmall(System.Random rng, int depth)
        {
            int roll = rng.Next(100);
            if (depth == 1) return roll < 45 ? PropKind.Bush : roll < 80 ? PropKind.BushTall : roll < 92 ? PropKind.RockS : PropKind.RockM;
            return roll < 35 ? PropKind.BushTall : roll < 65 ? PropKind.Bush : roll < 78 ? PropKind.RockM : roll < 88 ? PropKind.StumpA : roll < 94 ? PropKind.LogMoss : PropKind.RockL;
        }

        /// <summary>
        /// Closed, dark forest on the raised border: dense trees of four kinds from two cells back (colour darkens with depth, no repeated
        /// tint), a second pass of bushes, rocks and stumps fills the gaps and lines the cliff lip. Nothing stands in front of or behind the gates.
        /// </summary>
        private static void PlacePlateau(RoomPlan p, RoomSpec s, System.Random rng)
        {
            var cells = new List<Vector2Int>();
            for (int y = p.FillMinY; y <= p.FillMaxY; y++)
                for (int x = p.FillMinX; x <= p.FillMaxX; x++)
                {
                    if (p.Floor.Get(x, y) || p.Gap.Get(x, y)) continue;
                    int d = p.FloorD(x, y);
                    if (d >= 1 && d <= RoomPlan.FillMargin) cells.Add(new Vector2Int(x, y));
                }
            Shuffle(cells, rng);
            var placed = new List<Vector2>();
            int cap = Mathf.RoundToInt(s.PlateauTrees * PlateauDensity), trees = 0;
            for (int i = 0; i < cells.Count && trees < cap; i++)
            {
                Vector2Int c = cells[i];
                int d = p.FloorD(c.x, c.y);
                if (d < 2) continue;
                var pos = new Vector2(c.x + FloorCellCenter + ((float)rng.NextDouble() - 0.5f) * PlateauJitter, c.y + 0.3f);
                if (NearGate(p, pos) || CanopyOverFloor(p, pos, TreeCanopyRows) || TooClose(placed, pos, PlateauTreeSpacing)) continue;
                placed.Add(pos);
                p.Props.Add(new PropPlacement(RandomTree(rng), pos.x, pos.y, rng.Next(2) == 0, PlateauTone(c.x, c.y, d)));
                trees++;
            }

            int small = 0, smallCap = cap;
            for (int i = 0; i < cells.Count && small < smallCap; i++)
            {
                Vector2Int c = cells[i];
                int d = p.FloorD(c.x, c.y);
                double chance = d == 1 ? 0.6 : 0.3;
                if (rng.NextDouble() > chance) continue;
                var pos = new Vector2(c.x + FloorCellCenter + ((float)rng.NextDouble() - 0.5f) * PlateauJitter, c.y + 0.25f);
                if (NearGate(p, pos) || TooClose(placed, pos, PlateauSmallSpacing)) continue;
                placed.Add(pos);
                PropKind kind = PlateauSmall(rng, d);
                if (kind == PropKind.BushTall && CanopyOverFloor(p, pos, TallBushRows)) kind = PropKind.Bush;
                p.Props.Add(new PropPlacement(kind, pos.x, pos.y, rng.Next(2) == 0, PlateauTone(c.x, c.y, d)));
                small++;
            }
        }

        private const int TreeCanopyRows = 3;
        private const int TallBushRows = 2;

        /// <summary>True when the sprite rising from <paramref name="pos"/> (rows above its base) would be drawn over walkable floor.</summary>
        private static bool CanopyOverFloor(RoomPlan p, Vector2 pos, int rows)
        {
            int cx = Mathf.FloorToInt(pos.x), cy = Mathf.FloorToInt(pos.y);
            for (int dy = 1; dy <= rows; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (p.Floor.Get(cx + dx, cy + dy)) return true;
            return false;
        }

        private static bool TooClose(List<Vector2> placed, Vector2 pos, float min)
        {
            for (int k = 0; k < placed.Count; k++) if (Vector2.Distance(placed[k], pos) < min) return true;
            return false;
        }

        private static void PlaceDecor(RoomPlan p, RoomSpec s, System.Random rng)
        {
            for (int y = s.MinY; y <= s.MaxY; y++)
                for (int x = s.MinX; x <= s.MaxX; x++)
                {
                    if (!p.Walk(x, y) || p.Path.Get(x, y) || p.Stone.Get(x, y) || p.Carpet.Get(x, y) || p.Occupied.Get(x, y) || p.Ford.Get(x, y)) continue;
                    // Clump the flowers: denser near the border, sparse in the arena.
                    float chance = s.DecorChance * (p.SolidD(x, y) <= 3 ? 1.6f : 0.7f);
                    if (rng.NextDouble() < chance) p.Decor.Add(new Vector3Int(x, y, 0));
                }
        }

        private static void Shuffle<T>(List<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T tmp = list[i]; list[i] = list[j]; list[j] = tmp;
            }
        }
    }
}
