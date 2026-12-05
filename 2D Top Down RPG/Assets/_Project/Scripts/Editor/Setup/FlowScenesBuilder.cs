using System;
using System.Collections.Generic;
using System.Reflection;
using EmberWick.Roguelite.Composition;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using EmberWick.Roguelite.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Builds the game flow scenes: Boot (GameFlow root, transition canvas, persistent EventSystem/AudioListener/audio), Hub
    /// (copy of Test_Combat with a placeholder room floor, altar, run gate, NPC), and wires Run and MainMenu (session
    /// controller, SceneSystemsGuard). Registers all scenes in Build Settings. Idempotent: Boot and Hub are rebuilt from scratch.
    /// </summary>
    public static class FlowScenesBuilder
    {
        private const string LogTag = "[FlowScenes] ";
        private const string Root = "Assets/_Project";
        private const string ScenesDir = Root + "/Scenes";
        private const string BootPath = ScenesDir + "/Boot.unity";
        private const string MainMenuPath = ScenesDir + "/MainMenu.unity";
        private const string HubPath = ScenesDir + "/Hub.unity";
        private const string RunPath = ScenesDir + "/Run.unity";
        private const string CombatPath = ScenesDir + "/Test_Combat.unity";
        private const string WavesPath = ScenesDir + "/Test_Waves.unity";
        private const string MetaConfigPath = Root + "/Data/Meta/MetaConfig_Default.asset";
        private const string BoonConfigPath = Root + "/Data/Boons/BoonConfig_Default.asset";
        private const string FeelPath = Root + "/Data/Feel/FeelSettings_Default.asset";
        private const string InputActionsPath = Root + "/Settings/Input/EmberWickControls.inputactions";
        private const string RoomStartPath = Root + "/Prefabs/Rooms/Forest/Room_Forest_Start.prefab";
        private const string HubHudPrefabPath = Root + "/Prefabs/UI/HubHud.prefab";
        private const string AltarPrefabPath = Root + "/Prefabs/UI/AltarScreen.prefab";
        private const string PixelPath = Root + "/Art/VFX/vfx_pixel_1x1.png";

        private const string GuardName = "SceneGuard";
        private const int TransitionSortOrder = 1000;
        private const float TriggerRadius = 1.3f;
        // Dungeon gate trigger: the whole opening (gate width) plus one tile in front and the inner passage (~2.5 tiles deep + margin).
        private const float GateTriggerWidth = 3.4f;
        private const float GateTriggerDepth = 4.6f;
        private const float GateTriggerOffsetY = -0.4f; // covers the opening plus the threshold tile in front of it
        private const float GatePromptOffsetY = 0.4f;
        private const float MarkerScale = 1.5f;

        private static int _errors;

        [MenuItem("Tools/Setup/Build Game Flow Scenes")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError(LogTag + "Exit Play Mode first."); return; }
            string missing = FirstMissingAsset();
            if (missing != null) { Debug.LogError(LogTag + "Missing prerequisite (run its builder first): " + missing); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            _errors = 0;
            try
            {
                BuildBoot();
                BuildHub();
                ConfigureRun();
                ConfigureMainMenu();
                RegisterBuildSettings();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                if (_errors == 0) Debug.Log(LogTag + "Game flow scenes ready. Start Play from Boot.unity.");
                else Debug.LogWarning(LogTag + "Finished with " + _errors + " problem(s). See errors above.");
            }
            catch (Exception e)
            {
                Debug.LogError(LogTag + "Build failed: " + e);
            }
        }

        private static string FirstMissingAsset()
        {
            string[] required = { CombatPath, RunPath, MainMenuPath, MetaConfigPath, BoonConfigPath, FeelPath, InputActionsPath, RoomStartPath, HubHudPrefabPath, AltarPrefabPath };
            for (int i = 0; i < required.Length; i++)
                if (AssetDatabase.LoadMainAssetAtPath(required[i]) == null) return required[i];
            return null;
        }

        // ------------------------------------------------------------------ Boot

        private static void BuildBoot()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var metaConfig = AssetDatabase.LoadAssetAtPath<MetaConfig>(MetaConfigPath);
            var feel = AssetDatabase.LoadAssetAtPath<FeelSettings>(FeelPath);

            var flowGo = new GameObject("GameFlow");
            var save = flowGo.AddComponent<SaveService>();
            Set(save, "_config", metaConfig);
            var input = flowGo.AddComponent<InputService>();
            var inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            Set(input, "_actions", inputActions);
            ScreenTransition transition = BuildTransition(flowGo.transform);
            var flow = flowGo.AddComponent<GameFlowController>();
            Set(flow, "_save", save);
            Set(flow, "_config", metaConfig);
            Set(flow, "_transition", transition);
            Set(flow, "_input", input);
            Set(flow, "_autoStart", true);
            Set(flowGo.AddComponent<FeelSettingsBinder>(), "_feel", feel);
            flowGo.AddComponent<AudioSettingsBinder>();

            BuildEventSystem(flowGo.transform);
            var listenerGo = new GameObject("AudioListener", typeof(AudioListener));
            listenerGo.transform.SetParent(flowGo.transform, false);

            AudioSceneSetup.AddTo(scene, string.Empty);
            EditorSceneManager.SaveScene(scene, BootPath);
            Debug.Log(LogTag + "Boot built: " + BootPath);
        }

        private static ScreenTransition BuildTransition(Transform parent)
        {
            var canvasGo = new GameObject("ScreenTransition", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = TransitionSortOrder;

            var wipeGo = new GameObject("Wipe", typeof(RectTransform), typeof(Image));
            wipeGo.transform.SetParent(canvasGo.transform, false);
            var wipe = wipeGo.GetComponent<RectTransform>();
            wipe.anchorMin = wipe.anchorMax = wipe.pivot = new Vector2(0.5f, 0.5f);
            var image = wipeGo.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;

            var transition = canvasGo.AddComponent<ScreenTransition>();
            Set(transition, "_canvasRect", canvasGo.GetComponent<RectTransform>());
            Set(transition, "_wipe", wipe);
            return transition;
        }

        private static void BuildEventSystem(Transform parent)
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.transform.SetParent(parent, false);
            var module = go.AddComponent<InputSystemUIInputModule>();
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (actions == null) { Fail("Input actions missing: " + InputActionsPath); return; }
            module.actionsAsset = actions;
            module.point = FindUiReference("Point");
            module.leftClick = FindUiReference("Click");
            module.scrollWheel = FindUiReference("ScrollWheel");
            module.move = FindUiReference("Navigate");
            module.submit = FindUiReference("Submit");
            module.cancel = FindUiReference("Cancel");
            module.deselectOnBackgroundClick = false;
        }

        private static InputActionReference FindUiReference(string actionName)
        {
            foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(InputActionsPath))
            {
                if (o is InputActionReference r && r.action != null && r.action.actionMap != null
                    && r.action.actionMap.name == "UI" && r.action.name == actionName)
                    return r;
            }
            Fail("InputActionReference not found: UI/" + actionName);
            return null;
        }

        // ------------------------------------------------------------------ Hub

        private static void BuildHub()
        {
            // Leave any scene that could be replaced before the file is overwritten.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (AssetDatabase.LoadMainAssetAtPath(HubPath) != null) AssetDatabase.DeleteAsset(HubPath);
            if (!AssetDatabase.CopyAsset(CombatPath, HubPath)) { Fail("Could not copy " + CombatPath); return; }
            AssetDatabase.Refresh();
            Scene scene = EditorSceneManager.OpenScene(HubPath, OpenSceneMode.Single);

            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name.StartsWith("TrainingDummy") || go.name == "World") UnityEngine.Object.DestroyImmediate(go);
            }

            var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RoomStartPath);
            var room = (GameObject)PrefabUtility.InstantiatePrefab(roomPrefab, scene);
            room.name = "HubRoom";
            room.transform.position = Vector3.zero;
            // Player starts at the room's spawn point, not on the camp fire at the origin.
            RoomController spawnSource = room.GetComponentInChildren<RoomController>(true);
            GameObject hubPlayer = FindRoot(scene, "Player");
            if (spawnSource != null && hubPlayer != null) hubPlayer.transform.position = spawnSource.PlayerSpawnPosition;
            RoomController controller = room.GetComponentInChildren<RoomController>(true);
            if (controller != null) controller.enabled = false;
            else Debug.LogWarning(LogTag + "No RoomController found on " + RoomStartPath);
            OpenHubGate(room);
            ApplyForestLight(scene);

            var hud = InstantiateUi(scene, HubHudPrefabPath, "HubHud");
            BoonUiBuilder.AddPromptTo(hud); // "[E] Zindana İn" / altar / NPC bubbles (HubInteractable raises InteractPromptEvent)
            var altar = InstantiateUi(scene, AltarPrefabPath, "AltarScreen");
            var presenters = new GameObject("HubPresenters");
            SceneManager.MoveGameObjectToScene(presenters, scene);
            var hudPresenter = presenters.AddComponent<HubHudPresenter>();
            Set(hudPresenter, "_view", hud != null ? hud.GetComponent<HubHudView>() : null);
            var ambience = presenters.AddComponent<AmbienceDirector>();
            Set(ambience, "_ambienceId", "amb_hub_fire");
            var altarPresenter = presenters.AddComponent<AltarPresenter>();
            Set(altarPresenter, "_view", altar != null ? altar.GetComponent<AltarScreenView>() : null);

            BuildInteractables(scene, altarPresenter);
            MenuUiBuilder.AssignHubNpcPortrait(); // Külbaba dialogue portrait (open scene = Hub)
            MenuUiBuilder.AddTo(scene);
            EnsureGuard(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log(LogTag + "Hub built: " + HubPath);
        }

        private static GameObject InstantiateUi(Scene scene, string path, string rootName)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Fail("Prefab missing: " + path); return null; }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = rootName;
            return instance;
        }

        private static void BuildInteractables(Scene scene, AltarPresenter altarPresenter)
        {
            var root = new GameObject("HubInteractables");
            SceneManager.MoveGameObjectToScene(root, scene);
            var pixel = AssetDatabase.LoadAssetAtPath<Sprite>(PixelPath);

            // Altar of Power
            HubInteractable altar = NewInteractable(root.transform, "Altar", MarkerPos(scene, "AltarSpot", new Vector3(-5f, 3f, 0f)), Color.white, null, "[E] Güç Sunağı");
            UnityEventTools.AddVoidPersistentListener(EventOf(altar), altarPresenter.Open);
            EditorUtility.SetDirty(altar);

            // Run gate: the north castle gate of the hub room. The trigger covers the whole opening and its inner passage.
            Vector3 gatePos = FindHubGateMouth(scene, MarkerPos(scene, "RunGateSpot", new Vector3(0.5f, 9f, 0f)));
            HubInteractable gate = NewInteractable(root.transform, "RunGate", gatePos, Color.white, null, "[E] Zindana İn",
                new Vector2(GateTriggerWidth, GateTriggerDepth), new Vector2(0f, GateTriggerOffsetY));
            Set(gate, "_promptOffset", new Vector3(0f, GatePromptOffsetY, 0f));
            var runGate = gate.gameObject.AddComponent<HubRunGate>();
            UnityEventTools.AddVoidPersistentListener(EventOf(gate), runGate.StartRun);
            EditorUtility.SetDirty(gate);

            // NPC: Külbaba (GDD 10.4)
            HubInteractable npc = NewInteractable(root.transform, "Npc_Kulbaba", MarkerPos(scene, "NpcSpot_A", new Vector3(0f, -4f, 0f)), Color.white, BuildNpcSprite(), "[E] Konuş");
            var dialogue = npc.gameObject.AddComponent<HubNpcDialogue>();
            var so = new SerializedObject(dialogue);
            so.FindProperty("_speaker").stringValue = "Külbaba";
            so.FindProperty("_speakerColor").colorValue = new Color(0.95f, 0.78f, 0.45f);
            SerializedProperty lines = so.FindProperty("_lines");
            string[] texts =
            {
                "Yine kırmışsın. Yağlayıp geri vereceğim, ama canın benden değil.",
                "Balta mı? Tamam. Ama kolun yetmezse benden sorma.",
                "Yay iyi silah, korkaklara."
            };
            lines.arraySize = texts.Length;
            for (int i = 0; i < texts.Length; i++) lines.GetArrayElementAtIndex(i).stringValue = texts[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddVoidPersistentListener(EventOf(npc), dialogue.Speak);
            EditorUtility.SetDirty(npc);
        }

        /// <summary>The north DoorSocket of the hub room becomes a permanently open archway (no thorns, no blocker, no pedestal).</summary>
        private static void OpenHubGate(GameObject room)
        {
            foreach (DoorSocket socket in room.GetComponentsInChildren<DoorSocket>(true))
            {
                if (!socket.name.Contains("North") || socket.Door == null) continue;
                // Serialized write records a prefab override; DoorView.Awake applies the open archway at runtime.
                var so = new SerializedObject(socket.Door);
                SerializedProperty open = so.FindProperty("_alwaysOpen");
                if (open == null) { Fail("DoorView has no _alwaysOpen field."); return; }
                open.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                return;
            }
            Debug.LogWarning(LogTag + "North DoorSocket not found in the hub room; the run gate keeps the marker position.");
        }

        private static Vector3 FindHubGateMouth(Scene scene, Vector3 fallback)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (DoorSocket socket in root.GetComponentsInChildren<DoorSocket>(true))
                    if (socket.name.Contains("North")) return socket.transform.position;
            return fallback;
        }

        /// <summary>Hub uses the forest biome light (art direction: slightly dim, 0.75) like the Run scene.</summary>
        private static void ApplyForestLight(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (UnityEngine.Rendering.Universal.Light2D light in root.GetComponentsInChildren<UnityEngine.Rendering.Universal.Light2D>(true))
                {
                    if (light.lightType != UnityEngine.Rendering.Universal.Light2D.LightType.Global) continue;
                    light.color = ForestRoomsBuilder.ForestGlobalLightColor;
                    light.intensity = ForestRoomsBuilder.ForestGlobalLightIntensity;
                    EditorUtility.SetDirty(light);
                }
        }

        private static HubInteractable NewInteractable(Transform parent, string name, Vector3 position, Color tint, Sprite pixel, string prompt,
            Vector2 boxSize = default, Vector2 boxOffset = default)
        {
            var go = new GameObject(name) { layer = GameLayers.Interactable };
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            if (pixel != null)
            {
                // Real character/prop art only (ART_DIRECTION §1): no tinted pixel placeholders.
                var marker = new GameObject("Visual");
                marker.transform.SetParent(go.transform, false);
                var sr = marker.AddComponent<SpriteRenderer>();
                sr.sprite = pixel;
                sr.color = tint;
                sr.sortingLayerName = SortingLayers.Entities;
            }

            if (boxSize != Vector2.zero)
            {
                var box = go.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = boxSize;
                box.offset = boxOffset;
            }
            else
            {
                var trigger = go.AddComponent<CircleCollider2D>();
                trigger.isTrigger = true;
                trigger.radius = TriggerRadius;
            }

            var interactable = go.AddComponent<HubInteractable>();
            Set(interactable, "_promptText", prompt);
            return interactable;
        }

        private static UnityEvent EventOf(HubInteractable interactable)
        {
            FieldInfo field = typeof(HubInteractable).GetField("_onInteract", BindingFlags.NonPublic | BindingFlags.Instance);
            return (UnityEvent)field.GetValue(interactable);
        }

        // ------------------------------------------------------------------ Run / MainMenu

        private static void ConfigureRun()
        {
            Scene scene = EditorSceneManager.OpenScene(RunPath, OpenSceneMode.Single);
            GameObject systems = FindRoot(scene, "Systems");
            GameObject player = FindRoot(scene, "Player");
            if (systems == null || player == null) { Fail("Run.unity lacks Systems/Player roots; run Tools/Setup/Build Run Scene."); return; }

            RunDirector director = systems.GetComponentInChildren<RunDirector>(true);
            if (director == null) { Fail("RunDirector missing in Run.unity."); return; }
            Set(director, "_startOnStart", false);

            GameplayWiring.AddRunSystems(scene);
            MenuUiBuilder.AddTo(scene);
            EnsureAmbience(systems, "amb_forest");

            var session = systems.GetComponentInChildren<RunSessionController>(true);
            if (session == null)
            {
                var child = new GameObject("RunSession");
                child.transform.SetParent(systems.transform, false);
                session = child.AddComponent<RunSessionController>();
            }
            Set(session, "_director", director);
            Set(session, "_player", player.GetComponentInChildren<PlayerBoonBridge>(true));
            Set(session, "_health", player.GetComponentInChildren<Health>(true));
            Set(session, "_boons", AssetDatabase.LoadAssetAtPath<BoonConfig>(BoonConfigPath));
            Set(session, "_config", AssetDatabase.LoadAssetAtPath<MetaConfig>(MetaConfigPath));

            EnsureGuard(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log(LogTag + "Run wired: " + RunPath);
        }

        private static void ConfigureMainMenu()
        {
            Scene scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
            EnsureGuard(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log(LogTag + "MainMenu guarded: " + MainMenuPath);
        }

        private static void EnsureGuard(Scene scene)
        {
            GameObject guard = FindRoot(scene, GuardName);
            if (guard == null)
            {
                guard = new GameObject(GuardName);
                SceneManager.MoveGameObjectToScene(guard, scene);
            }
            if (guard.GetComponent<SceneSystemsGuard>() == null) guard.AddComponent<SceneSystemsGuard>();
        }

        // ------------------------------------------------------------------ build settings

        private static void RegisterBuildSettings()
        {
            string[] ordered = { BootPath, MainMenuPath, HubPath, RunPath, CombatPath, WavesPath };
            var list = new List<EditorBuildSettingsScene>();
            var seen = new HashSet<string>();
            for (int i = 0; i < ordered.Length; i++)
            {
                if (AssetDatabase.LoadMainAssetAtPath(ordered[i]) == null) { Debug.LogWarning(LogTag + "Scene missing, not registered: " + ordered[i]); continue; }
                list.Add(new EditorBuildSettingsScene(ordered[i], true));
                seen.Add(ordered[i]);
            }
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                string path = s.path.Replace('\\', '/');
                if (seen.Contains(path) || path.Contains("/_Legacy/")) continue;
                list.Add(s);
            }
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ------------------------------------------------------------------ helpers

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == name) return go;
            return null;
        }

        private static void Fail(string message)
        {
            _errors++;
            Debug.LogError(LogTag + message);
        }

        private static void Set(UnityEngine.Object target, string field, object value)
        {
            if (target == null) { Fail("Cannot set '" + field + "' on a null target."); return; }
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Fail(target.GetType().Name + " has no serialized field '" + field + "'."); return; }
            switch (value)
            {
                case null: p.objectReferenceValue = null; break;
                case UnityEngine.Object o:
                    p.objectReferenceValue = o;
                    if (p.objectReferenceValue != o) { Fail(target.GetType().Name + "." + field + ": not assignable."); return; }
                    break;
                case bool b: p.boolValue = b; break;
                case string s: p.stringValue = s; break;
                case Vector3 v3: p.vector3Value = v3; break;
                default: Fail(target.GetType().Name + "." + field + ": unsupported value type."); return;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureAmbience(GameObject host, string id)
        {
            var director = host.GetComponentInChildren<AmbienceDirector>(true) ?? host.AddComponent<AmbienceDirector>();
            var so = new SerializedObject(director);
            so.FindProperty("_ambienceId").stringValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private const string NpcPackDir = "Assets/New Assets/Monster_Pack_Free_Character/Monster Pack Character (Free)/Idle/";
        private const string NpcSpritePath = "Assets/_Project/Art/Characters/Npc/npc_kulbaba_idle_s.png";
        private const int NpcCell = 128;

        /// <summary>World position of a named marker inside the hub room (Room_Forest_Start markers), or fallback.</summary>
        private static Vector3 MarkerPos(Scene scene, string marker, Vector3 fallback)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == marker) return t.position;
            Debug.LogWarning(LogTag + "Hub marker '" + marker + "' not found; using fallback position.");
            return fallback;
        }

        /// <summary>Külbaba the smith: Monster Pack Free character idle (facing down) with beard/hair/armour layers composited.</summary>
        private static Sprite BuildNpcSprite()
        {
            string[] layers =
            {
                "Character_Idle.png", "Equipment/Character_Idle_Leggings.png", "Equipment/Character_Idle_Boots.png",
                "Equipment/Character_Idle_Chestplate.png", "Equipment/Character_Idle_Gloves.png",
                "Equipment/Character_Idle_Hair.png", "Equipment/Character_Idle_Beard.png"
            };
            var cell = new Color32[NpcCell * NpcCell];
            foreach (string layer in layers)
            {
                string full = System.IO.Path.Combine(Application.dataPath, "..", NpcPackDir + layer);
                if (!System.IO.File.Exists(full)) { Debug.LogWarning(LogTag + "NPC layer missing: " + layer); continue; }
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(System.IO.File.ReadAllBytes(full));
                // Top-left cell = first idle frame of the "down" row.
                Color32[] px = tex.GetPixels32();
                int top = tex.height - NpcCell;
                for (int y = 0; y < NpcCell; y++)
                    for (int x = 0; x < NpcCell; x++)
                    {
                        Color32 c = px[(top + y) * tex.width + x];
                        if (c.a > 0) cell[y * NpcCell + x] = c;
                    }
                UnityEngine.Object.DestroyImmediate(tex);
            }
            int minX = NpcCell, minY = NpcCell, maxX = -1, maxY = -1;
            for (int y = 0; y < NpcCell; y++)
                for (int x = 0; x < NpcCell; x++)
                    if (cell[y * NpcCell + x].a > 0) { minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); }
            if (maxX < 0) return null;
            const int pad = 1;
            minX = Mathf.Max(0, minX - pad); minY = Mathf.Max(0, minY - pad); maxX = Mathf.Min(NpcCell - 1, maxX + pad); maxY = Mathf.Min(NpcCell - 1, maxY + pad);
            int w = maxX - minX + 1, h = maxY - minY + 1;
            var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var outPx = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) outPx[y * w + x] = cell[(minY + y) * NpcCell + minX + x];
            outTex.SetPixels32(outPx);
            string outFull = System.IO.Path.Combine(Application.dataPath, "..", NpcSpritePath);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(outFull));
            System.IO.File.WriteAllBytes(outFull, outTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(outTex);
            AssetDatabase.ImportAsset(NpcSpritePath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Sprite>(NpcSpritePath);
        }
    }
}
