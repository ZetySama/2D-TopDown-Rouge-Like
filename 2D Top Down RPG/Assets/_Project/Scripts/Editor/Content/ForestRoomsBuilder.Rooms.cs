using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Room prefab part of <see cref="ForestRoomsBuilder"/>: turns a <see cref="RoomPlan"/> into the RoomController prefab.</summary>
    public static partial class ForestRoomsBuilder
    {
        private const float WaterFps = 4f;
        private const int SolidWallDistance = 4;
        private const int GroundWallDistance = 2;
        private const float FordRockChance = 0.55f;
        private const float NoiseScale = 0.31f;
        private const float EdgeShadeNear = 0.84f;
        private const float EdgeShadeFar = 0.93f;
        private const float WallShadeNear = 0.92f;   // cliff face / lip
        private const float WallShadeFar = 0.3f;     // deep plateau: the outside of the room is dark and closed
        private const float GapShadeFront = 0.7f;    // gate interior floor: darker towards the back
        private const float GapShadeBack = 0.4f;
        private const int AmbientPools = 2;
        private const float AmbientPoolRadius = 6.5f;
        private const float AmbientPoolIntensity = 0.32f;
        private const float AmbientPoolMinGap = 5f;
        private static readonly Color CoolPool = new Color(0.5f, 0.7f, 1f, 1f);
        private static readonly Color WarmPool = new Color(1f, 0.7f, 0.4f, 1f);

        private static TileBase _tileGrass, _tileWall, _tilePath, _tileWater, _tileDecor, _tileSolid, _tileCarpet, _tileFordRock;
        private static TelegraphView _ring;

        private static void LoadRoomAssets()
        {
            _tileGrass = LoadTile(GrassTilePath);
            _tileWall = LoadTile(TileRulesDir + "ForeGround.asset");
            _tilePath = LoadTile(TileRulesDir + "Grass.asset");
            _tileWater = LoadTile(TileRulesDir + "Water.asset");
            _tileDecor = LoadTile(TileRulesDir + "Random Plant.asset");
            _tileCarpet = LoadTile(TileRulesDir + "Carpet.asset");
            _tileFordRock = LoadTile(TileRulesDir + "Rock ıin Water.asset");
            _tileSolid = EnsureSolidTile();
            _particleMat = AssetDatabase.LoadAssetAtPath<Material>(ParticleMatPath);
            if (_particleMat == null) Fail("Particle material missing: " + ParticleMatPath);
            var ring = AssetDatabase.LoadAssetAtPath<GameObject>(RingPrefabPath);
            _ring = ring != null ? ring.GetComponent<TelegraphView>() : null;
            if (_ring == null) Fail("TelegraphRing prefab missing: " + RingPrefabPath);
        }

        private static TileBase LoadTile(string path)
        {
            var t = AssetDatabase.LoadAssetAtPath<TileBase>(path);
            if (t == null) Fail("Tile missing: " + path);
            return t;
        }

        private static TileBase EnsureSolidTile()
        {
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(SolidTilePath);
            if (tile != null) return tile;
            ContentUtil.EnsureFolder(System.IO.Path.GetDirectoryName(SolidTilePath));
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.colliderType = Tile.ColliderType.Grid;
            AssetDatabase.CreateAsset(tile, SolidTilePath);
            return tile;
        }

        private static Transform Child(Transform parent, string name, Vector3 localPos)
        {
            GameObject go = NewObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static Tilemap MakeMap(Transform parent, string name, string sortLayer, int order, bool individual, int layer)
        {
            Transform t = Child(parent, name, Vector3.zero);
            t.gameObject.layer = layer;
            var tm = t.gameObject.AddComponent<Tilemap>();
            var r = t.gameObject.AddComponent<TilemapRenderer>();
            ContentUtil.SetSorting(r, sortLayer, order);
            r.mode = individual ? TilemapRenderer.Mode.Individual : TilemapRenderer.Mode.Chunk;
            return tm;
        }

        private static void AddSolidColliders(GameObject go)
        {
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            var tc = go.AddComponent<TilemapCollider2D>();
            var composite = go.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.generationType = CompositeCollider2D.GenerationType.Synchronous;
            tc.compositeOperation = Collider2D.CompositeOperation.Merge;
        }

        private static void Fill(Tilemap map, List<Vector3Int> cells, TileBase tile)
        {
            if (map == null || tile == null || cells.Count == 0) return;
            var tiles = new TileBase[cells.Count];
            for (int i = 0; i < tiles.Length; i++) tiles[i] = tile;
            map.SetTiles(cells.ToArray(), tiles);
            map.CompressBounds();
        }

        private static void FillEach(Tilemap map, List<Vector3Int> cells, List<TileBase> tiles)
        {
            if (map == null || cells.Count == 0) return;
            map.SetTiles(cells.ToArray(), tiles.ToArray());
            map.CompressBounds();
        }

        /// <summary>Breaks up the flat grass: soft value noise plus a darker, cooler rim under the tree line and cliffs.</summary>
        private static void ShadeGround(Tilemap ground, RoomPlan p, List<Vector3Int> cells, int seed)
        {
            Color tint = p.Spec.GroundTint;
            float offset = (seed % 997) * 0.37f;
            for (int i = 0; i < cells.Count; i++)
            {
                Vector3Int c = cells[i];
                float n = Mathf.PerlinNoise(c.x * NoiseScale + offset, c.y * NoiseScale - offset);
                float v = 0.9f + 0.1f * n;
                if (p.GapDepth.TryGetValue(new Vector2Int(c.x, c.y), out int gapDepth)) v *= GapShade(gapDepth);
                else if (!p.Floor.Get(c.x, c.y)) v *= 0.8f;
                else
                {
                    int sd = p.SolidD(c.x, c.y);
                    if (sd == 1) v *= EdgeShadeNear; else if (sd == 2) v *= EdgeShadeFar;
                }
                ground.SetTileFlags(c, TileFlags.None);
                ground.SetColor(c, new Color(v * tint.r, v * tint.g, v * tint.b, 1f));
            }
        }

        /// <summary>Brightness of a gate interior cell: depth 1 (mouth) .. Thickness (back wall).</summary>
        private static float GapShade(int depth)
        {
            return Mathf.Lerp(GapShadeFront, GapShadeBack, (depth - 1) / (float)Mathf.Max(1, RoomPlan.Thickness - 1));
        }

        /// <summary>Plateau darkening: cliff face stays readable, everything behind it fades to a closed, dark forest floor.</summary>
        private static void ShadeWalls(Tilemap walls, RoomPlan p, List<Vector3Int> cells)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                Vector3Int c = cells[i];
                float t = Mathf.Clamp01((p.FloorD(c.x, c.y) - 2) / 5f);
                float v = Mathf.Lerp(WallShadeNear, WallShadeFar, t);
                walls.SetTileFlags(c, TileFlags.None);
                walls.SetColor(c, new Color(v * 0.94f, v, v * 1.04f, 1f));
            }
        }

        /// <summary>Faint cool and warm light pools in the darkest, farthest corners so the room has light and shade, not a flat wash.</summary>
        private static void AddAmbientPools(Transform parent, RoomPlan p)
        {
            RoomSpec s = p.Spec;
            var taken = new List<Vector2>();
            for (int i = 0; i < s.Lights.Length; i++) taken.Add(s.Lights[i].Pos);
            for (int n = 0; n < AmbientPools; n++)
            {
                Vector2 best = Vector2.zero;
                float bestScore = -1f;
                for (int y = s.MinY; y <= s.MaxY; y++)
                    for (int x = s.MinX; x <= s.MaxX; x++)
                    {
                        if (!p.Walk(x, y) || p.SolidD(x, y) < 2) continue;
                        var cell = new Vector2(x + FloorCellCenter, y + FloorCellCenter);
                        float score = float.MaxValue;
                        for (int k = 0; k < taken.Count; k++) score = Mathf.Min(score, Vector2.Distance(cell, taken[k]));
                        if (score > bestScore) { bestScore = score; best = cell; }
                    }
                if (bestScore < AmbientPoolMinGap) break;
                taken.Add(best);
                AddLight(parent, "Pool_" + (n + 1).ToString("00"), new Vector3(best.x, best.y, 0f), n % 2 == 0 ? CoolPool : WarmPool, AmbientPoolRadius, AmbientPoolIntensity, false);
            }
        }

        private static GameObject BuildRoom(RoomPlan p, RewardIconSet icons, int seed)
        {
            RoomSpec s = p.Spec;
            GameObject root = NewObject(s.Name);
            var controller = root.AddComponent<RoomController>();

            Transform grid = Child(root.transform, "Grid", Vector3.zero);
            grid.gameObject.AddComponent<Grid>();
            Tilemap ground = MakeMap(grid, "Ground", SortingLayers.Ground, 0, false, GameLayers.Default);
            Tilemap detail = MakeMap(grid, "GroundDetail", SortingLayers.GroundDetail, 0, false, GameLayers.Default);
            Tilemap water = MakeMap(grid, "Water", SortingLayers.GroundDetail, 1, false, GameLayers.Default);
            Tilemap walls = MakeMap(grid, "Walls", SortingLayers.Entities, 0, true, GameLayers.Walls);
            Tilemap decor = MakeMap(grid, "Decor", SortingLayers.GroundDetail, 2, false, GameLayers.Default);
            Tilemap overhead = MakeMap(grid, "Overhead", SortingLayers.Overhead, 0, false, GameLayers.Default);
            water.animationFrameRate = WaterFps;
            walls.color = s.WallTint;
            AddSolidColliders(walls.gameObject);

            // Guaranteed grid-exact blockers (wall ring near the floor, lake cells), independent of sprite physics shapes.
            Tilemap solid = MakeMap(walls.transform, "WallsSolid", SortingLayers.Entities, 0, false, GameLayers.Walls);
            Object.DestroyImmediate(solid.GetComponent<TilemapRenderer>());
            AddSolidColliders(solid.gameObject);

            var groundCells = new List<Vector3Int>();
            var wallCells = new List<Vector3Int>();
            var solidCells = new List<Vector3Int>();
            var waterCells = new List<Vector3Int>();
            var pathCells = new List<Vector3Int>();
            var detailCells = new List<Vector3Int>();
            var detailTiles = new List<TileBase>();
            var decorCells = new List<Vector3Int>();
            var decorTiles = new List<TileBase>();
            for (int y = p.FillMinY; y <= p.FillMaxY; y++)
                for (int x = p.FillMinX; x <= p.FillMaxX; x++)
                {
                    var c = new Vector3Int(x, y, 0);
                    bool floor = p.Floor.Get(x, y), gap = p.Gap.Get(x, y);
                    int fd = p.FloorD(x, y);
                    if (floor || gap || fd <= GroundWallDistance) groundCells.Add(c);
                    if (!floor && !gap)
                    {
                        wallCells.Add(c);
                        if (fd <= SolidWallDistance) solidCells.Add(c);
                    }
                    if (p.Water.Get(x, y)) { waterCells.Add(c); solidCells.Add(c); }
                    else if (p.Ford.Get(x, y))
                    {
                        waterCells.Add(c);
                        if (Hash01(x, y, seed) < FordRockChance) { decorCells.Add(c); decorTiles.Add(_tileFordRock); }
                    }
                    if (p.Stone.Get(x, y))
                    {
                        detailCells.Add(c);
                        detailTiles.Add(StoneTileFor(p.Stone.Get(x, y + 1), p.Stone.Get(x + 1, y), p.Stone.Get(x, y - 1), p.Stone.Get(x - 1, y)));
                    }
                    else if (p.Path.Get(x, y)) pathCells.Add(c);
                    if (p.Carpet.Get(x, y)) { decorCells.Add(c); decorTiles.Add(_tileCarpet); }
                }
            foreach (Vector3Int c in p.Decor)
            {
                if (p.Carpet.Get(c.x, c.y)) continue;
                decorCells.Add(c);
                decorTiles.Add(_tileDecor);
            }
            Fill(ground, groundCells, _tileGrass);
            Fill(walls, wallCells, _tileWall);
            Fill(solid, solidCells, _tileSolid);
            Fill(water, waterCells, _tileWater);
            Fill(detail, pathCells, _tilePath);
            FillEach(detail, detailCells, detailTiles);
            FillEach(decor, decorCells, decorTiles);
            ShadeGround(ground, p, groundCells, seed);
            ShadeWalls(walls, p, wallCells);
            foreach (KeyValuePair<Vector2Int, int> gap in p.GapDepth)
            {
                var gc = new Vector3Int(gap.Key.x, gap.Key.y, 0);
                float v = GapShade(gap.Value);
                detail.SetTileFlags(gc, TileFlags.None);
                detail.SetColor(gc, new Color(v, v, v, 1f));
            }
            foreach (Tilemap tm in new[] { ground, detail, water, walls, decor, overhead }) tm.RefreshAllTiles();

            Transform props = Child(root.transform, "Props", Vector3.zero);
            for (int i = 0; i < p.Props.Count; i++) PlaceProp(props, p.Props[i], s.PropTint);

            Transform lights = Child(root.transform, "Lights", Vector3.zero);
            for (int i = 0; i < s.Lights.Length; i++)
            {
                LightSpec l = s.Lights[i];
                AddLight(lights, "Light_" + (i + 1).ToString("00"), new Vector3(l.Pos.x, l.Pos.y, 0f), l.Color, l.Radius, l.Intensity, l.Flicker);
            }

            AddAmbientPools(lights, p);

            Transform markers = Child(root.transform, "Markers", Vector3.zero);
            for (int i = 0; i < s.Markers.Length; i++) Child(markers, s.Markers[i].Name, new Vector3(s.Markers[i].Pos.x, s.Markers[i].Pos.y, 0f));

            Transform spawns = Child(root.transform, "Spawns", Vector3.zero);
            Transform playerSpawn = Child(spawns, "PlayerSpawn", new Vector3(s.PlayerSpawn.x + FloorCellCenter, s.PlayerSpawn.y + FloorCellCenter, 0f));
            Transform rewardPoint = Child(spawns, "RewardPoint", new Vector3(s.Reward.x + FloorCellCenter, s.Reward.y + FloorCellCenter, 0f));
            RewardPickup pickup = MakePickup(rewardPoint, icons);
            var enemySpawns = new Transform[p.EnemySpawns.Count];
            for (int i = 0; i < enemySpawns.Length; i++)
                enemySpawns[i] = Child(spawns, "EnemySpawn_" + (i + 1).ToString("00"), new Vector3(p.EnemySpawns[i].x, p.EnemySpawns[i].y, 0f));

            Transform doors = Child(root.transform, "Exits", Vector3.zero);
            string[] sideNames = { "North", "East", "West" };
            var sockets = new List<DoorSocket>();
            for (int i = 0; i < p.Doors.Count; i++)
                sockets.Add(MakeExit(doors, p.Doors[i], "DoorSocket_" + sideNames[(int)p.Doors[i].Side] + (i + 1), icons, s));

            Transform boundsT = Child(root.transform, "CameraBounds", Vector3.zero);
            int t = RoomPlan.Thickness;
            float minX = s.MinX - t, maxX = s.MaxX + 1 + t, minY = s.MinY - t, maxY = s.MaxY + 1 + t;
            var bounds = boundsT.gameObject.AddComponent<BoxCollider2D>();
            bounds.isTrigger = true;
            bounds.offset = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
            bounds.size = new Vector2(maxX - minX, maxY - minY);

            WaveDirector waves = null;
            if (s.Waves != null) waves = MakeWaves(root.transform, s, enemySpawns);

            ContentUtil.Set(controller, "_sockets", sockets.ToArray());
            ContentUtil.Set(controller, "_playerSpawn", playerSpawn);
            ContentUtil.Set(controller, "_rewardPoint", rewardPoint);
            ContentUtil.Set(controller, "_cameraBounds", bounds);
            ContentUtil.Set(controller, "_ground", ground);
            ContentUtil.Set(controller, "_groundDetail", detail);
            ContentUtil.Set(controller, "_walls", walls);
            ContentUtil.Set(controller, "_decor", decor);
            ContentUtil.Set(controller, "_overhead", overhead);
            ContentUtil.Set(controller, "_rewardPickup", pickup);
            if (waves != null) ContentUtil.Set(controller, "_waveDirector", waves);
            return root;
        }

        private static void PlaceProp(Transform parent, PropPlacement placement, Color tint)
        {
            if (!PropPrefabs.TryGetValue(placement.Kind, out GameObject prefab) || prefab == null) return;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.position = new Vector3(placement.Pos.x, placement.Pos.y, 0f);
            if (placement.Flip) inst.transform.localScale = new Vector3(-1f, 1f, 1f);
            Color color = tint * placement.Tone;
            if (color == Color.white) return;
            foreach (SpriteRenderer sr in inst.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.gameObject.name == "Shadow" || sr.gameObject.name == "Flame") continue;
                sr.color = color;
            }
        }

        private static RewardPickup MakePickup(Transform parent, RewardIconSet icons)
        {
            GameObject go = NewObject("RewardPickup");
            go.transform.SetParent(parent, false);
            go.layer = GameLayers.Pickup;
            var pickup = go.AddComponent<RewardPickup>();
            Transform visual = Child(go.transform, "Visual", Vector3.zero);
            var sr = visual.gameObject.AddComponent<SpriteRenderer>();
            ContentUtil.SetSorting(sr, SortingLayers.Vfx, 2);
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.radius = 1.4f;
            trigger.isTrigger = true;
            ContentUtil.Set(pickup, "_renderer", sr);
            ContentUtil.Set(pickup, "_visual", visual);
            ContentUtil.Set(pickup, "_trigger", trigger);
            ContentUtil.Set(pickup, "_icons", icons);
            go.SetActive(false);
            return pickup;
        }

        // ------------------------------------------------------------------ waves

        private static WaveDirector MakeWaves(Transform root, RoomSpec s, Transform[] spawnPoints)
        {
            Transform wavesT = Child(root, "Waves", Vector3.zero);
            Transform enemies = Child(root, "Enemies", Vector3.zero);
            var wd = wavesT.gameObject.AddComponent<WaveDirector>();
            ContentUtil.Set(wd, "_spawnPoints", spawnPoints);
            ContentUtil.Set(wd, "_enemyParent", enemies);
            ContentUtil.Set(wd, "_spawnRingPrefab", _ring);
            ContentUtil.Set(wd, "_maxAlive", s.MaxAlive);
            ContentUtil.Set(wd, "_eliteRoom", s.EliteRoom);
            ContentUtil.Set(wd, "_spawnTelegraphTime", s.EliteRoom ? EliteTelegraphTime : NormalTelegraphTime);

            var so = new SerializedObject(wd);
            SerializedProperty waves = so.FindProperty("_waves");
            waves.arraySize = s.Waves.Length;
            for (int w = 0; w < s.Waves.Length; w++)
            {
                SerializedProperty wave = waves.GetArrayElementAtIndex(w);
                wave.FindPropertyRelative("_delay").floatValue = w == 0 ? FirstWaveDelay : NextWaveDelay;
                SerializedProperty entries = wave.FindPropertyRelative("_entries");
                entries.arraySize = s.Waves[w].Length;
                for (int e = 0; e < s.Waves[w].Length; e++)
                {
                    WaveGroup g = s.Waves[w][e];
                    var def = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyDefinitionPath(g.Id));
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath(g.Id));
                    EnemyBrain brain = prefab != null ? prefab.GetComponent<EnemyBrain>() : null;
                    if (def == null || brain == null) { Fail(s.Name + ": enemy definition/prefab missing for " + g.Id); continue; }
                    SerializedProperty entry = entries.GetArrayElementAtIndex(e);
                    entry.FindPropertyRelative("_definition").objectReferenceValue = def;
                    entry.FindPropertyRelative("_prefab").objectReferenceValue = brain;
                    entry.FindPropertyRelative("_count").intValue = g.Count;
                    entry.FindPropertyRelative("_elite").boolValue = g.Elite;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return wd;
        }
    }
}
