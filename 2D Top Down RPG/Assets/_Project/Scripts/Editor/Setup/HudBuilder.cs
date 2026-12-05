using System.IO;
using EmberWick.Roguelite.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Idempotent builder for Assets/_Project/Prefabs/UI/HUD.prefab (rebuilds and overwrites).</summary>
    public static class HudBuilder
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/UI/HUD.prefab";
        private const string PixelPath = "Assets/_Project/Art/VFX/vfx_pixel_1x1.png";
        private const string DashIconPath = "Assets/_Project/Art/UI/Icons/ui_dash_charge.png";
        private const string FontPath = "Assets/_Project/Art/Fonts/BoldPixelsTR SDF.asset";

        private static readonly Vector2 ReferenceResolution = new Vector2(480f, 270f);
        private const float MatchWidthOrHeight = 0.5f;
        private const float Margin = 8f;
        private static readonly Vector2 BarSize = new Vector2(100f, 10f);
        private const float FramePad = 1f;
        private const int PipCount = 3;
        private const float PipSize = 14f;
        private const float PipSpacing = 2f;
        private const float PipTopGap = 4f;
        private const float ValueFontSize = 8f;
        private const float BannerFontSize = 40f;
        private static readonly Vector2 BannerSize = new Vector2(400f, 60f);

        private static readonly Color Outline = Hex("#14101A");
        private static readonly Color Panel = Hex("#2E2438");
        private static readonly Color Text = Hex("#F2E8D5");
        private static readonly Color Damage = Hex("#E23C3C");
        private static readonly Color Chip = Hex("#F6F063");
        private static readonly Color Heal = Hex("#4CD97B");

        [MenuItem("Tools/Setup/Build HUD Prefab")]
        public static void Build()
        {
            Sprite pixel = AssetDatabase.LoadAssetAtPath<Sprite>(PixelPath);
            if (pixel == null) Debug.LogWarning("[HudBuilder] Missing sprite " + PixelPath + "; Images will be flat white.");
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var dashIcon = AssetDatabase.LoadAssetAtPath<Sprite>(DashIconPath);
            if (dashIcon == null) Debug.LogWarning("[HudBuilder] Missing dash icon " + DashIconPath + "; pips will be flat squares.");

            var root = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(CanvasGroup), typeof(HudRoot));
            try
            {
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.pixelPerfect = true;
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = ReferenceResolution;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = MatchWidthOrHeight;
                var group = root.GetComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;

                // Health bar
                Vector2 frameSize = BarSize + Vector2.one * (FramePad * 2f);
                RectTransform bar = NewRect("HealthBar", root.transform, TopLeft, frameSize, new Vector2(Margin, -Margin));
                Image frame = AddImage(bar.gameObject, pixel, Outline);
                RectTransform inner = Stretch("Inner", bar, FramePad);
                AddImage(inner.gameObject, pixel, Panel);
                Image chipFill = Filled("ChipFill", inner, pixel, Chip);
                Image fill = Filled("Fill", inner, pixel, Damage);
                RectTransform glowRt = Stretch("HealGlow", inner, 0f);
                Image glow = AddImage(glowRt.gameObject, pixel, new Color(Heal.r, Heal.g, Heal.b, 0f));
                RectTransform textRt = Stretch("ValueText", inner, 0f);
                TMP_Text value = AddText(textRt.gameObject, font, ValueFontSize, Text, TextAlignmentOptions.Center);
                value.text = "100/100";
                var health = bar.gameObject.AddComponent<HealthBarView>();

                // Dash pips
                RectTransform dash = NewRect("DashCharges", root.transform, TopLeft,
                    new Vector2(PipCount * PipSize + (PipCount - 1) * PipSpacing, PipSize),
                    new Vector2(Margin + FramePad, -(Margin + frameSize.y + PipTopGap)));
                var pips = new Image[PipCount];
                for (int i = 0; i < PipCount; i++)
                {
                    RectTransform p = NewRect("Pip" + i, dash, TopLeft, new Vector2(PipSize, PipSize),
                        new Vector2(i * (PipSize + PipSpacing), 0f));
                    p.pivot = new Vector2(0.5f, 0.5f);
                    p.anchoredPosition += new Vector2(PipSize * 0.5f, -PipSize * 0.5f);
                    pips[i] = AddImage(p.gameObject, dashIcon != null ? dashIcon : pixel, Color.white);
                    pips[i].preserveAspect = true;
                }
                var dashView = dash.gameObject.AddComponent<DashChargesView>();

                // Banner
                RectTransform bannerRt = NewRect("Banner", root.transform, new Vector2(0.5f, 0.5f), BannerSize, Vector2.zero);
                bannerRt.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
                RectTransform content = NewRect("Content", bannerRt, new Vector2(0.5f, 0.5f), BannerSize, Vector2.zero);
                TMP_Text label = AddText(content.gameObject, font, BannerFontSize, Text, TextAlignmentOptions.Center);
                label.text = "TEMİZLENDİ";
                var banner = bannerRt.gameObject.AddComponent<BannerView>();

                // Wire references
                Bind(health, ("_chipFill", chipFill), ("_fill", fill), ("_healGlow", glow),
                    ("_shakeTarget", bar), ("_valueText", value));
                BindArray(dashView, "_pips", pips);
                Bind(banner, ("_group", bannerRt.GetComponent<CanvasGroup>()), ("_content", content), ("_label", label));
                Bind(root.GetComponent<HudRoot>(), ("_group", group), ("_health", health), ("_dash", dashView), ("_banner", banner));
                frame.raycastTarget = false;

                Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[HudBuilder] HUD prefab written to " + PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);

        private static RectTransform NewRect(string name, Transform parent, Vector2 anchor, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor == TopLeft ? TopLeft : new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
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

        private static Image AddImage(GameObject go, Sprite sprite, Color color)
        {
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Image Filled(string name, Transform parent, Sprite sprite, Color color)
        {
            Image img = AddImage(Stretch(name, parent, 0f).gameObject, sprite, color);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
            return img;
        }

        private static TMP_Text AddText(GameObject go, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
        {
            var t = go.AddComponent<TextMeshProUGUI>();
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
                if (p == null) { Debug.LogError("[HudBuilder] Missing property " + name); continue; }
                p.objectReferenceValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindArray(Object target, string name, Object[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty arr = so.FindProperty(name);
            arr.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
    }
}
