using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Tools/Setup/Build Run Scene: copies Test_Combat (Systems, Lighting, Camera, Player, HUD, EventSystem), removes the test arena
    /// and adds RunDirector, RoomLoader, confiner, ScreenTransition, ambient particles, the forest volume profile and the audio stack.
    /// Run "Build Forest Rooms" first (the biome asset must exist).
    /// </summary>
    public static class RunSceneBuilder
    {
        private const string LogTag = "[RunScene] ";
        private const string Root = "Assets/_Project";
        private const string CombatScenePath = Root + "/Scenes/Test_Combat.unity";
        private const string RunScenePath = Root + "/Scenes/Run.unity";
        private const string BiomePath = Root + "/Data/Biomes/Biome_Curukorman.asset";
        private const string VolumePath = Root + "/Settings/Volume_Forest.asset";
        private const string ParticleMatPath = Root + "/Art/Materials/mat_vfx_particle.mat";
        private const string BoonScreenPath = Root + "/Prefabs/UI/BoonSelectionScreen.prefab";

        private const int TransitionSortOrder = 500;
        private const float ConfinerDamping = 0.4f;

        private static int _errors;

        private static void Fail(string message)
        {
            _errors++;
            Debug.LogError(LogTag + message);
        }

        [MenuItem("Tools/Setup/Build Run Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError(LogTag + "Exit Play Mode first."); return; }
            if (AssetDatabase.LoadMainAssetAtPath(CombatScenePath) == null) { Debug.LogError(LogTag + "Test_Combat missing; run Tools/Setup/Build Test Combat Scene first."); return; }
            if (AssetDatabase.LoadMainAssetAtPath(BiomePath) == null) { Debug.LogError(LogTag + "Biome asset missing; run Tools/Setup/Build Forest Rooms first: " + BiomePath); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            _errors = 0;
            try
            {
                // Leave any scene that could be the target before the copy replaces its file; load assets after the switch.
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (AssetDatabase.LoadMainAssetAtPath(RunScenePath) != null) AssetDatabase.DeleteAsset(RunScenePath);
                if (!AssetDatabase.CopyAsset(CombatScenePath, RunScenePath)) { Debug.LogError(LogTag + "Could not copy " + CombatScenePath); return; }
                AssetDatabase.Refresh();
                Scene scene = EditorSceneManager.OpenScene(RunScenePath, OpenSceneMode.Single);

                RemoveTestContent(scene);
                BuildRun(scene);
                AudioSceneSetup.AddTo(scene);
                var boon = AssetDatabase.LoadAssetAtPath<GameObject>(BoonScreenPath);
                if (boon != null && FindRoot(scene, "BoonSelectionScreen") == null)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(boon, scene);
                    inst.name = "BoonSelectionScreen";
                }
                else if (boon == null) Debug.LogWarning(LogTag + "BoonSelectionScreen prefab not found; skipped.");

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, RunScenePath);
                RegisterInBuildSettings();
                AssetDatabase.SaveAssets();
                if (_errors == 0) Debug.Log(LogTag + "Run scene built: " + RunScenePath);
                else Debug.LogWarning(LogTag + "Finished with " + _errors + " problem(s). See errors above.");
            }
            catch (Exception e)
            {
                Debug.LogError(LogTag + "Build failed: " + e);
            }
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects()) if (root.name == name) return root;
            return null;
        }

        private static void RemoveTestContent(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == "World" || root.name.StartsWith("TrainingDummy", StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(root);
        }

        private static GameObject NewRoot(Scene scene, string name)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }

        private static GameObject NewChild(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void BuildRun(Scene scene)
        {
            // Assets first, scene objects second.
            var biome = AssetDatabase.LoadAssetAtPath<BiomeDefinition>(BiomePath);
            VolumeProfile profile = EnsureVolumeProfile();
            var particleMat = AssetDatabase.LoadAssetAtPath<Material>(ParticleMatPath);
            if (particleMat == null) Fail("Particle material missing: " + ParticleMatPath);

            GameObject systems = FindRoot(scene, "Systems");
            GameObject lighting = FindRoot(scene, "Lighting");
            GameObject cameraRoot = FindRoot(scene, "Camera");
            GameObject player = FindRoot(scene, "Player");
            if (systems == null || lighting == null || cameraRoot == null || player == null)
            {
                Fail("Test_Combat is missing Systems/Lighting/Camera/Player roots.");
                return;
            }

            Light2D globalLight = lighting.GetComponentInChildren<Light2D>(true);
            if (globalLight != null)
            {
                globalLight.color = biome.GlobalLightColor;
                globalLight.intensity = biome.GlobalLightIntensity;
            }
            else Fail("Global Light 2D not found.");
            Volume volume = lighting.GetComponentInChildren<Volume>(true);
            if (volume != null) volume.sharedProfile = profile; else Fail("Global Volume not found.");

            var cmTransform = cameraRoot.transform.Find("CM Player");
            var cm = cmTransform != null ? cmTransform.GetComponent<CinemachineCamera>() : null;
            if (cm == null) { Fail("CM Player (CinemachineCamera) not found."); return; }
            var confiner = cm.gameObject.GetComponent<CinemachineConfiner2D>();
            if (confiner == null) confiner = cm.gameObject.AddComponent<CinemachineConfiner2D>();
            ContentUtil.Set(confiner, "Damping", ConfinerDamping);

            if (systems.GetComponentInChildren<PlayerTargetTracker>(true) == null)
                NewChild(systems.transform, "PlayerTargetTracker").AddComponent<PlayerTargetTracker>();

            var director = NewChild(systems.transform, "RunDirector").AddComponent<RunDirector>();
            ContentUtil.Set(director, "_biomes", new[] { biome });
            ContentUtil.Set(director, "_startOnStart", true);

            GameObject rooms = NewRoot(scene, "Rooms");
            ScreenTransition transition = BuildTransition(scene);

            var loader = NewChild(systems.transform, "RoomLoader").AddComponent<RoomLoader>();
            ContentUtil.Set(loader, "_roomParent", rooms.transform);
            ContentUtil.Set(loader, "_player", player.transform);
            ContentUtil.Set(loader, "_confiner", confiner);
            ContentUtil.Set(loader, "_virtualCamera", cm);
            ContentUtil.Set(loader, "_globalLight", globalLight);
            ContentUtil.Set(loader, "_transition", transition);

            Transform mainCam = cameraRoot.transform.Find("Main Camera");
            BuildAmbient(scene, mainCam, particleMat);
        }

        // ------------------------------------------------------------------ transition canvas

        private static ScreenTransition BuildTransition(Scene scene)
        {
            GameObject canvasGo = NewRoot(scene, "ScreenTransition");
            var canvasRect = canvasGo.AddComponent<RectTransform>();
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = TransitionSortOrder;
            canvasGo.AddComponent<CanvasScaler>();

            var wipeGo = new GameObject("Wipe", typeof(RectTransform), typeof(Image));
            wipeGo.transform.SetParent(canvasGo.transform, false);
            var wipe = wipeGo.GetComponent<RectTransform>();
            wipe.anchorMin = wipe.anchorMax = wipe.pivot = new Vector2(0.5f, 0.5f);
            var image = wipeGo.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;

            var transition = canvasGo.AddComponent<ScreenTransition>();
            ContentUtil.Set(transition, "_canvasRect", canvasRect);
            ContentUtil.Set(transition, "_wipe", wipe);
            return transition;
        }

        // ------------------------------------------------------------------ atmosphere

        private static VolumeProfile EnsureVolumeProfile()
        {
            ContentUtil.EnsureFolder(System.IO.Path.GetDirectoryName(VolumePath));
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumePath);
            }
            Bloom bloom = EnsureOverride<Bloom>(profile);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.6f);
            Vignette vignette = EnsureOverride<Vignette>(profile);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.4f);
            ColorAdjustments color = EnsureOverride<ColorAdjustments>(profile);
            color.colorFilter.Override(new Color(1f, 0.96f, 0.88f));
            color.saturation.Override(12f);
            color.contrast.Override(6f);
            ChromaticAberration chroma = EnsureOverride<ChromaticAberration>(profile);
            chroma.intensity.Override(0f);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static T EnsureOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T component))
            {
                component = profile.Add<T>(false);
                component.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            component.active = true;
            EditorUtility.SetDirty(component);
            return component;
        }

        private static void BuildAmbient(Scene scene, Transform camera, Material mat)
        {
            GameObject root = NewRoot(scene, "AmbientParticles");
            var follow = root.AddComponent<AmbientParticles>();
            ContentUtil.Set(follow, "_target", camera);
            MakeFireflies(root.transform, mat);
            MakeLeaves(root.transform, mat);
        }

        private static ParticleSystem NewSystem(Transform parent, string name, Material mat, int order)
        {
            GameObject go = NewChild(parent, name);
            var ps = go.AddComponent<ParticleSystem>();
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            ContentUtil.SetSorting(r, SortingLayers.Vfx, order);
            return ps;
        }

        private static Gradient FadeGradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        private static void MakeFireflies(Transform parent, Material mat)
        {
            ParticleSystem ps = NewSystem(parent, "Fireflies", mat, 5);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.45f, 1f), new Color(0.7f, 1f, 0.4f, 1f));
            var emission = ps.emission;
            emission.rateOverTime = 4f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(32f, 18f, 1f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.7f;
            noise.frequency = 0.35f;
            noise.scrollSpeed = 0.3f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(FadeGradient());
            ps.Play();
        }

        private static void MakeLeaves(Transform parent, Material mat)
        {
            ParticleSystem ps = NewSystem(parent, "Leaves", mat, 6);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.62f, 0.25f, 1f), new Color(0.78f, 0.55f, 0.2f, 1f));
            var emission = ps.emission;
            emission.rateOverTime = 2f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 20f, 1f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.7f, -0.2f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(FadeGradient());
            ps.Play();
        }

        // ------------------------------------------------------------------ build settings

        private static void RegisterInBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(RunScenePath, true) };
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (s.path == RunScenePath) continue;
                if (s.path.Replace('\\', '/').Contains("/_Legacy/")) continue;
                list.Add(s);
            }
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
