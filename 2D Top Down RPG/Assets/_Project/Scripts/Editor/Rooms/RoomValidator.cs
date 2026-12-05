using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Tools/Rooms/Validate Selected Rooms: checks selected room prefabs (or every room prefab in selected folders):
    /// RoomController, door sockets, player spawn, camera confiner shape, walls collider, and that no spawn point sits
    /// inside a wall (Physics2D.OverlapPoint in a temporary local physics scene). Results go to the Console.
    /// </summary>
    public static class RoomValidator
    {
        private const int OverlapBuffer = 4;

        [MenuItem("Tools/Rooms/Validate Selected Rooms")]
        public static void ValidateSelected()
        {
            List<string> paths = CollectPrefabPaths();
            if (paths.Count == 0) { Debug.LogWarning("[RoomValidator] Select room prefabs or a folder of them in the Project window."); return; }
            int failed = 0;
            for (int i = 0; i < paths.Count; i++) if (!ValidatePrefab(paths[i])) failed++;
            string summary = $"[RoomValidator] {paths.Count - failed}/{paths.Count} rooms passed.";
            if (failed > 0) Debug.LogError(summary); else Debug.Log(summary);
        }

        [MenuItem("Tools/Rooms/Validate Selected Rooms", true)]
        private static bool ValidateSelectedEnabled() => Selection.assetGUIDs.Length > 0;

        /// <summary>Validates one prefab asset; returns true when there are no errors (warnings allowed).</summary>
        public static bool ValidatePrefab(string assetPath)
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null || !prefab.TryGetComponent(out RoomController _))
            {
                Debug.LogError($"[RoomValidator] {assetPath}: no RoomController on the prefab root.", prefab);
                return false;
            }

            // Preview scenes are isolated (own physics scene) and usable in edit mode, unlike SceneManager.CreateScene.
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                Check(instance, scene, errors, warnings);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }

            for (int i = 0; i < warnings.Count; i++) Debug.LogWarning($"[RoomValidator] {assetPath}: {warnings[i]}", prefab);
            for (int i = 0; i < errors.Count; i++) Debug.LogError($"[RoomValidator] {assetPath}: {errors[i]}", prefab);
            if (errors.Count == 0) Debug.Log($"[RoomValidator] {assetPath}: OK ({warnings.Count} warnings)", prefab);
            return errors.Count == 0;
        }

        private static void Check(GameObject instance, Scene scene, List<string> errors, List<string> warnings)
        {
            var controller = instance.GetComponent<RoomController>();
            var so = new SerializedObject(controller);

            // Door sockets
            SerializedProperty sockets = so.FindProperty("_sockets");
            if (sockets == null || sockets.arraySize == 0) errors.Add("no door sockets (RoomController._sockets is empty).");
            else
            {
                for (int i = 0; i < sockets.arraySize; i++)
                {
                    var socket = sockets.GetArrayElementAtIndex(i).objectReferenceValue as DoorSocket;
                    if (socket == null) errors.Add($"door socket #{i} is missing.");
                    else if (socket.Door == null) errors.Add($"door socket '{socket.name}' has no DoorView.");
                }
            }

            // Player spawn
            Transform playerSpawn = so.FindProperty("_playerSpawn")?.objectReferenceValue as Transform;
            if (playerSpawn == null) errors.Add("player spawn point is not assigned.");

            // Camera confiner
            var bounds = so.FindProperty("_cameraBounds")?.objectReferenceValue as Collider2D;
            if (bounds == null) errors.Add("camera bounds collider is not assigned.");
            else if (!(bounds is BoxCollider2D) && !(bounds is PolygonCollider2D)) errors.Add("camera bounds must be a BoxCollider2D or PolygonCollider2D.");
            else if (!bounds.isTrigger) warnings.Add("camera bounds collider should be a trigger.");

            // Tilemaps
            var walls = so.FindProperty("_walls")?.objectReferenceValue as Tilemap;
            if (walls == null) errors.Add("Walls tilemap is not assigned.");
            else if (!walls.TryGetComponent(out TilemapCollider2D _)) errors.Add("Walls tilemap has no TilemapCollider2D.");
            else if (walls.gameObject.layer != GameLayers.Walls) warnings.Add("Walls tilemap is not on the Walls layer.");
            if (so.FindProperty("_ground")?.objectReferenceValue == null) warnings.Add("Ground tilemap is not assigned.");
            if (so.FindProperty("_rewardPoint")?.objectReferenceValue == null) warnings.Add("reward point is not assigned.");
            if (so.FindProperty("_rewardPickup")?.objectReferenceValue == null) warnings.Add("reward pickup is not assigned.");

            // Spawn points vs walls
            PhysicsScene2D physics = scene.GetPhysicsScene2D();
            PrepareWalls(instance);
            if (playerSpawn != null)
            {
                if (IsInsideWall(physics, playerSpawn.position)) errors.Add("player spawn point is inside a wall collider.");
                if (bounds != null && !bounds.OverlapPoint(playerSpawn.position)) warnings.Add("player spawn point is outside the camera bounds.");
            }
            var director = instance.GetComponentInChildren<WaveDirector>(true);
            if (director != null)
            {
                SerializedProperty points = new SerializedObject(director).FindProperty("_spawnPoints");
                if (points == null || points.arraySize == 0) warnings.Add("WaveDirector has no enemy spawn points.");
                else
                {
                    for (int i = 0; i < points.arraySize; i++)
                    {
                        var t = points.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
                        if (t == null) errors.Add($"enemy spawn point #{i} is missing.");
                        else if (IsInsideWall(physics, t.position)) errors.Add($"enemy spawn point '{t.name}' is inside a wall collider.");
                    }
                }
            }
        }

        private static void PrepareWalls(GameObject instance)
        {
            foreach (TilemapCollider2D tc in instance.GetComponentsInChildren<TilemapCollider2D>(true)) tc.ProcessTilemapChanges();
            foreach (CompositeCollider2D cc in instance.GetComponentsInChildren<CompositeCollider2D>(true)) cc.GenerateGeometry();
            Physics2D.SyncTransforms();
        }

        private static bool IsInsideWall(PhysicsScene2D physics, Vector2 point)
        {
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = GameLayers.Mask(GameLayers.Walls), useTriggers = false };
            var results = new Collider2D[OverlapBuffer];
            return physics.OverlapPoint(point, filter, results) > 0;
        }

        private static List<string> CollectPrefabPaths()
        {
            var result = new List<string>();
            foreach (string guid in Selection.assetGUIDs)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.IsValidFolder(path))
                {
                    foreach (string g in AssetDatabase.FindAssets("t:Prefab", new[] { path }))
                    {
                        string p = AssetDatabase.GUIDToAssetPath(g);
                        if (!result.Contains(p) && AssetDatabase.LoadAssetAtPath<GameObject>(p).TryGetComponent(out RoomController _)) result.Add(p);
                    }
                }
                else if (path.EndsWith(".prefab") && !result.Contains(path)) result.Add(path);
            }
            return result;
        }
    }
}
