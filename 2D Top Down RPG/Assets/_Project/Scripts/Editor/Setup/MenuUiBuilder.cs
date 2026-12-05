using System.IO;
using EmberWick.Roguelite.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Builds BossUI.prefab (name card, boss bar, letterbox, dialogue box), PauseMenu.prefab and DeathScreen.prefab,
    /// and adds them to the open scene. Both menu items are idempotent. Reuses the panel/pixel sprites made by the HUD/Boon builders.
    /// </summary>
    public static class MenuUiBuilder
    {
        private const string PrefabDir = "Assets/_Project/Prefabs/UI";
        private const string BossPrefabPath = PrefabDir + "/BossUI.prefab";
        private const string PausePrefabPath = PrefabDir + "/PauseMenu.prefab";
        private const string DeathPrefabPath = PrefabDir + "/DeathScreen.prefab";
        private const string PixelPath = "Assets/_Project/Art/VFX/vfx_pixel_1x1.png";
        private const string FontPath = "Assets/_Project/Art/Fonts/BoldPixelsTR SDF.asset";
        private const string PanelDarkPath = "Assets/_Project/Art/UI/Panels/ui_panel_dark.png";
        private const string KulbabaPortraitPath = "Assets/_Project/Art/Characters/Npc/portrait_kulbaba.png";
        private const float ReferencePpu = 100f;
        private static readonly Vector2 DialoguePanelSize = new Vector2(400f, 78f);
        private const float DialoguePad = 8f;
        private const float DialoguePortraitFrame = 48f;
        private const float DialoguePortraitInset = 4f;
        private const float DialogueTextLeftWithPortrait = DialoguePad + DialoguePortraitFrame + 8f;
        private const float DialogueSpeakerHeight = 12f;
        private const float DialogueBodyLineSpacing = 45f;

        private const int BossSortingOrder = 40;
        private const int PauseSortingOrder = 60;
        private const int DeathSortingOrder = 70;
        private const int NameLetterSlots = 24;
        private const int NotchSlots = 6;
        private const int DeathRows = 5;

        private static readonly Vector2 ReferenceResolution = new Vector2(480f, 270f);
        private static readonly Color TextCol = Hex("#F2E8D5");
        private static readonly Color Ember = Hex("#FF7A1F");
        private static readonly Color Outline = Hex("#14101A");
        private static readonly Color Blood = Hex("#B3202A");

        private struct Art
        {
            public Sprite Pixel, Panel;
            public TMP_FontAsset Font;
        }

        [MenuItem("Tools/Setup/Build Boss & Menu UI")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(ToFullPath(PrefabDir));
            Art a = LoadAssets();
            BuildBossPrefab(a);
            BuildPausePrefab(a);
            BuildDeathPrefab(a);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MenuUiBuilder] Built " + BossPrefabPath + ", " + PausePrefabPath + ", " + DeathPrefabPath);
        }

        [MenuItem("Tools/Setup/Add Boss & Menu UI To Open Scene")]
        public static void AddToOpenScene() => AddTo(SceneManager.GetActiveScene());

        /// <summary>Instantiates the three prefabs into <paramref name="scene"/> if their roots are not there yet.</summary>
        public static void AddTo(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError("[MenuUiBuilder] No valid open scene.");
                return;
            }
            bool changed = false;
            changed |= AddPrefab(scene, BossPrefabPath, "BossUI");
            changed |= AddPrefab(scene, PausePrefabPath, "PauseMenu");
            changed |= AddPrefab(scene, DeathPrefabPath, "DeathScreen");
            if (changed) EditorSceneManager.MarkSceneDirty(scene);
        }

        private static bool AddPrefab(Scene scene, string path, string rootName)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == rootName) return false;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogWarning("[MenuUiBuilder] Missing prefab " + path + " (run Tools/Setup/Build Boss & Menu UI first).");
                return false;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = rootName;
            return true;
        }

        private static Art LoadAssets()
        {
            var a = new Art
            {
                Pixel = AssetDatabase.LoadAssetAtPath<Sprite>(PixelPath),
                Panel = AssetDatabase.LoadAssetAtPath<Sprite>(PanelDarkPath),
                Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath),
            };
            if (a.Pixel == null) Debug.LogWarning("[MenuUiBuilder] Missing sprite " + PixelPath);
            if (a.Panel == null) Debug.LogWarning("[MenuUiBuilder] Missing sprite " + PanelDarkPath + " (run Tools/Setup/Build Boon UI first).");
            if (a.Font == null) Debug.LogWarning("[MenuUiBuilder] Missing font " + FontPath);
            return a;
        }

        // ---- Boss UI ---------------------------------------------------------------------

        private static void BuildBossPrefab(Art a)
        {
            GameObject root = NewCanvas("BossUI", BossSortingOrder, false);
            try
            {
                // Letterbox (behind everything else).
                RectTransform lbRt = Stretch("Letterbox", root.transform, 0f);
                RectTransform top = Stretch("TopBar", lbRt, 0f);
                RectTransform bottom = Stretch("BottomBar", lbRt, 0f);
                Img(top, a.Pixel, Color.black, false);
                Img(bottom, a.Pixel, Color.black, false);
                top.gameObject.SetActive(false);
                bottom.gameObject.SetActive(false);
                var lb = lbRt.gameObject.AddComponent<LetterboxView>();
                Bind(lb, ("_topBar", top), ("_bottomBar", bottom));

                BuildBossBar(root.transform, a);
                BuildNameCard(root.transform, a);
                BuildDialogue(root.transform, a);
                PrefabUtility.SaveAsPrefabAsset(root, BossPrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildBossBar(Transform parent, Art a)
        {
            var barGo = new GameObject("BossBar", typeof(RectTransform), typeof(CanvasGroup), typeof(BossHealthBarView));
            var barRt = (RectTransform)barGo.transform;
            barRt.SetParent(parent, false);
            StretchFull(barRt);
            barGo.GetComponent<CanvasGroup>().blocksRaycasts = false;
            barGo.GetComponent<CanvasGroup>().alpha = 0f;

            RectTransform content = BottomRect("Content", barRt, new Vector2(300f, 30f), new Vector2(0f, 14f));
            TMP_Text nameLabel = AddText(Anchored("Name", content, new Vector2(0.5f, 1f), new Vector2(300f, 14f), new Vector2(0f, 0f)), a.Font, 9f, TextCol, TextAlignmentOptions.Center);
            RectTransform frame = Anchored("Frame", content, new Vector2(0.5f, 0f), new Vector2(304f, 14f), new Vector2(0f, 0f));
            Img(frame, a.Panel, Color.white, true);
            RectTransform bar = Stretch("Bar", frame, 2f);
            Img(Stretch("Back", bar, 0f), a.Pixel, Hex("#2A1418"), false);
            Image chip = FillImg(Stretch("Chip", bar, 0f), a.Pixel, Hex("#F2E8D5"));
            Image fill = FillImg(Stretch("Fill", bar, 0f), a.Pixel, Hex("#B3202A"));

            var notches = new Image[NotchSlots];
            for (int i = 0; i < NotchSlots; i++)
            {
                RectTransform n = Anchored("Notch" + i, bar, new Vector2(0.5f, 0.5f), new Vector2(2f, 0f), Vector2.zero);
                n.anchorMin = new Vector2(0.5f, 0f);
                n.anchorMax = new Vector2(0.5f, 1f);
                n.sizeDelta = new Vector2(2f, 0f);
                notches[i] = Img(n, a.Pixel, Outline, false);
            }

            var view = barGo.GetComponent<BossHealthBarView>();
            Bind(view, ("_group", barGo.GetComponent<CanvasGroup>()), ("_root", content), ("_nameLabel", nameLabel),
                ("_chipFill", chip), ("_fill", fill));
            BindArray(view, "_notches", notches);
        }

        private static void BuildNameCard(Transform parent, Art a)
        {
            var go = new GameObject("NameCard", typeof(RectTransform), typeof(CanvasGroup), typeof(BossNameCardView));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(440f, 70f);
            rt.anchoredPosition = new Vector2(0f, -40f);
            go.GetComponent<CanvasGroup>().blocksRaycasts = false;
            go.GetComponent<CanvasGroup>().alpha = 0f;

            RectTransform lettersRt = Anchored("Letters", rt, new Vector2(0.5f, 1f), new Vector2(440f, 36f), Vector2.zero);
            var layout = lettersRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.spacing = 1f;

            var letters = new TMP_Text[NameLetterSlots];
            for (int i = 0; i < NameLetterSlots; i++)
            {
                var lg = new GameObject("L" + i, typeof(RectTransform));
                var lrt = (RectTransform)lg.transform;
                lrt.SetParent(lettersRt, false);
                letters[i] = AddText(lrt, a.Font, 28f, TextCol, TextAlignmentOptions.Center);
                letters[i].enableAutoSizing = false; // layout-driven single glyphs: never shrink
                letters[i].overflowMode = TextOverflowModes.Overflow;
            }

            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(CanvasGroup));
            var titleRt = (RectTransform)titleGo.transform;
            titleRt.SetParent(rt, false);
            titleRt.anchorMin = titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.sizeDelta = new Vector2(440f, 16f);
            titleRt.anchoredPosition = new Vector2(0f, -40f);
            TMP_Text title = AddText(titleRt, a.Font, 11f, Ember, TextAlignmentOptions.Center);

            var view = go.GetComponent<BossNameCardView>();
            Bind(view, ("_group", go.GetComponent<CanvasGroup>()), ("_titleGroup", titleGo.GetComponent<CanvasGroup>()), ("_title", title));
            BindArray(view, "_letters", letters);
        }

        private static void BuildDialogue(Transform parent, Art a)
        {
            var go = new GameObject("DialogueBox", typeof(RectTransform), typeof(CanvasGroup), typeof(DialogueBoxView));
            var group = go.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.alpha = 0f;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            StretchFull(rt);

            RectTransform panel = BottomRect("Panel", rt, DialoguePanelSize, new Vector2(0f, 10f));
            Img(panel, a.Panel, Color.white, true);

            // Portrait: 9-slice frame + inner image (20 px portrait shown at 2x inside the 48 px frame).
            RectTransform frameRt = Edge("PortraitFrame", panel, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(DialoguePad, -DialoguePortraitFrame * 0.5f), new Vector2(DialoguePad + DialoguePortraitFrame, DialoguePortraitFrame * 0.5f));
            Img(frameRt, a.Panel, Color.white, true);
            RectTransform portraitRt = Stretch("Portrait", frameRt, DialoguePortraitInset);
            Image portrait = Img(portraitRt, null, Color.white, false);
            portrait.preserveAspect = true;

            // Text column: speaker name on its own line, body underneath, skip hint bottom-right. Left edge is moved by the view
            // (with / without portrait).
            RectTransform textRoot = Edge("Text", panel, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f),
                new Vector2(DialogueTextLeftWithPortrait, 0f), new Vector2(-DialoguePad, 0f));
            TMP_Text speaker = AddText(Edge("Speaker", textRoot, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                new Vector2(0f, -DialogueSpeakerHeight - 6f), new Vector2(0f, -6f)), a.Font, 9f, Ember, TextAlignmentOptions.Left);
            TMP_Text body = AddText(Edge("Body", textRoot, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                new Vector2(0f, 14f), new Vector2(0f, -(DialogueSpeakerHeight + 8f))), a.Font, 8f, TextCol, TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.richText = true;
            body.lineSpacing = DialogueBodyLineSpacing; // the pixel font's own line height lets wrapped lines touch
            TMP_Text hint = AddText(Edge("SkipHint", panel, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-DialoguePad - 90f, 3f), new Vector2(-DialoguePad, 13f)), a.Font, 6f, new Color(TextCol.r, TextCol.g, TextCol.b, 0.6f), TextAlignmentOptions.Right);

            Bind(go.GetComponent<DialogueBoxView>(), ("_group", group), ("_panel", panel), ("_portrait", portrait),
                ("_portraitFrame", frameRt.gameObject), ("_textRoot", textRoot),
                ("_speaker", speaker), ("_body", body), ("_skipHint", hint));
        }

        /// <summary>Rect with explicit anchors, pivot and offsets (offsetMin / offsetMax relative to the anchors).</summary>
        private static RectTransform Edge(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        /// <summary>Assigns the Kulbaba portrait sprite to every HubNpcDialogue in the open scene (Hub). Idempotent.</summary>
        [MenuItem("Tools/Setup/Assign Hub NPC Portrait")]
        public static void AssignHubNpcPortrait()
        {
            var portrait = AssetDatabase.LoadAssetAtPath<Sprite>(KulbabaPortraitPath);
            if (portrait == null) { Debug.LogWarning("[MenuUiBuilder] Missing portrait " + KulbabaPortraitPath); return; }
            int count = 0;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var npc in root.GetComponentsInChildren<EmberWick.Roguelite.Gameplay.HubNpcDialogue>(true))
                {
                    var so = new SerializedObject(npc);
                    SerializedProperty p = so.FindProperty("_portrait");
                    if (p == null) continue;
                    p.objectReferenceValue = portrait;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(npc);
                    count++;
                }
            }
            if (count > 0) EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[MenuUiBuilder] Portrait assigned to " + count + " HubNpcDialogue component(s).");
        }

        // ---- Pause menu ------------------------------------------------------------------

        private static void BuildPausePrefab(Art a)
        {
            GameObject root = NewCanvas("PauseMenu", PauseSortingOrder, true);
            try
            {
                var group = root.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                var view = root.AddComponent<PauseMenuView>();

                RectTransform content = Stretch("Content", root.transform, 0f);
                Image dim = Img(Stretch("Dim", content, 0f), a.Pixel, new Color(0f, 0f, 0f, 0f), true);
                RectTransform panel = CenterRect("Panel", content, new Vector2(150f, 156f), Vector2.zero);
                Img(panel, a.Panel, Color.white, true);
                TMP_Text title = AddText(Anchored("Title", panel, new Vector2(0.5f, 1f), new Vector2(140f, 14f), new Vector2(0f, -16f)), a.Font, 11f, Ember, TextAlignmentOptions.Center);

                Button resume = MenuButton("Resume", panel, a, new Vector2(0f, -38f), out TMP_Text resumeL);
                Button settings = MenuButton("Settings", panel, a, new Vector2(0f, -58f), out TMP_Text settingsL);
                Button runInfo = MenuButton("RunInfo", panel, a, new Vector2(0f, -78f), out TMP_Text runInfoL);
                Button mainMenu = MenuButton("MainMenu", panel, a, new Vector2(0f, -98f), out TMP_Text mainMenuL);
                Button quit = MenuButton("Quit", panel, a, new Vector2(0f, -118f), out TMP_Text quitL);

                RectTransform confirm = CenterRect("Confirm", content, new Vector2(190f, 70f), Vector2.zero);
                Img(confirm, a.Panel, Color.white, true);
                TMP_Text confirmText = AddText(Anchored("Text", confirm, new Vector2(0.5f, 1f), new Vector2(176f, 24f), new Vector2(0f, -22f)), a.Font, 8f, TextCol, TextAlignmentOptions.Center);
                confirmText.textWrappingMode = TextWrappingModes.Normal;
                Button yes = MenuButton("Yes", confirm, a, new Vector2(-44f, -52f), out TMP_Text yesL);
                Button no = MenuButton("No", confirm, a, new Vector2(44f, -52f), out TMP_Text noL);
                ((RectTransform)yes.transform).sizeDelta = new Vector2(70f, 16f);
                ((RectTransform)no.transform).sizeDelta = new Vector2(70f, 16f);
                content.gameObject.SetActive(false);
                confirm.gameObject.SetActive(false);

                Bind(view, ("_group", group), ("_content", content.gameObject), ("_dim", dim), ("_panel", panel), ("_title", title),
                    ("_resume", resume), ("_settings", settings), ("_runInfo", runInfo), ("_mainMenu", mainMenu), ("_quit", quit),
                    ("_resumeLabel", resumeL), ("_settingsLabel", settingsL), ("_runInfoLabel", runInfoL),
                    ("_mainMenuLabel", mainMenuL), ("_quitLabel", quitL),
                    ("_confirmPanel", confirm.gameObject), ("_confirmText", confirmText),
                    ("_confirmYes", yes), ("_confirmNo", no), ("_confirmYesLabel", yesL), ("_confirmNoLabel", noL));
                PrefabUtility.SaveAsPrefabAsset(root, PausePrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ---- Death screen ----------------------------------------------------------------

        private static void BuildDeathPrefab(Art a)
        {
            GameObject root = NewCanvas("DeathScreen", DeathSortingOrder, true);
            try
            {
                var group = root.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                var view = root.AddComponent<DeathScreenView>();

                RectTransform content = Stretch("Content", root.transform, 0f);
                Image dim = Img(Stretch("Dim", content, 0f), a.Pixel, new Color(0f, 0f, 0f, 0f), true);
                RectTransform titleRt = CenterRect("Title", content, new Vector2(400f, 44f), new Vector2(0f, 88f));
                TMP_Text title = AddText(titleRt, a.Font, 36f, Blood, TextAlignmentOptions.Center);

                var rows = new TMP_Text[DeathRows];
                for (int i = 0; i < DeathRows; i++)
                    rows[i] = AddText(CenterRect("Row" + i, content, new Vector2(240f, 12f), new Vector2(0f, 52f - i * 14f)), a.Font, 9f, TextCol, TextAlignmentOptions.Center);

                TMP_Text emberLabel = AddText(CenterRect("EmberLabel", content, new Vector2(240f, 12f), new Vector2(0f, -26f)), a.Font, 8f, Ember, TextAlignmentOptions.Center);
                TMP_Text emberValue = AddText(CenterRect("EmberValue", content, new Vector2(240f, 20f), new Vector2(0f, -42f)), a.Font, 16f, Ember, TextAlignmentOptions.Center);

                RectTransform btnRt = CenterRect("ReturnButton", content, new Vector2(110f, 18f), new Vector2(0f, -80f));
                var btnGroup = btnRt.gameObject.AddComponent<CanvasGroup>();
                Image btnImg = Img(btnRt, a.Panel, Color.white, true);
                btnImg.raycastTarget = true;
                Button btn = SetupButton(btnRt.gameObject, btnImg);
                TMP_Text btnLabel = AddText(Stretch("Label", btnRt, 2f), a.Font, 9f, TextCol, TextAlignmentOptions.Center);
                content.gameObject.SetActive(false);

                Bind(view, ("_group", group), ("_content", content.gameObject), ("_dim", dim), ("_titleRect", titleRt), ("_title", title),
                    ("_emberLabel", emberLabel), ("_emberValue", emberValue),
                    ("_returnButton", btn), ("_returnGroup", btnGroup), ("_returnLabel", btnLabel));
                BindArray(view, "_rows", rows);
                PrefabUtility.SaveAsPrefabAsset(root, DeathPrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ---- Helpers ---------------------------------------------------------------------

        private static GameObject NewCanvas(string name, int sortingOrder, bool raycaster)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            if (raycaster) root.AddComponent<GraphicRaycaster>();
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return root;
        }

        private static Button MenuButton(string name, RectTransform parent, Art a, Vector2 pos, out TMP_Text label)
        {
            RectTransform rt = Anchored(name, parent, new Vector2(0.5f, 1f), new Vector2(120f, 16f), pos);
            Image img = Img(rt, a.Panel, Color.white, true);
            img.raycastTarget = true;
            Button b = SetupButton(rt.gameObject, img);
            label = AddText(Stretch("Label", rt, 2f), a.Font, 8f, TextCol, TextAlignmentOptions.Center);
            return b;
        }

        private static Button SetupButton(GameObject go, Image target)
        {
            var b = go.AddComponent<Button>();
            b.targetGraphic = target;
            b.transition = Selectable.Transition.ColorTint;
            ColorBlock c = b.colors;
            c.normalColor = Color.white;
            c.highlightedColor = new Color(1f, 0.82f, 0.45f, 1f);
            c.selectedColor = new Color(1f, 0.82f, 0.45f, 1f);
            c.pressedColor = new Color(0.8f, 0.6f, 0.3f, 1f);
            c.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.7f);
            b.colors = c;
            go.AddComponent<BoonUiHoverSfx>();
            return b;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static RectTransform Stretch(string name, Transform parent, float inset)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        private static RectTransform Anchored(string name, Transform parent, Vector2 anchor, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, anchor.y);
            if (anchor.x < 0.5f) rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        private static RectTransform BottomRect(string name, Transform parent, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        private static RectTransform CenterRect(string name, Transform parent, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        private static Image Img(RectTransform rt, Sprite sprite, Color color, bool sliced)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sliced && sprite != null && sprite.border != Vector4.zero)
            {
                img.type = Image.Type.Sliced;
                img.fillCenter = true;
                img.pixelsPerUnitMultiplier = ReferencePpu / sprite.pixelsPerUnit;
            }
            return img;
        }

        private static Image FillImg(RectTransform rt, Sprite sprite, Color color)
        {
            Image img = Img(rt, sprite, color, false);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
            return img;
        }

        private static TMP_Text AddText(RectTransform rt, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            UiTextFit.Apply(t, true);
            return t;
        }

        private static void Bind(Object target, params (string name, Object value)[] refs)
        {
            var so = new SerializedObject(target);
            foreach (var (name, value) in refs)
            {
                SerializedProperty p = so.FindProperty(name);
                if (p == null) { Debug.LogError("[MenuUiBuilder] Missing property " + name + " on " + target.GetType().Name); continue; }
                p.objectReferenceValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindArray(Object target, string name, Object[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty arr = so.FindProperty(name);
            if (arr == null) { Debug.LogError("[MenuUiBuilder] Missing array " + name + " on " + target.GetType().Name); return; }
            arr.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static string ToFullPath(string assetPath) => Path.Combine(Directory.GetCurrentDirectory(), assetPath);

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
    }
}
