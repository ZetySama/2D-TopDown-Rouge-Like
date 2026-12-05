using System.IO;
using EmberWick.Roguelite.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Builds MainMenu.unity (camera, event system, Splash / MainMenu / SlotSelect / Settings / Credits canvases and the
    /// MainMenuController) plus the prefabs SettingsScreen, HubHud and AltarScreen. Idempotent: overwrites its outputs.
    /// Services are NOT placed in the scene (Boot provides them).
    /// </summary>
    public static class MainMenuBuilder
    {
        private const string SceneDir = "Assets/_Project/Scenes";
        private const string ScenePath = SceneDir + "/MainMenu.unity";
        private const string PrefabDir = "Assets/_Project/Prefabs/UI";
        private const string SettingsPrefabPath = PrefabDir + "/SettingsScreen.prefab";
        private const string HubHudPrefabPath = PrefabDir + "/HubHud.prefab";
        private const string AltarPrefabPath = PrefabDir + "/AltarScreen.prefab";
        private const string FontPath = "Assets/_Project/Art/Fonts/BoldPixelsTR SDF.asset";
        private const string PanelPath = "Assets/_Project/Art/UI/Panels/ui_panel_dark.png";
        private const string PixelPath = "Assets/_Project/Art/VFX/vfx_pixel_1x1.png";
        private const string InputActionsPath = "Assets/_Project/Settings/Input/EmberWickControls.inputactions";

        private const int OrderMenu = 10;
        private const int OrderSlots = 20;
        private const int OrderCredits = 30;
        private const int OrderSettings = 40;
        private const int OrderAltar = 45;
        private const int OrderHubHud = 5;
        private const int OrderSplash = 100;

        [MenuItem("Tools/Setup/Build Menu Scenes")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Application.dataPath + SceneDir.Substring("Assets".Length));
            Directory.CreateDirectory(Application.dataPath + PrefabDir.Substring("Assets".Length));

            MainMenuTheme theme = LoadTheme();
            GameObject settingsPrefab = BuildViewPrefab<SettingsView>(SettingsPrefabPath, "SettingsScreen", theme, OrderSettings);
            BuildViewPrefab<AltarScreenView>(AltarPrefabPath, "AltarScreen", theme, OrderAltar);
            BuildHubHudPrefab(theme);
            BuildScene(theme, settingsPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MainMenuBuilder] Built " + ScenePath + ", " + SettingsPrefabPath + ", " + HubHudPrefabPath + ", " + AltarPrefabPath);
        }

        private static MainMenuTheme LoadTheme()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var panel = AssetDatabase.LoadAssetAtPath<Sprite>(PanelPath);
            var pixel = AssetDatabase.LoadAssetAtPath<Sprite>(PixelPath);
            if (font == null) Debug.LogWarning("[MainMenuBuilder] Missing font " + FontPath);
            if (panel == null) Debug.LogWarning("[MainMenuBuilder] Missing panel sprite " + PanelPath + " (run Tools/Setup/Build Boon UI first). Flat colours will be used.");
            if (pixel == null) Debug.LogWarning("[MainMenuBuilder] Missing pixel sprite " + PixelPath);
            return new MainMenuTheme(font, panel, pixel);
        }

        // ---- Prefabs --------------------------------------------------------------------

        private static GameObject BuildViewPrefab<T>(string path, string name, MainMenuTheme theme, int order) where T : MainMenuScreenBase
        {
            var go = new GameObject(name, typeof(RectTransform));
            try
            {
                var view = go.AddComponent<T>();
                view.SetTheme(theme, order);
                view.Build();
                return PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static void BuildHubHudPrefab(MainMenuTheme theme)
        {
            var go = new GameObject("HubHud", typeof(RectTransform));
            try
            {
                var view = go.AddComponent<HubHudView>();
                view.SetTheme(theme, OrderHubHud);
                view.Build();
                PrefabUtility.SaveAsPrefabAsset(go, HubHudPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        // ---- Scene ----------------------------------------------------------------------

        private static void BuildScene(MainMenuTheme theme, GameObject settingsPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.078f, 0.063f, 0.102f, 1f);
            cam.orthographic = true;

            BuildEventSystem();

            var splash = CreateView<SplashView>("Splash", theme, OrderSplash);
            var menu = CreateView<MainMenuView>("MainMenu", theme, OrderMenu);
            var slots = CreateView<SlotSelectView>("SlotSelect", theme, OrderSlots);
            var credits = CreateView<CreditsView>("Credits", theme, OrderCredits);
            var settingsGo = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab);
            settingsGo.name = "Settings";
            var settings = settingsGo.GetComponent<SettingsView>();

            var controllerGo = new GameObject("MainMenuController");
            var controller = controllerGo.AddComponent<MainMenuController>();
            var so = new SerializedObject(controller);
            so.FindProperty("_splash").objectReferenceValue = splash;
            so.FindProperty("_menu").objectReferenceValue = menu;
            so.FindProperty("_slots").objectReferenceValue = slots;
            so.FindProperty("_settings").objectReferenceValue = settings;
            so.FindProperty("_credits").objectReferenceValue = credits;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static T CreateView<T>(string name, MainMenuTheme theme, int order) where T : MainMenuScreenBase
        {
            var go = new GameObject(name, typeof(RectTransform));
            var view = go.AddComponent<T>();
            view.SetTheme(theme, order);
            view.Build();
            return view;
        }

        private static void BuildEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
            var module = go.AddComponent<InputSystemUIInputModule>();
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (actions == null)
            {
                Debug.LogError("[MainMenuBuilder] Missing input actions " + InputActionsPath);
                return;
            }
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
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(InputActionsPath))
            {
                if (o is InputActionReference r && r.action != null && r.action.actionMap != null
                    && r.action.actionMap.name == "UI" && r.action.name == actionName)
                    return r;
            }
            Debug.LogError("[MainMenuBuilder] InputActionReference not found: UI/" + actionName);
            return null;
        }
    }
}
