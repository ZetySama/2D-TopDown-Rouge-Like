using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace EmberWick.Roguelite.EditorTools.VisualQa
{
    /// <summary>
    /// Tools/QA/Run Visual QA (Forest Rooms): opens every room prefab in an isolated preview scene, extracts a
    /// <see cref="QaRoomData"/> (tile grids, free/walkable cells, exits, decoration points, lights, catalog lookup),
    /// scores it with <see cref="QaScorer"/> against art-rules.json and writes
    /// <c>Docs/QA/visual-qa-report.md|json</c> plus baseline renders in <c>Docs/QA/RoomBaselines/</c>.
    /// Read-only on the rooms: nothing in the prefabs is changed.
    /// </summary>
    public static class VisualQaRunner
    {
        private const string LogTag = "[VisualQA] ";
        private const string RoomDir = "Assets/_Project/Prefabs/Rooms/Forest";
        private const string PropPrefabDir = "Assets/_Project/Prefabs/Props/";
        private const string CatalogDir = "Assets/_Project/Data/Environment/Catalog";
        private const string BiomePath = "Assets/_Project/Data/Biomes/Biome_Curukorman.asset";
        private const string QaDir = "../Docs/QA";           // relative to the Unity project folder
        private const string BaselineDir = QaDir + "/RoomBaselines";
        private const string FillLayerName = "Ground";
        private const int OverlapBuffer = 8;

        [MenuItem("Tools/QA/Run Visual QA (Forest Rooms)")]
        public static void RunForestRooms() => Run(true);

        [MenuItem("Tools/QA/Run Visual QA (Forest Rooms, no renders)")]
        public static void RunForestRoomsNoRenders() => Run(false);

        /// <summary>Runs QA on every room prefab under the forest room folder. Returns the reports.</summary>
        public static List<QaRoomReport> Run(bool renderBaselines)
        {
            ArtRules rules = ArtRulesLoader.LoadDefault();
            HashSet<string> catalog = LoadCatalogKeys();
            var reports = new List<QaRoomReport>();
            var datas = new List<QaRoomData>();
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { RoomDir });
            Array.Sort(guids, (a, b) => string.CompareOrdinal(AssetDatabase.GUIDToAssetPath(a), AssetDatabase.GUIDToAssetPath(b)));
            string projectDir = Path.GetDirectoryName(Application.dataPath);
            if (renderBaselines) Directory.CreateDirectory(Path.Combine(projectDir, BaselineDir));

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                QaRoomData data = Extract(path, catalog, rules);
                if (data == null) continue;
                datas.Add(data);
                reports.Add(QaScorer.Score(data, rules));
                if (renderBaselines)
                    ForestRoomsBuilder.RenderPreview(path, BaselineDir + "/" + data.RoomName + ".png");
            }
            WriteReports(projectDir, reports, datas);
            int passed = reports.FindAll(r => r.Passed).Count;
            Debug.Log(LogTag + "Rooms " + reports.Count + ", passed " + passed + ". Report: Docs/QA/visual-qa-report.md");
            return reports;
        }

        // ---- extraction ----------------------------------------------------------------------------------------------

        private static QaRoomData Extract(string prefabPath, HashSet<string> catalog, ArtRules rules)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null || !prefab.TryGetComponent(out RoomController _)) return null;
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var room = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var controller = room.GetComponent<RoomController>();
                foreach (TilemapCollider2D tc in room.GetComponentsInChildren<TilemapCollider2D>(true)) tc.ProcessTilemapChanges();
                foreach (CompositeCollider2D cc in room.GetComponentsInChildren<CompositeCollider2D>(true)) cc.GenerateGeometry();
                Physics2D.SyncTransforms();

                var data = new QaRoomData { RoomName = prefab.name };
                Bounds wb = controller.CameraBounds != null ? controller.CameraBounds.bounds : RoomBoundsFromGround(controller);
                data.Bounds = new RectInt(Mathf.FloorToInt(wb.min.x), Mathf.FloorToInt(wb.min.y),
                    Mathf.CeilToInt(wb.max.x) - Mathf.FloorToInt(wb.min.x), Mathf.CeilToInt(wb.max.y) - Mathf.FloorToInt(wb.min.y));

                ExtractCells(room, controller, scene.GetPhysicsScene2D(), data);
                ExtractLayers(room, catalog, data);
                ExtractObjects(room, rules, data);
                ExtractLights(room, data);
                return data;
            }
            catch (Exception e)
            {
                Debug.LogError(LogTag + prefabPath + ": " + e);
                return null;
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static Bounds RoomBoundsFromGround(RoomController controller)
        {
            if (controller.Ground == null) return new Bounds(controller.transform.position, Vector3.one);
            controller.Ground.CompressBounds();
            return controller.Ground.localBounds;
        }

        private static void ExtractCells(GameObject room, RoomController controller, PhysicsScene2D physics, QaRoomData data)
        {
            RectInt b = data.Bounds;
            data.Free = new bool[b.width, b.height];
            data.Walkable = new bool[b.width, b.height];
            var filter = new ContactFilter2D { useTriggers = false };
            var hits = new Collider2D[OverlapBuffer];
            for (int x = 0; x < b.width; x++)
            {
                for (int y = 0; y < b.height; y++)
                {
                    var center = new Vector2(b.xMin + x + 0.5f, b.yMin + y + 0.5f);
                    bool hasGround = controller.Ground == null || controller.Ground.HasTile(controller.Ground.WorldToCell(center));
                    int n = physics.OverlapPoint(center, filter, hits);
                    bool blocked = false;
                    for (int i = 0; i < n; i++)
                        if (hits[i] != null && hits[i] != controller.CameraBounds) { blocked = true; break; }
                    data.Walkable[x, y] = hasGround && !blocked;
                    data.Free[x, y] = data.Walkable[x, y];
                }
            }
            data.Spawn = ToCell(controller.PlayerSpawnPosition, b);
            foreach (DoorSocket socket in room.GetComponentsInChildren<DoorSocket>(true))
                data.Exits.Add(ToCell(socket.transform.position, b));
        }

        private static Vector2Int ToCell(Vector3 world, RectInt b) =>
            new Vector2Int(Mathf.FloorToInt(world.x) - b.xMin, Mathf.FloorToInt(world.y) - b.yMin);

        private static void ExtractLayers(GameObject room, HashSet<string> catalog, QaRoomData data)
        {
            var keyIndex = new Dictionary<string, int>();
            var uncataloged = new HashSet<string>();
            RectInt b = data.Bounds;
            foreach (Tilemap map in room.GetComponentsInChildren<Tilemap>(true))
            {
                var renderer = map.GetComponent<TilemapRenderer>();
                if (renderer == null || !renderer.enabled) continue; // collider-only tilemaps (WallsSolid) are not visual
                var layer = new QaTileLayer
                {
                    Name = map.gameObject.name,
                    SortingLayer = renderer != null ? renderer.sortingLayerName : string.Empty,
                    Cells = new int[b.width, b.height],
                    IsFill = map.gameObject.name == FillLayerName
                };
                for (int x = 0; x < b.width; x++)
                {
                    for (int y = 0; y < b.height; y++)
                    {
                        Vector3Int cell = map.WorldToCell(new Vector3(b.xMin + x + 0.5f, b.yMin + y + 0.5f, 0f));
                        Sprite sprite = map.GetSprite(cell);
                        if (sprite == null) { layer.Cells[x, y] = -1; continue; }
                        string key = SpriteKey(sprite);
                        if (!keyIndex.TryGetValue(key, out int id))
                        {
                            id = data.SpriteKeys.Count;
                            keyIndex[key] = id;
                            data.SpriteKeys.Add(key);
                        }
                        layer.Cells[x, y] = id;
                        if (!catalog.Contains(key)) uncataloged.Add(key);
                    }
                }
                if (!layer.IsFill) MaskInteriorFill(layer.Cells);
                data.Layers.Add(layer);
            }
            data.UncatalogedSprites.AddRange(uncataloged);
        }

        /// <summary>
        /// For the repetition rule only edges/transitions matter: a cell whose 4 neighbours carry the same sprite is
        /// region fill (e.g. the centre of a plateau), naturally repeated. Those cells are set to -1 in the scored grid.
        /// </summary>
        private static void MaskInteriorFill(int[,] cells)
        {
            int w = cells.GetLength(0), h = cells.GetLength(1);
            var interior = new bool[w, h];
            // Neighbours outside the scored bounds are unknown: treat them as matching, so fill along the room edge
            // (which continues outside the camera bounds) is not mistaken for a long straight transition.
            bool Same(int x, int y, int id) => x < 0 || y < 0 || x >= w || y >= h || cells[x, y] == id;
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    int id = cells[x, y];
                    interior[x, y] = id >= 0 && Same(x + 1, y, id) && Same(x - 1, y, id) && Same(x, y + 1, id) && Same(x, y - 1, id);
                }
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    if (interior[x, y]) cells[x, y] = -1;
        }

        /// <summary>"Assets/...png#x,y,w,h" with the rect in TOP-LEFT pixel coordinates (catalog convention).</summary>
        private static string SpriteKey(Sprite sprite)
        {
            string path = AssetDatabase.GetAssetPath(sprite.texture);
            Rect r = sprite.rect;
            int top = sprite.texture.height - Mathf.RoundToInt(r.y) - Mathf.RoundToInt(r.height);
            return path + "#" + Mathf.RoundToInt(r.x) + "," + top + "," + Mathf.RoundToInt(r.width) + "," + Mathf.RoundToInt(r.height);
        }

        private static void ExtractObjects(GameObject room, ArtRules rules, QaRoomData data)
        {
            RectInt b = data.Bounds;
            foreach (Transform t in room.GetComponentsInChildren<Transform>(true))
            {
                if (t == room.transform) continue;
                data.ObjectNames.Add(t.gameObject.name);
                if (!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)) continue;
                var source = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                string sourcePath = source != null ? AssetDatabase.GetAssetPath(source) : string.Empty;
                if (!sourcePath.StartsWith(PropPrefabDir, StringComparison.Ordinal)) continue;
                Vector3 p = t.position;
                if (p.x < b.xMin || p.x >= b.xMax || p.y < b.yMin || p.y >= b.yMax) continue;  // framing outside the room
                data.DecorPoints.Add(new Vector2(p.x, p.y)); // absolute tile space (QaScorer shifts the core by Bounds.min)
                var group = t.GetComponent<SortingGroup>();
                string layerName = group != null ? group.sortingLayerName
                    : (t.GetComponentInChildren<SpriteRenderer>(true) is SpriteRenderer sr ? sr.sortingLayerName : rules.sorting.propLayer);
                if (layerName != rules.sorting.propLayer) data.PropLayerViolations.Add(t.gameObject.name + ":" + layerName);
            }
            // Decor tilemap cells count as decoration too.
            foreach (QaTileLayer layer in data.Layers)
            {
                if (layer.Name != "Decor") continue;
                for (int x = 0; x < b.width; x++)
                    for (int y = 0; y < b.height; y++)
                        if (layer.Cells[x, y] >= 0) data.DecorPoints.Add(new Vector2(b.xMin + x + 0.5f, b.yMin + y + 0.5f));
            }
        }

        private static void ExtractLights(GameObject room, QaRoomData data)
        {
            RectInt b = data.Bounds;
            foreach (Light2D light in room.GetComponentsInChildren<Light2D>(true))
            {
                data.Lights.Add(new QaLight
                {
                    Position = new Vector2(light.transform.position.x - b.xMin, light.transform.position.y - b.yMin),
                    Color = light.color,
                    Intensity = light.intensity,
                    IsGlobal = light.lightType == Light2D.LightType.Global
                });
            }
            // The global light is applied at runtime from the biome (RoomLoader); include it so the rule can check it.
            var biome = AssetDatabase.LoadAssetAtPath<BiomeDefinition>(BiomePath);
            if (biome != null)
                data.Lights.Add(new QaLight { Color = biome.GlobalLightColor, Intensity = biome.GlobalLightIntensity, IsGlobal = true });
        }

        // ---- catalog ------------------------------------------------------------------------------------------------

        [Serializable] private sealed class CatRect { public int x, y, w, h; }
        [Serializable] private sealed class CatTile { public string id; public CatRect rect; public bool verified; }
        [Serializable] private sealed class CatFile { public string sheet; public CatTile[] tiles; }

        /// <summary>Keys of every VERIFIED catalog tile, same format as <see cref="SpriteKey"/>.</summary>
        private static HashSet<string> LoadCatalogKeys()
        {
            var keys = new HashSet<string>();
            string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), CatalogDir);
            if (!Directory.Exists(dir)) return keys;
            foreach (string file in Directory.GetFiles(dir, "*.catalog.json"))
            {
                CatFile cat = JsonUtility.FromJson<CatFile>(File.ReadAllText(file));
                if (cat?.tiles == null) continue;
                foreach (CatTile t in cat.tiles)
                    if (t.verified && t.rect != null)
                        keys.Add(cat.sheet + "#" + t.rect.x + "," + t.rect.y + "," + t.rect.w + "," + t.rect.h);
            }
            return keys;
        }

        // ---- output -------------------------------------------------------------------------------------------------

        private static void WriteReports(string projectDir, List<QaRoomReport> reports, List<QaRoomData> datas)
        {
            string dir = Path.Combine(projectDir, QaDir);
            Directory.CreateDirectory(dir);
            var md = new StringBuilder();
            md.AppendLine("# Visual QA report (generated by Tools/QA/Run Visual QA, do not edit)");
            md.AppendLine();
            md.AppendLine("Rules: `Assets/_Project/Data/Environment/Catalog/art-rules.json` · Baselines: `Docs/QA/RoomBaselines/`");
            md.AppendLine();
            md.AppendLine("| Room | Score | Pass | Fails | Warnings |");
            md.AppendLine("|---|---|---|---|---|");
            foreach (QaRoomReport r in reports)
            {
                int fails = r.Findings.FindAll(f => f.Severity == QaSeverity.Fail).Count;
                int warns = r.Findings.FindAll(f => f.Severity == QaSeverity.Warning).Count;
                md.AppendLine($"| {r.RoomName} | {r.Score} | {(r.Passed ? "✅" : "❌")} | {fails} | {warns} |");
            }
            var json = new StringBuilder("{\"rooms\":[");
            for (int i = 0; i < reports.Count; i++)
            {
                QaRoomReport r = reports[i];
                QaRoomData d = datas[i];
                md.AppendLine();
                md.AppendLine($"## {r.RoomName} ({r.Score})");
                md.AppendLine();
                md.AppendLine($"![{r.RoomName}](RoomBaselines/{r.RoomName}.png)");
                md.AppendLine();
                md.AppendLine("| Rule | Severity | Measured | Expected | Message |");
                md.AppendLine("|---|---|---|---|---|");
                foreach (QaFinding f in r.Findings)
                    md.AppendLine($"| {f.Rule} | {f.Severity} | {f.Measured:0.##} | {f.Expected:0.##} | {f.Message.Replace("|", "/")} |");
                if (d.UncatalogedSprites.Count > 0)
                {
                    md.AppendLine();
                    md.AppendLine("Uncataloged sprites: " + string.Join(", ", d.UncatalogedSprites.ConvertAll(k => "`" + k + "`")));
                }
                json.Append(i > 0 ? "," : string.Empty);
                json.Append("{\"room\":\"").Append(r.RoomName).Append("\",\"score\":").Append(r.Score)
                    .Append(",\"passed\":").Append(r.Passed ? "true" : "false").Append(",\"findings\":[");
                for (int k = 0; k < r.Findings.Count; k++)
                {
                    QaFinding f = r.Findings[k];
                    json.Append(k > 0 ? "," : string.Empty)
                        .Append("{\"rule\":\"").Append(f.Rule).Append("\",\"severity\":\"").Append(f.Severity)
                        .Append("\",\"measured\":").Append(f.Measured.ToString(System.Globalization.CultureInfo.InvariantCulture))
                        .Append(",\"expected\":").Append(f.Expected.ToString(System.Globalization.CultureInfo.InvariantCulture))
                        .Append("}");
                }
                json.Append("]}");
            }
            json.Append("]}");
            File.WriteAllText(Path.Combine(dir, "visual-qa-report.md"), md.ToString());
            File.WriteAllText(Path.Combine(dir, "visual-qa-report.json"), json.ToString());
        }
    }
}
