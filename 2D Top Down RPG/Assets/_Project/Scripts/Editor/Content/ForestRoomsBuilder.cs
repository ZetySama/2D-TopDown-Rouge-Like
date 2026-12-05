using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Tools/Setup/Build Forest Rooms: deterministic builder of the Region 1 (Curukorman) content: art (props, doors, icons),
    /// prop prefabs, room prefabs, RoomDefinition x N, BiomeDefinition and RewardIconSet. Idempotent: assets are rewritten in place (GUIDs kept).
    /// </summary>
    public static partial class ForestRoomsBuilder
    {
        private const string LogTag = "[ForestRooms] ";
        private const string Root = "Assets/_Project";
        private const string ForestArt = Root + "/Art/Environment/Forest";
        private const string PropArtDir = ForestArt + "/Props";
        private const string IconDir = Root + "/Art/UI/Icons";
        private const string PropPrefabDir = Root + "/Prefabs/Props";
        private const string RoomPrefabDir = Root + "/Prefabs/Rooms/Forest";
        private const string RoomDataDir = Root + "/Data/Rooms/Forest";
        private const string BiomePath = Root + "/Data/Biomes/Biome_Curukorman.asset";
        private const string IconSetPath = Root + "/Data/Rooms/RewardIconSet_Default.asset";
        private const string GrassTilePath = ForestArt + "/tile_forest_grass.asset";
        private const string SolidTilePath = ForestArt + "/tile_forest_solid.asset";
        private const string TileRulesDir = "Assets/ThirdParty/MysticWoods/tilesets/Tile Rules/";
        private const string RingPrefabPath = Root + "/Prefabs/Enemies/Shared/TelegraphRing.prefab";
        private const string ParticleMatPath = Root + "/Art/Materials/mat_vfx_particle.mat";
        private const string EnemyDataDir = Root + "/Data/Enemies";
        private const string EnemyPrefabDir = Root + "/Prefabs/Enemies";

        private const int FixedSeed = 20260601;
        private const float FirstWaveDelay = 0.5f;
        private const float NextWaveDelay = 1.2f;
        private const float NormalTelegraphTime = 0.8f;
        private const float EliteTelegraphTime = 1.2f;
        private const string BiomeId = "curukorman";

        // Art direction 6: dim, warm global light (0.75); the torches, campfires and the cool/warm light pools carry the mood.
        private static readonly Color BiomeLight = new Color(1f, 0.9f, 0.76f, 1f);
        private const float BiomeLightIntensity = 0.75f;

        /// <summary>Global light of the forest biome (used by the Hub scene builder too).</summary>
        internal static Color ForestGlobalLightColor => BiomeLight;
        internal static float ForestGlobalLightIntensity => BiomeLightIntensity;

        private static Scene _scene;
        private static int _errors;

        private static string EnemyDefinitionPath(string id) => EnemyDataDir + "/Enemy_" + id + ".asset";
        private static string EnemyPrefabPath(string id) => EnemyPrefabDir + "/Enemy_" + id + ".prefab";

        private static void Fail(string message)
        {
            _errors++;
            Debug.LogError(LogTag + message);
        }

        [MenuItem("Tools/Setup/Build Forest Rooms")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError(LogTag + "Exit Play Mode first."); return; }
            _errors = 0;
            _scene = EditorSceneManager.NewPreviewScene();
            try
            {
                ContentUtil.EnsureFolder(RoomPrefabDir);
                ContentUtil.EnsureFolder(RoomDataDir);
                ContentUtil.EnsureFolder(Root + "/Data/Biomes");
                BuildArt();
                RewardIconSet icons = BuildIconSet();
                BuildProps();
                LoadRoomAssets();

                RoomSpec[] specs = BuildSpecs();
                var prefabs = new List<RoomController>();
                for (int i = 0; i < specs.Length; i++)
                {
                    RoomPlan plan = MakePlan(specs[i], FixedSeed + i * 7919);
                    GameObject root = BuildRoom(plan, icons, FixedSeed + i * 7919);
                    GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, RoomPrefabPath(specs[i].Name));
                    UnityEngine.Object.DestroyImmediate(root);
                    prefabs.Add(prefab != null ? prefab.GetComponent<RoomController>() : null);
                    if (prefab == null) Fail("Could not save room prefab " + specs[i].Name);
                }
                BuildDefinitions(specs, prefabs);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                if (_errors == 0) Debug.Log(LogTag + specs.Length + " forest rooms built in " + RoomPrefabDir + ". Run Tools/Setup/Build Run Scene next.");
                else Debug.LogWarning(LogTag + "Finished with " + _errors + " problem(s). See errors above.");
            }
            catch (Exception e)
            {
                Debug.LogError(LogTag + "Build failed: " + e);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(_scene);
            }
        }

        /// <summary>Runs RoomValidator over every forest room prefab. Returns true when all pass.</summary>
        public static bool ValidateAll()
        {
            RoomSpec[] specs = BuildSpecs();
            int failed = 0;
            for (int i = 0; i < specs.Length; i++)
            {
                string path = RoomPrefabPath(specs[i].Name);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { Debug.LogError(LogTag + "Missing room prefab " + path); failed++; continue; }
                if (!RoomValidator.ValidatePrefab(path)) failed++;
            }
            string summary = LogTag + "Validation: " + (specs.Length - failed) + "/" + specs.Length + " rooms passed.";
            if (failed > 0) Debug.LogError(summary); else Debug.Log(summary);
            return failed == 0;
        }

        private static string RoomPrefabPath(string name) => RoomPrefabDir + "/" + name + ".prefab";

        // ------------------------------------------------------------------ data assets

        private static T EnsureScriptable<T>(string path) where T : ScriptableObject
        {
            ContentUtil.EnsureFolder(System.IO.Path.GetDirectoryName(path));
            var so = AssetDatabase.LoadAssetAtPath<T>(path);
            if (so != null) return so;
            so = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(so, path);
            return so;
        }

        private static void BuildDefinitions(RoomSpec[] specs, List<RoomController> prefabs)
        {
            var defs = new List<RoomDefinition>();
            RoomDefinition boss = null;
            for (int i = 0; i < specs.Length; i++)
            {
                RoomSpec s = specs[i];
                string id = s.Name.Replace("Room_", "").ToLowerInvariant();
                var def = EnsureScriptable<RoomDefinition>(RoomDataDir + "/RoomDef_" + s.Name.Replace("Room_", "") + ".asset");
                ContentUtil.Set(def, "_id", id);
                ContentUtil.Set(def, "_type", s.Type);
                ContentUtil.Set(def, "_prefab", prefabs[i]);
                ContentUtil.Set(def, "_biomeId", BiomeId);
                ContentUtil.Set(def, "_weight", s.Weight);
                ContentUtil.Set(def, "_minDepth", s.MinDepth);
                ContentUtil.Set(def, "_maxDepth", s.MaxDepth);
                EditorUtility.SetDirty(def);
                if (s.Type == RoomType.Boss) boss = def; else defs.Add(def);
            }

            var biome = EnsureScriptable<BiomeDefinition>(BiomePath);
            ContentUtil.Set(biome, "_id", BiomeId);
            ContentUtil.Set(biome, "_displayNameKey", "biome.curukorman.name");
            ContentUtil.Set(biome, "_rooms", defs.ToArray());
            ContentUtil.Set(biome, "_bossRoom", boss);
            ContentUtil.Set(biome, "_globalLightColor", BiomeLight);
            ContentUtil.Set(biome, "_globalLightIntensity", BiomeLightIntensity);
            ContentUtil.Set(biome, "_music", MusicId.ForestExplore);
            ContentUtil.Set(biome, "_bossMusic", MusicId.BossGrumhal);
            var so = new SerializedObject(biome);
            so.FindProperty("_graph.MinRooms").intValue = 6;
            so.FindProperty("_graph.MaxRooms").intValue = 8;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(biome);
        }
    }
}
