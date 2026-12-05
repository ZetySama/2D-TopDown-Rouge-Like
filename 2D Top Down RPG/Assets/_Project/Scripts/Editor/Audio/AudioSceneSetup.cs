using EmberWick.Roguelite.Audio;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Adds the runtime audio stack (AudioService + AudioEventRouter, catalog, mixer groups) to a scene.
    /// Idempotent: an existing "Audio" root is reused. Scene builders call <see cref="AddTo"/>.
    /// </summary>
    public static class AudioSceneSetup
    {
        public const string CatalogPath = "Assets/_Project/Data/Audio/AudioCatalog.asset";
        public const string MixerPath = "Assets/_Project/Audio/EmberWickMixer.mixer";
        private const string RootName = "Audio";

        [MenuItem("Tools/Setup/Add Audio To Open Scene")]
        public static void AddToActiveScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (AddTo(scene)) EditorSceneManager.SaveScene(scene);
        }

        public static bool AddTo(Scene scene) => AddTo(scene, "amb_forest");

        public static bool AddTo(Scene scene, string ambienceId)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(CatalogPath);
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (catalog == null) Debug.LogWarning("[AudioSetup] AudioCatalog missing at " + CatalogPath + " (run the ElevenLabs generator).");
            if (mixer == null) Debug.LogWarning("[AudioSetup] Mixer missing at " + MixerPath + ".");

            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == RootName) { root = go; break; }
            if (root == null)
            {
                root = new GameObject(RootName);
                SceneManager.MoveGameObjectToScene(root, scene);
            }

            AudioService service = root.GetComponent<AudioService>();
            if (service == null) service = root.AddComponent<AudioService>();
            AudioEventRouter router = root.GetComponent<AudioEventRouter>();
            if (router == null) router = root.AddComponent<AudioEventRouter>();
            var routerSo = new SerializedObject(router);
            routerSo.FindProperty("_ambienceId").stringValue = ambienceId ?? string.Empty;
            routerSo.ApplyModifiedPropertiesWithoutUndo();

            var so = new SerializedObject(service);
            so.FindProperty("_catalog").objectReferenceValue = catalog;
            if (mixer != null)
            {
                SetGroup(so, "_sfxGroup", mixer, "SFX");
                SetGroup(so, "_uiGroup", mixer, "UI");
                SetGroup(so, "_voiceGroup", mixer, "Voice");
                SetGroup(so, "_ambienceGroup", mixer, "Ambience");
                SetGroup(so, "_musicGroup", mixer, "Music");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[AudioSetup] Audio stack ready in scene " + scene.name);
            return true;
        }

        private static void SetGroup(SerializedObject so, string field, AudioMixer mixer, string groupName)
        {
            AudioMixerGroup[] groups = mixer.FindMatchingGroups(groupName);
            AudioMixerGroup match = null;
            foreach (AudioMixerGroup g in groups)
                if (g.name == groupName) { match = g; break; }
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogError("[AudioSetup] Field not found: " + field); return; }
            p.objectReferenceValue = match;
        }
    }
}
