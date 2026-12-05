using System.IO;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Tools/Rooms/New Room From Template: writes a ready-to-paint room prefab into the selected project folder
    /// (RoomController, Grid + 5 tilemaps, spawn points, 2 door sockets, camera bounds, wave director, reward pickup).
    /// </summary>
    public static class RoomTemplateBuilder
    {
        private const string DefaultFolder = "Assets/_Project/Prefabs/Rooms";
        private const string PixelPath = "Assets/_Project/Art/VFX/vfx_pixel_1x1.png";
        private const string BaseName = "Room_New";

        private static readonly Vector2 RoomSize = new Vector2(18f, 11f);
        private static readonly Vector2 DoorSize = new Vector2(2f, 1f);
        private static readonly Vector2 DoorTriggerLocalSize = new Vector2(1f, 2f);
        private static readonly Vector2 DoorTriggerLocalOffset = new Vector2(0f, -0.5f);
        private const float DoorY = 5f;
        private const float PlayerSpawnY = -3f;
        private const float EnemySpawnX = 5f;
        private const float EnemySpawnY = 2f;
        private const float PickupRadius = 1.2f;

        [MenuItem("Tools/Rooms/New Room From Template")]
        public static void CreateFromTemplate()
        {
            string folder = SelectedFolder();
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{BaseName}.prefab");
            GameObject root = BuildTemplate();
            root.name = Path.GetFileNameWithoutExtension(path);
            try
            {
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                AssetDatabase.SaveAssets();
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
                Debug.Log($"[RoomTemplate] Created {path}");
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>Builds the template hierarchy in memory (also used by tests / other builders).</summary>
        public static GameObject BuildTemplate()
        {
            Sprite pixel = AssetDatabase.LoadAssetAtPath<Sprite>(PixelPath);
            var root = new GameObject("Room_Template");
            var controller = root.AddComponent<RoomController>();

            // Tilemaps
            Transform grid = Child(root.transform, "Grid", Vector3.zero);
            grid.gameObject.AddComponent<Grid>();
            Tilemap ground = MakeTilemap(grid, "Ground", SortingLayers.Ground, 0, false);
            Tilemap detail = MakeTilemap(grid, "GroundDetail", SortingLayers.GroundDetail, 0, false);
            Tilemap walls = MakeTilemap(grid, "Walls", SortingLayers.Entities, 0, true);
            Tilemap decor = MakeTilemap(grid, "Decor", SortingLayers.Entities, 0, false);
            Tilemap overhead = MakeTilemap(grid, "Overhead", SortingLayers.Overhead, 0, false);
            walls.gameObject.layer = GameLayers.Walls;

            // Spawns
            Transform spawns = Child(root.transform, "Spawns", Vector3.zero);
            Transform playerSpawn = Child(spawns, "PlayerSpawn", new Vector3(0f, PlayerSpawnY, 0f));
            Transform rewardPoint = Child(spawns, "RewardPoint", Vector3.zero);
            Transform enemies = Child(root.transform, "Enemies", Vector3.zero);
            var enemySpawns = new Transform[4];
            for (int i = 0; i < enemySpawns.Length; i++)
            {
                float sx = i % 2 == 0 ? -EnemySpawnX : EnemySpawnX;
                float sy = i < 2 ? EnemySpawnY : -EnemySpawnY;
                enemySpawns[i] = Child(spawns, $"EnemySpawn_{i + 1}", new Vector3(sx, sy, 0f));
            }

            // Doors
            Transform doors = Child(root.transform, "Doors", Vector3.zero);
            DoorSocket north = MakeDoor(doors, "DoorSocket_North", new Vector3(0f, DoorY, 0f), pixel);
            DoorSocket south = MakeDoor(doors, "DoorSocket_South", new Vector3(0f, -DoorY, 0f), pixel);

            // Camera bounds
            Transform boundsT = Child(root.transform, "CameraBounds", Vector3.zero);
            var bounds = boundsT.gameObject.AddComponent<BoxCollider2D>();
            bounds.size = RoomSize;
            bounds.isTrigger = true;

            // Waves
            Transform wavesT = Child(root.transform, "Waves", Vector3.zero);
            var waves = wavesT.gameObject.AddComponent<WaveDirector>();
            var wavesSo = new SerializedObject(waves);
            SetObjectArray(wavesSo, "_spawnPoints", enemySpawns);
            SetObject(wavesSo, "_enemyParent", enemies);
            wavesSo.ApplyModifiedPropertiesWithoutUndo();

            // Reward pickup (inactive until the room is cleared)
            RewardPickup pickup = MakePickup(rewardPoint, pixel);

            var so = new SerializedObject(controller);
            SetObjectArray(so, "_sockets", new Object[] { north, south });
            SetObject(so, "_playerSpawn", playerSpawn);
            SetObject(so, "_rewardPoint", rewardPoint);
            SetObject(so, "_cameraBounds", bounds);
            SetObject(so, "_ground", ground);
            SetObject(so, "_groundDetail", detail);
            SetObject(so, "_walls", walls);
            SetObject(so, "_decor", decor);
            SetObject(so, "_overhead", overhead);
            SetObject(so, "_waveDirector", waves);
            SetObject(so, "_rewardPickup", pickup);
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static Tilemap MakeTilemap(Transform parent, string name, string sortingLayer, int order, bool solid)
        {
            Transform t = Child(parent, name, Vector3.zero);
            var tilemap = t.gameObject.AddComponent<Tilemap>();
            var renderer = t.gameObject.AddComponent<TilemapRenderer>();
            if (SortingLayerExists(sortingLayer)) renderer.sortingLayerName = sortingLayer;
            renderer.sortingOrder = order;
            // Entities-layer maps are Individual so Transparency Sort Axis (0,1,0) can y-sort them against characters.
            renderer.mode = sortingLayer == SortingLayers.Entities ? TilemapRenderer.Mode.Individual : TilemapRenderer.Mode.Chunk;
            if (solid)
            {
                var body = t.gameObject.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Static;
                var tc = t.gameObject.AddComponent<TilemapCollider2D>();
                var composite = t.gameObject.AddComponent<CompositeCollider2D>();
                composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
                composite.generationType = CompositeCollider2D.GenerationType.Synchronous;
                tc.compositeOperation = Collider2D.CompositeOperation.Merge;
            }
            return tilemap;
        }

        private static DoorSocket MakeDoor(Transform parent, string name, Vector3 position, Sprite pixel)
        {
            Transform socketT = Child(parent, name, position);
            var socket = socketT.gameObject.AddComponent<DoorSocket>();
            Transform viewT = Child(socketT, "DoorView", Vector3.zero);
            var view = viewT.gameObject.AddComponent<DoorView>();

            var doorRenderer = viewT.gameObject.AddComponent<SpriteRenderer>();
            doorRenderer.sprite = pixel;
            viewT.localScale = new Vector3(DoorSize.x, DoorSize.y, 1f);
            ConfigureRenderer(doorRenderer, 0);

            var blocker = viewT.gameObject.AddComponent<BoxCollider2D>();
            blocker.size = Vector2.one;
            blocker.offset = Vector2.zero;
            viewT.gameObject.layer = GameLayers.Walls;

            // Second (trigger) collider on the same object: the player walks into it while the door is open.
            var trigger = viewT.gameObject.AddComponent<BoxCollider2D>();
            trigger.size = DoorTriggerLocalSize;
            trigger.offset = DoorTriggerLocalOffset;
            trigger.isTrigger = true;

            Transform iconT = Child(socketT, "RewardIcon", new Vector3(0f, DoorSize.y, 0f));
            var icon = iconT.gameObject.AddComponent<SpriteRenderer>();
            icon.sprite = pixel;
            iconT.localScale = new Vector3(0.6f, 0.6f, 1f);
            ConfigureRenderer(icon, 1);

            var so = new SerializedObject(view);
            SetObject(so, "_doorRenderer", doorRenderer);
            SetObject(so, "_iconRenderer", icon);
            SetObject(so, "_blocker", blocker);
            SetObject(so, "_trigger", trigger);
            so.ApplyModifiedPropertiesWithoutUndo();

            var socketSo = new SerializedObject(socket);
            SetObject(socketSo, "_door", view);
            socketSo.ApplyModifiedPropertiesWithoutUndo();
            return socket;
        }

        private static RewardPickup MakePickup(Transform parent, Sprite pixel)
        {
            var go = new GameObject("RewardPickup");
            go.transform.SetParent(parent, false);
            var pickup = go.AddComponent<RewardPickup>();
            Transform visual = Child(go.transform, "Visual", Vector3.zero);
            var sr = visual.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = pixel;
            visual.localScale = new Vector3(0.8f, 0.8f, 1f);
            ConfigureRenderer(sr, 2);
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.radius = PickupRadius;
            trigger.isTrigger = true;

            var so = new SerializedObject(pickup);
            SetObject(so, "_renderer", sr);
            SetObject(so, "_visual", visual);
            SetObject(so, "_trigger", trigger);
            so.ApplyModifiedPropertiesWithoutUndo();
            go.SetActive(false);
            return pickup;
        }

        private static void ConfigureRenderer(SpriteRenderer renderer, int order)
        {
            if (SortingLayerExists(SortingLayers.Entities)) renderer.sortingLayerName = SortingLayers.Entities;
            renderer.sortingOrder = order;
        }

        private static bool SortingLayerExists(string layerName)
        {
            foreach (SortingLayer layer in SortingLayer.layers) if (layer.name == layerName) return true;
            return false;
        }

        private static Transform Child(Transform parent, string name, Vector3 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go.transform;
        }

        private static void SetObject(SerializedObject so, string field, Object value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"[RoomTemplate] Missing field {field} on {so.targetObject.GetType().Name}"); return; }
            p.objectReferenceValue = value;
        }

        private static void SetObjectArray(SerializedObject so, string field, Object[] values)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"[RoomTemplate] Missing field {field} on {so.targetObject.GetType().Name}"); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static string SelectedFolder()
        {
            string path = Selection.activeObject != null ? AssetDatabase.GetAssetPath(Selection.activeObject) : null;
            if (string.IsNullOrEmpty(path)) return EnsureDefaultFolder();
            if (!AssetDatabase.IsValidFolder(path)) path = Path.GetDirectoryName(path)?.Replace('\\', '/');
            return string.IsNullOrEmpty(path) || !AssetDatabase.IsValidFolder(path) ? EnsureDefaultFolder() : path;
        }

        private static string EnsureDefaultFolder()
        {
            if (AssetDatabase.IsValidFolder(DefaultFolder)) return DefaultFolder;
            Directory.CreateDirectory(DefaultFolder);
            AssetDatabase.Refresh();
            return DefaultFolder;
        }
    }
}
