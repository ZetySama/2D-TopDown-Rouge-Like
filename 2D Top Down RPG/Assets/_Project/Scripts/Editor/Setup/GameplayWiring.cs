using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using EmberWick.Roguelite.Gameplay;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Phase 4 integration: boon bridge + ability controller on the player prefab, BoonService and the boon
    /// selection screen in gameplay scenes. Called by the scene builders; also available as a menu.
    /// </summary>
    public static class GameplayWiring
    {
        private const string Tag = "[Wiring] ";
        public const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string PlayerConfigPath = "Assets/_Project/Data/Player/PlayerConfig_Hero.asset";
        private const string BoonConfigPath = "Assets/_Project/Data/Boons/BoonConfig_Default.asset";
        private const string StartingAbilityPath = "Assets/_Project/Data/Abilities/Ability_WarCry.asset";
        private const string BoonScreenPath = "Assets/_Project/Prefabs/UI/BoonSelectionScreen.prefab";

        [MenuItem("Tools/Setup/Wire Gameplay Systems (Player + Open Scene)")]
        public static void WireAll()
        {
            WirePlayerPrefab();
            Scene scene = SceneManager.GetActiveScene();
            AddRunSystems(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Adds PlayerBoonBridge + AbilityController to the player prefab and links references. Idempotent.</summary>
        public static void WirePlayerPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var health = root.GetComponent<Health>();
                var player = root.GetComponent<PlayerController>();
                var weapon = root.GetComponentInChildren<WeaponController>(true);

                var bridge = root.GetComponent<PlayerBoonBridge>() ?? root.AddComponent<PlayerBoonBridge>();

                Transform abilityT = root.transform.Find("Ability");
                if (abilityT == null)
                {
                    abilityT = new GameObject("Ability").transform;
                    abilityT.SetParent(root.transform, false);
                }
                var ability = abilityT.GetComponent<AbilityController>() ?? abilityT.gameObject.AddComponent<AbilityController>();

                var b = new SerializedObject(bridge);
                Set(b, "_playerConfig", AssetDatabase.LoadAssetAtPath<Object>(PlayerConfigPath));
                Set(b, "_config", AssetDatabase.LoadAssetAtPath<Object>(BoonConfigPath));
                Set(b, "_health", health);
                Set(b, "_player", player);
                Set(b, "_weapon", weapon);
                Set(b, "_ability", ability);
                b.ApplyModifiedPropertiesWithoutUndo();

                var a = new SerializedObject(ability);
                Set(a, "_startingAbility", AssetDatabase.LoadAssetAtPath<Object>(StartingAbilityPath));
                Set(a, "_health", health);
                Set(a, "_weapon", weapon);
                Set(a, "_boons", bridge);
                SerializedProperty fade = a.FindProperty("_fadeRenderers");
                SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
                fade.arraySize = renderers.Length;
                for (int i = 0; i < renderers.Length; i++) fade.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
                a.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
                Debug.Log(Tag + "Player prefab wired (boon bridge, ability controller).");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>BoonService under "Systems", boon selection screen, audio stack. Idempotent.</summary>
        public static void AddRunSystems(Scene scene)
        {
            GameObject systems = FindRoot(scene, "Systems");
            if (systems == null)
            {
                systems = new GameObject("Systems");
                SceneManager.MoveGameObjectToScene(systems, scene);
            }

            var service = systems.GetComponentInChildren<BoonService>(true);
            if (service == null) service = systems.AddComponent<BoonService>();

            PlayerBoonBridge bridge = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                bridge = go.GetComponentInChildren<PlayerBoonBridge>(true);
                if (bridge != null) break;
            }

            var s = new SerializedObject(service);
            Set(s, "_config", AssetDatabase.LoadAssetAtPath<Object>(BoonConfigPath));
            Set(s, "_bridge", bridge);
            s.ApplyModifiedPropertiesWithoutUndo();
            if (bridge == null) Debug.LogWarning(Tag + "No PlayerBoonBridge in scene " + scene.name + "; BoonService._bridge left empty.");

            if (FindRoot(scene, "BoonSelectionScreen") == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoonScreenPath);
                if (prefab != null) ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).name = "BoonSelectionScreen";
                else Debug.LogWarning(Tag + "BoonSelectionScreen prefab missing; run Tools/Setup/Build Boon UI.");
            }

            AudioSceneSetup.AddTo(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log(Tag + "Run systems wired in scene " + scene.name);
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == name) return go;
            return null;
        }

        private static void Set(SerializedObject so, string field, Object value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogError(Tag + "Field not found: " + so.targetObject.GetType().Name + "." + field); return; }
            p.objectReferenceValue = value;
        }
    }
}
