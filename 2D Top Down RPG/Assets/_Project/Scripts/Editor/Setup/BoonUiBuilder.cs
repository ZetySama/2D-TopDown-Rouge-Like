using System.IO;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Builds the boon UI: 9-slice pixel panels, BoonCard.prefab, BoonSelectionScreen.prefab, and adds the boon strip
    /// and interact prompt to HUD.prefab. Both menus are idempotent (they rebuild / skip existing parts).
    /// </summary>
    public static class BoonUiBuilder
    {
        private const string PanelDir = "Assets/_Project/Art/UI/Panels";
        private const string PrefabDir = "Assets/_Project/Prefabs/UI";
        private const string CardPrefabPath = PrefabDir + "/BoonCard.prefab";
        private const string ScreenPrefabPath = PrefabDir + "/BoonSelectionScreen.prefab";
        private const string HudPrefabPath = PrefabDir + "/HUD.prefab";
        private const string PixelPath = "Assets/_Project/Art/VFX/vfx_pixel_1x1.png";
        private const string FontPath = "Assets/_Project/Art/Fonts/BoldPixelsTR SDF.asset";
        private const string PanelDarkPath = PanelDir + "/ui_panel_dark.png";
        private const string VignettePath = PanelDir + "/ui_vignette.png";

        private static readonly string[] FrameNames = { "common", "rare", "epic", "legendary" };
        private static readonly Rarity[] FrameRarities = { Rarity.Common, Rarity.Rare, Rarity.Epic, Rarity.Legendary };

        private const int FrameW = 48, FrameH = 64, FrameBorder = 8;
        private const int PanelSize = 16, PanelBorder = 4;
        private const int VignetteSize = 64;
        private const float ReferencePpu = 100f;
        private const float SpritePpu = 16f;

        private static readonly Vector2 ReferenceResolution = new Vector2(480f, 270f);
        private const float MatchWidthOrHeight = 0.5f;
        private const int ScreenSortingOrder = 50;
        private const int MaxCards = 4;

        private static readonly Vector2 CardSize = new Vector2(100f, 150f);
        private const float CardWidth = 100f;
        private const float CardSpacing = 12f;
        private const int SlotCount = 12;
        private const float SlotSize = 14f;
        private const float SlotSpacing = 2f;
        private const float HudMargin = 8f;

        private static readonly Color Outline = Hex("#14101A");
        private static readonly Color PanelCol = Hex("#2E2438");
        private static readonly Color Back = Hex("#1B1522");
        private static readonly Color TextCol = Hex("#F2E8D5");

        // ---- Menu -----------------------------------------------------------------------

        [MenuItem("Tools/Setup/Build Boon UI")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(ToFullPath(PanelDir));
            Directory.CreateDirectory(ToFullPath(PrefabDir));
            Sprite[] frames = BuildPanels(out Sprite panelDark, out Sprite vignette);
            Sprite pixel = AssetDatabase.LoadAssetAtPath<Sprite>(PixelPath);
            if (pixel == null) Debug.LogWarning("[BoonUiBuilder] Missing sprite " + PixelPath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null) Debug.LogWarning("[BoonUiBuilder] Missing font " + FontPath);

            GameObject card = BuildCardPrefab(frames, panelDark, pixel, font);
            BuildScreenPrefab(card, panelDark, vignette, pixel, font);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BoonUiBuilder] Boon UI built: " + CardPrefabPath + ", " + ScreenPrefabPath);
        }

        [MenuItem("Tools/Setup/Add Boon UI To HUD")]
        public static void AddToHud()
        {
            if (!File.Exists(ToFullPath(HudPrefabPath)))
            {
                Debug.LogError("[BoonUiBuilder] HUD prefab not found at " + HudPrefabPath + " (run Tools/Setup/Build HUD Prefab first).");
                return;
            }
            Sprite panelDark = AssetDatabase.LoadAssetAtPath<Sprite>(PanelDarkPath);
            Sprite pixel = AssetDatabase.LoadAssetAtPath<Sprite>(PixelPath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (panelDark == null) Debug.LogWarning("[BoonUiBuilder] Panels missing; run Tools/Setup/Build Boon UI first for proper visuals.");

            GameObject root = PrefabUtility.LoadPrefabContents(HudPrefabPath);
            try
            {
                bool changed = false;
                if (root.GetComponentInChildren<BoonStripView>(true) == null) { BuildStrip(root.transform, panelDark, pixel, font); changed = true; }
                if (root.GetComponentInChildren<InteractPromptView>(true) == null) { BuildPrompt(root.transform, panelDark, font); changed = true; }
                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, HudPrefabPath);
                    Debug.Log("[BoonUiBuilder] Boon strip / interact prompt added to HUD prefab.");
                }
                else Debug.Log("[BoonUiBuilder] HUD already contains the boon UI; nothing to do.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---- Panels ---------------------------------------------------------------------

        private static Sprite[] BuildPanels(out Sprite panelDark, out Sprite vignette)
        {
            var frames = new Sprite[FrameNames.Length];
            for (int i = 0; i < FrameNames.Length; i++)
            {
                Color rarity = BoonRarityPalette.GetRarityColor(FrameRarities[i]);
                Texture2D tex = DrawFrame(rarity, FrameRarities[i] == Rarity.Legendary);
                frames[i] = WriteSprite(PanelDir + "/ui_card_frame_" + FrameNames[i] + ".png", tex,
                    new Vector4(FrameBorder, FrameBorder, FrameBorder, FrameBorder), FilterMode.Point);
            }
            panelDark = WriteSprite(PanelDarkPath, DrawDarkPanel(), new Vector4(PanelBorder, PanelBorder, PanelBorder, PanelBorder), FilterMode.Point);
            vignette = WriteSprite(VignettePath, DrawVignette(), Vector4.zero, FilterMode.Bilinear);
            return frames;
        }

        private static Texture2D DrawFrame(Color rarity, bool legendary)
        {
            var tex = new Texture2D(FrameW, FrameH, TextureFormat.RGBA32, false);
            var px = new Color[FrameW * FrameH];
            Color band = rarity;
            Color bandDark = Color.Lerp(rarity, Outline, 0.45f);
            for (int y = 0; y < FrameH; y++)
            {
                for (int x = 0; x < FrameW; x++)
                {
                    int dx = Mathf.Min(x, FrameW - 1 - x);
                    int dy = Mathf.Min(y, FrameH - 1 - y);
                    int d = Mathf.Min(dx, dy);
                    Color c;
                    if (dx + dy < 2) c = Color.clear;
                    else if (d == 0) c = Outline;
                    else if (d == 1) c = band;
                    else if (d == 2) c = bandDark;
                    else if (d == 3) c = Outline;
                    else if (dx >= 4 && dx <= 5 && dy >= 4 && dy <= 5) c = band;
                    else if (legendary && d == 4 && ((x + y) & 1) == 0) c = Color.Lerp(Back, rarity, 0.5f);
                    else c = Back;
                    px[y * FrameW + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawDarkPanel()
        {
            var tex = new Texture2D(PanelSize, PanelSize, TextureFormat.RGBA32, false);
            var px = new Color[PanelSize * PanelSize];
            Color fill = new Color(Back.r, Back.g, Back.b, 0.92f);
            for (int y = 0; y < PanelSize; y++)
            {
                for (int x = 0; x < PanelSize; x++)
                {
                    int dx = Mathf.Min(x, PanelSize - 1 - x);
                    int dy = Mathf.Min(y, PanelSize - 1 - y);
                    int d = Mathf.Min(dx, dy);
                    Color c;
                    if (dx + dy < 1) c = Color.clear;
                    else if (d == 0) c = Outline;
                    else if (d == 1) c = PanelCol;
                    else c = fill;
                    px[y * PanelSize + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawVignette()
        {
            var tex = new Texture2D(VignetteSize, VignetteSize, TextureFormat.RGBA32, false);
            var px = new Color[VignetteSize * VignetteSize];
            float half = (VignetteSize - 1) * 0.5f;
            for (int y = 0; y < VignetteSize; y++)
            {
                for (int x = 0; x < VignetteSize; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny) / 1.41421356f;
                    float a = Mathf.SmoothStep(0.25f, 1f, dist);
                    px[y * VignetteSize + x] = new Color(0f, 0f, 0f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Sprite WriteSprite(string assetPath, Texture2D tex, Vector4 border, FilterMode filter)
        {
            File.WriteAllBytes(ToFullPath(assetPath), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = SpritePpu;
            importer.filterMode = filter;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.spriteBorder = border;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        // ---- Card prefab ----------------------------------------------------------------

        private static GameObject BuildCardPrefab(Sprite[] frames, Sprite panelDark, Sprite pixel, TMP_FontAsset font)
        {
            var root = new GameObject("BoonCard", typeof(RectTransform), typeof(CanvasGroup), typeof(BoonCardView));
            try
            {
                var rootRt = (RectTransform)root.transform;
                rootRt.sizeDelta = CardSize;
                RectTransform visual = Stretch("Visual", rootRt, 0f);

                Image glow = Img(Stretch("Glow", visual, -4f), frames[0], Color.white, true, false);
                glow.color = new Color(1f, 1f, 1f, 0f);
                Image frame = Img(Stretch("Frame", visual, 0f), frames[0], Color.white, true, true);

                Image stripe = Img(TopRect("ElementStripe", visual, 5f, 3f, CardSize.x - 12f), pixel, Color.white, false, false);

                Image iconBg = Img(TopRect("IconBg", visual, 24f, 40f, 40f), panelDark, Color.white, true, false);
                Image icon = Img(Stretch("Icon", iconBg.rectTransform, 3f), null, Color.white, false, false);
                icon.preserveAspect = true;

                TMP_Text rarityLabel = AddText(TopRect("RarityLabel", visual, 66f, 8f, CardSize.x - 10f), font, 6f, TextCol, TextAlignmentOptions.Center, false);
                TMP_Text title = AddText(TopRect("Title", visual, 76f, 20f, CardSize.x - 12f), font, 9f, TextCol, TextAlignmentOptions.Center, true);
                title.enableAutoSizing = true; title.fontSizeMin = 5f; title.fontSizeMax = 8f;

                Image descBg = Img(TopRect("DescBg", visual, 98f, 34f, CardSize.x - 12f), panelDark, Color.white, true, false);
                TMP_Text desc = AddText(Stretch("Description", descBg.rectTransform, 3f), font, 7f, TextCol, TextAlignmentOptions.Top, true);
                desc.richText = true; desc.enableAutoSizing = true; desc.fontSizeMin = 4f; desc.fontSizeMax = 6f; desc.lineSpacing = -12f;

                var pips = new Image[BoonLevelPips.MaxLevel];
                var pipLabels = new TMP_Text[BoonLevelPips.MaxLevel];
                const float pipW = 16f, pipH = 9f, pipGap = 3f;
                for (int i = 0; i < pips.Length; i++)
                {
                    RectTransform p = TopRect("Pip" + i, visual, 134f, pipH, pipW);
                    p.anchoredPosition = new Vector2((i - 1) * (pipW + pipGap), p.anchoredPosition.y);
                    pips[i] = Img(p, pixel, Color.white, false, false);
                    pipLabels[i] = AddText(Stretch("Label", p, 0f), font, 6f, Outline, TextAlignmentOptions.Center, false);
                }

                RectTransform badgeRt = TopRect("Badge", visual, 9f, 10f, 64f);
                Image badgeBg = Img(badgeRt, pixel, Color.white, false, false);
                TMP_Text badgeLabel = AddText(Stretch("Label", badgeRt, 0f), font, 6f, Outline, TextAlignmentOptions.Center, false);
                badgeLabel.enableAutoSizing = true; badgeLabel.fontSizeMin = 4f; badgeLabel.fontSizeMax = 6f;

                Image shine = Img(Stretch("Shine", visual, 3f), pixel, new Color(1f, 1f, 1f, 0f), false, false);

                var view = root.GetComponent<BoonCardView>();
                view.transition = Selectable.Transition.None;
                view.targetGraphic = frame;
                Bind(view,
                    ("_rect", rootRt), ("_group", root.GetComponent<CanvasGroup>()), ("_visual", visual),
                    ("_frame", frame), ("_glow", glow), ("_shine", shine), ("_elementStripe", stripe), ("_icon", icon),
                    ("_title", title), ("_description", desc), ("_rarityLabel", rarityLabel),
                    ("_badge", badgeRt.gameObject), ("_badgeBackground", badgeBg), ("_badgeLabel", badgeLabel));
                BindArray(view, "_pips", pips);
                BindArray(view, "_pipLabels", pipLabels);
                BindArray(view, "_frameSprites", frames);

                PrefabUtility.SaveAsPrefabAsset(root, CardPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(CardPrefabPath);
        }

        // ---- Screen prefab --------------------------------------------------------------

        private static void BuildScreenPrefab(GameObject cardPrefab, Sprite panelDark, Sprite vignette, Sprite pixel, TMP_FontAsset font)
        {
            var root = new GameObject("BoonSelectionScreen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(CanvasGroup), typeof(BoonSelectionScreen));
            try
            {
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = ScreenSortingOrder;
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = ReferenceResolution;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = MatchWidthOrHeight;
                var group = root.GetComponent<CanvasGroup>();
                group.alpha = 0f;

                RectTransform content = Stretch("Content", root.transform, 0f);
                Image dim = Img(Stretch("Dim", content, 0f), pixel, new Color(0f, 0f, 0f, 0f), false, true);
                Image vig = Img(Stretch("Vignette", content, 0f), vignette, new Color(0f, 0f, 0f, 0f), false, false);

                TMP_Text title = AddText(CenterRect("Title", content, new Vector2(300f, 24f), new Vector2(0f, 100f)), font, 16f, TextCol, TextAlignmentOptions.Center, false);

                RectTransform cardsRoot = CenterRect("Cards", content, new Vector2(CardWidth * MaxCards + CardSpacing * (MaxCards - 1), CardSize.y), new Vector2(0f, 12f));
                var cards = new BoonCardView[MaxCards];
                for (int i = 0; i < MaxCards; i++)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, cardsRoot);
                    go.name = "Card" + i;
                    cards[i] = go.GetComponent<BoonCardView>();
                }
                RectTransform flyTarget = CenterRect("FlyTarget", content, new Vector2(4f, 4f), Vector2.zero);

                // Reroll button
                RectTransform rerollRt = CenterRect("Reroll", content, new Vector2(70f, 16f), new Vector2(0f, -100f));
                Image rerollBg = Img(rerollRt, panelDark, Color.white, true, true);
                var button = rerollRt.gameObject.AddComponent<Button>();
                button.targetGraphic = rerollBg;
                button.transition = Selectable.Transition.ColorTint;
                var colors = button.colors;
                colors.highlightedColor = new Color(1f, 0.82f, 0.45f, 1f);
                colors.selectedColor = new Color(1f, 0.82f, 0.45f, 1f);
                colors.pressedColor = new Color(0.8f, 0.6f, 0.3f, 1f);
                button.colors = colors;
                rerollRt.gameObject.AddComponent<BoonUiHoverSfx>();
                TMP_Text rerollLabel = AddText(Stretch("Label", rerollRt, 2f), font, 8f, TextCol, TextAlignmentOptions.Center, false);

                Image flash = Img(Stretch("Flash", content, 0f), pixel, new Color(1f, 1f, 1f, 0f), false, false);

                Bind(root.GetComponent<BoonSelectionScreen>(),
                    ("_group", group), ("_content", content.gameObject), ("_dim", dim), ("_vignette", vig), ("_flash", flash),
                    ("_title", title), ("_cardsRoot", cardsRoot), ("_flyTarget", flyTarget),
                    ("_reroll", button), ("_rerollLabel", rerollLabel));
                BindArray(root.GetComponent<BoonSelectionScreen>(), "_cards", cards);

                var so = new SerializedObject(root.GetComponent<BoonSelectionScreen>());
                so.FindProperty("_cardWidth").floatValue = CardWidth;
                so.FindProperty("_cardSpacing").floatValue = CardSpacing;
                so.ApplyModifiedPropertiesWithoutUndo();

                content.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, ScreenPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ---- HUD additions --------------------------------------------------------------

        private static void BuildStrip(Transform hudRoot, Sprite panelDark, Sprite pixel, TMP_FontAsset font)
        {
            float width = SlotCount * SlotSize + (SlotCount - 1) * SlotSpacing;
            var stripGo = new GameObject("BoonStrip", typeof(RectTransform), typeof(CanvasGroup), typeof(HorizontalLayoutGroup), typeof(BoonStripView));
            var stripRt = (RectTransform)stripGo.transform;
            stripRt.SetParent(hudRoot, false);
            stripRt.anchorMin = stripRt.anchorMax = Vector2.zero;
            stripRt.pivot = Vector2.zero;
            stripRt.sizeDelta = new Vector2(width, SlotSize);
            stripRt.anchoredPosition = new Vector2(HudMargin, HudMargin);

            var cg = stripGo.GetComponent<CanvasGroup>();
            cg.ignoreParentGroups = true; // HUD root blocks raycasts; the strip must stay hoverable for tooltips.
            cg.blocksRaycasts = true;
            cg.interactable = false;
            var layout = stripGo.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = SlotSpacing;
            layout.childAlignment = TextAnchor.LowerLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var slots = new BoonStripSlot[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                var slotGo = new GameObject("Slot" + i, typeof(RectTransform), typeof(BoonStripSlot));
                var slotRt = (RectTransform)slotGo.transform;
                slotRt.SetParent(stripRt, false);
                slotRt.sizeDelta = new Vector2(SlotSize, SlotSize);
                Image border = Img(Stretch("Border", slotRt, 0f), panelDark, Color.white, true, true);
                Image icon = Img(Stretch("Icon", slotRt, 2f), null, Color.white, false, false);
                icon.preserveAspect = true;
                Image glow = Img(Stretch("Glow", slotRt, 0f), pixel, new Color(1f, 1f, 1f, 0f), false, false);
                RectTransform lvRt = Stretch("Level", slotRt, 0f);
                TMP_Text level = AddText(lvRt, font, 5f, TextCol, TextAlignmentOptions.BottomRight, false);
                Bind(slotGo.GetComponent<BoonStripSlot>(), ("_rect", slotRt), ("_icon", icon), ("_border", border), ("_glow", glow), ("_level", level));
                slots[i] = slotGo.GetComponent<BoonStripSlot>();
            }

            // Tooltip lives next to the strip (a layout group would otherwise arrange it).
            var tipGo = new GameObject("BoonTooltip", typeof(RectTransform), typeof(CanvasGroup));
            var tipRt = (RectTransform)tipGo.transform;
            tipRt.SetParent(hudRoot, false);
            tipRt.anchorMin = tipRt.anchorMax = new Vector2(0.5f, 0.5f);
            tipRt.pivot = Vector2.zero;
            tipRt.sizeDelta = new Vector2(120f, 40f);
            var tipGroup = tipGo.GetComponent<CanvasGroup>();
            tipGroup.alpha = 0f;
            tipGroup.blocksRaycasts = false;
            tipGroup.interactable = false;
            Img(tipRt, panelDark, Color.white, true, false);
            TMP_Text tipTitle = AddText(TopRect("Title", tipRt, 3f, 9f, 114f), font, 8f, TextCol, TextAlignmentOptions.Left, false);
            TMP_Text tipBody = AddText(TopRect("Body", tipRt, 13f, 24f, 114f), font, 6f, TextCol, TextAlignmentOptions.TopLeft, true);
            tipBody.richText = true;

            var view = stripGo.GetComponent<BoonStripView>();
            Bind(view, ("_tooltip", tipRt), ("_tooltipGroup", tipGroup), ("_tooltipTitle", tipTitle), ("_tooltipBody", tipBody));
            BindArray(view, "_slots", slots);
        }

        /// <summary>Adds the world-anchored "[E] ..." interact bubble to a scene HUD canvas (Hub) if it has none.</summary>
        public static void AddPromptTo(GameObject hudRoot)
        {
            if (hudRoot == null || hudRoot.GetComponentInChildren<InteractPromptView>(true) != null) return;
            BuildPrompt(hudRoot.transform, AssetDatabase.LoadAssetAtPath<Sprite>(PanelDarkPath), AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath));
        }

        private static void BuildPrompt(Transform hudRoot, Sprite panelDark, TMP_FontAsset font)
        {
            var go = new GameObject("InteractPrompt", typeof(RectTransform), typeof(CanvasGroup), typeof(InteractPromptView));
            var rt = (RectTransform)go.transform;
            rt.SetParent(hudRoot, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(46f, 13f);
            var group = go.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            Img(rt, panelDark, Color.white, true, false);
            TMP_Text label = AddText(Stretch("Label", rt, 2f), font, 7f, TextCol, TextAlignmentOptions.Center, false);
            label.text = Loc.Get("hud.interact");
            Bind(go.GetComponent<InteractPromptView>(), ("_bubble", rt), ("_group", group), ("_label", label));
        }

        // ---- Helpers --------------------------------------------------------------------

        private static string ToFullPath(string assetPath)
        {
            return Application.dataPath + assetPath.Substring("Assets".Length);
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

        /// <summary>Top-center anchored rect, <paramref name="y"/> pixels below the parent's top edge.</summary>
        private static RectTransform TopRect(string name, Transform parent, float y, float height, float width)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = new Vector2(0f, -y);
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

        private static Image Img(RectTransform rt, Sprite sprite, Color color, bool sliced, bool raycast)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sliced && sprite != null)
            {
                img.type = Image.Type.Sliced;
                img.fillCenter = true;
                // 1 sprite texel = 1 canvas unit regardless of the sprite PPU.
                img.pixelsPerUnitMultiplier = ReferencePpu / sprite.pixelsPerUnit;
            }
            return img;
        }

        private static TMP_Text AddText(RectTransform rt, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, bool wrap)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            UiTextFit.Apply(t, !wrap);
            return t;
        }

        private static void Bind(Object target, params (string name, Object value)[] refs)
        {
            var so = new SerializedObject(target);
            foreach (var (name, value) in refs)
            {
                SerializedProperty p = so.FindProperty(name);
                if (p == null) { Debug.LogError("[BoonUiBuilder] Missing property " + name + " on " + target.GetType().Name); continue; }
                p.objectReferenceValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindArray(Object target, string name, Object[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty arr = so.FindProperty(name);
            if (arr == null) { Debug.LogError("[BoonUiBuilder] Missing array " + name + " on " + target.GetType().Name); return; }
            arr.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
    }
}
