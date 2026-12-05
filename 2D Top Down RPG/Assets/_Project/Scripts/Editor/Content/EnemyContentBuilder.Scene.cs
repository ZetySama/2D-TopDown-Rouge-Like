using System.Collections.Generic;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Test_Waves scene part of <see cref="EnemyContentBuilder"/>: copy of Test_Combat with a WaveDirector and three waves.</summary>
    public static partial class EnemyContentBuilder
    {
        private const string CombatScenePath = EnemyCatalog.ProjectRoot + "/Scenes/Test_Combat.unity";
        private const string WavesScenePath = EnemyCatalog.ProjectRoot + "/Scenes/Test_Waves.unity";
        private const float FirstWaveDelay = 2f;
        private const float NextWaveDelay = 3f;

        // Arena inner area is 30 x 18 around (0,0); the player starts at (0,0). All points are 8+ units away from it.
        private static readonly Vector2[] SpawnPoints =
        {
            new Vector2(-12f, 7f), new Vector2(12f, 7f), new Vector2(-12f, -7f), new Vector2(12f, -7f),
            new Vector2(0f, 8f), new Vector2(0f, -8f), new Vector2(-13.5f, 0f), new Vector2(13.5f, 0f)
        };

        private struct WaveGroup
        {
            public string Id;
            public int Count;
            public WaveGroup(string id, int count) { Id = id; Count = count; }
        }

        private static readonly WaveGroup[][] WavePlan =
        {
            new[] { new WaveGroup(EnemyCatalog.BlackWolf, 3) },
            new[] { new WaveGroup(EnemyCatalog.BlackWolf, 2), new WaveGroup(EnemyCatalog.BoneThrower, 2), new WaveGroup(EnemyCatalog.FlameSkull, 1) },
            new[] { new WaveGroup(EnemyCatalog.StoneGolem, 1), new WaveGroup(EnemyCatalog.WitchDoctor, 1), new WaveGroup(EnemyCatalog.Boar, 1) }
        };

        private static void BuildWavesScene()
        {
            if (AssetDatabase.LoadMainAssetAtPath(CombatScenePath) == null)
            {
                ContentUtil.Fail("Test_Combat scene missing; run Tools/Setup/Build Test Combat Scene first: " + CombatScenePath);
                return;
            }

            // Leave any scene that could be the target before the copy replaces its file.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (AssetDatabase.LoadMainAssetAtPath(WavesScenePath) != null) AssetDatabase.DeleteAsset(WavesScenePath);
            if (!AssetDatabase.CopyAsset(CombatScenePath, WavesScenePath))
            {
                ContentUtil.Fail("Could not copy " + CombatScenePath + " to " + WavesScenePath);
                return;
            }
            AssetDatabase.Refresh();

            // Assets are loaded after the scene switch so no reference goes stale.
            Scene scene = EditorSceneManager.OpenScene(WavesScenePath, OpenSceneMode.Single);
            RemoveDummies(scene);
            Transform systems = FindRoot(scene, "Systems");
            if (systems == null) { ContentUtil.Fail("'Systems' root not found in " + WavesScenePath); return; }

            EnsureTargetTracker(systems);
            BuildWaves(scene, systems);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, WavesScenePath);
            RegisterInBuildSettings();
        }

        private static void RemoveDummies(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.GetComponent<TrainingDummy>() != null || root.name.StartsWith("TrainingDummy"))
                    Object.DestroyImmediate(root);
            }
        }

        private static Transform FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == name) return root.transform;
            return null;
        }

        private static void EnsureTargetTracker(Transform systems)
        {
            if (systems.GetComponentInChildren<PlayerTargetTracker>(true) != null) return;
            var go = new GameObject("PlayerTargetTracker");
            go.transform.SetParent(systems, false);
            go.AddComponent<PlayerTargetTracker>();
        }

        private static void BuildWaves(Scene scene, Transform systems)
        {
            var waves = new GameObject("Waves");
            SceneManager.MoveGameObjectToScene(waves, scene);

            var pointRoot = new GameObject("SpawnPoints");
            pointRoot.transform.SetParent(waves.transform, false);
            var points = new Transform[SpawnPoints.Length];
            for (int i = 0; i < SpawnPoints.Length; i++)
            {
                var p = new GameObject("Spawn_" + (i + 1).ToString("00"));
                p.transform.SetParent(pointRoot.transform, false);
                p.transform.position = SpawnPoints[i];
                points[i] = p.transform;
            }

            var enemyParent = new GameObject("Enemies");
            enemyParent.transform.SetParent(waves.transform, false);

            var director = waves.AddComponent<WaveDirector>();
            FeelDirector feel = systems.GetComponentInChildren<FeelDirector>(true);
            if (feel == null) ContentUtil.Fail("FeelDirector not found under Systems in " + WavesScenePath);
            var ring = AssetDatabase.LoadAssetAtPath<GameObject>(RingPrefabPath);
            TelegraphView ringView = ring != null ? ring.GetComponent<TelegraphView>() : null;
            if (ringView == null) ContentUtil.Fail("TelegraphRing prefab missing: " + RingPrefabPath);

            ContentUtil.Set(director, "_spawnPoints", points);
            ContentUtil.Set(director, "_enemyParent", enemyParent.transform);
            ContentUtil.Set(director, "_feelDirector", feel);
            ContentUtil.Set(director, "_spawnRingPrefab", ringView);
            ContentUtil.Set(director, "_startOnEnable", true);
            WriteWavePlan(director);
        }

        private static void WriteWavePlan(WaveDirector director)
        {
            var so = new SerializedObject(director);
            SerializedProperty waves = so.FindProperty("_waves");
            if (waves == null) { ContentUtil.Fail("WaveDirector has no serialized field '_waves'."); return; }
            waves.arraySize = WavePlan.Length;

            for (int w = 0; w < WavePlan.Length; w++)
            {
                SerializedProperty wave = waves.GetArrayElementAtIndex(w);
                wave.FindPropertyRelative("_delay").floatValue = w == 0 ? FirstWaveDelay : NextWaveDelay;
                SerializedProperty entries = wave.FindPropertyRelative("_entries");
                entries.arraySize = WavePlan[w].Length;

                for (int e = 0; e < WavePlan[w].Length; e++)
                {
                    WaveGroup group = WavePlan[w][e];
                    EnemySpec spec = EnemyCatalog.Get(group.Id);
                    var def = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(spec.DefinitionPath);
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.PrefabPath);
                    EnemyBrain brain = prefab != null ? prefab.GetComponent<EnemyBrain>() : null;
                    if (def == null || brain == null) { ContentUtil.Fail("Wave " + (w + 1) + ": definition or prefab missing for " + group.Id); continue; }

                    SerializedProperty entry = entries.GetArrayElementAtIndex(e);
                    entry.FindPropertyRelative("_definition").objectReferenceValue = def;
                    entry.FindPropertyRelative("_prefab").objectReferenceValue = brain;
                    entry.FindPropertyRelative("_count").intValue = group.Count;
                    entry.FindPropertyRelative("_elite").boolValue = false;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Puts Test_Waves right after Test_Combat (appended when Test_Combat is not listed).</summary>
        private static void RegisterInBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>();
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
                if (s.path != WavesScenePath) list.Add(s);

            int combat = list.FindIndex(s => s.path == CombatScenePath);
            var entry = new EditorBuildSettingsScene(WavesScenePath, true);
            if (combat >= 0) list.Insert(combat + 1, entry);
            else list.Add(entry);
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
