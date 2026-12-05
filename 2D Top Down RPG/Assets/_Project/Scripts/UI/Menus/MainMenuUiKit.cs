using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Procedural uGUI widget factory shared by the menu screens (reference resolution 480x270, 1 unit = 1 art pixel).</summary>
    public static class MainMenuUiKit
    {
        public const float ReferencePpu = 100f;
        public static readonly Vector2 ReferenceResolution = new Vector2(480f, 270f);
        public const float MatchWidthOrHeight = 0.5f;

        public static readonly Color Ember = Hex("#FF7A1F");
        public static readonly Color Gold = Hex("#FFB020");
        public static readonly Color Outline = Hex("#14101A");
        public static readonly Color Back = Hex("#1B1522");
        public static readonly Color PanelCol = Hex("#2E2438");
        public static readonly Color TextCol = Hex("#F2E8D5");
        public static readonly Color Muted = Hex("#9A8FA6");
        public static readonly Color Danger = Hex("#E23C3C");
        public static readonly Color Good = Hex("#4CD97B");

        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;

        // ---- Services -------------------------------------------------------------------

        public static void PlaySfx(SfxId id)
        {
            if (Services.TryGet(out IAudioService audio)) audio.PlaySfx(id);
        }

        /// <summary>Selects an object for keyboard / gamepad navigation without a hover sound.</summary>
        public static void Select(GameObject go)
        {
            EventSystem es = EventSystem.current;
            if (es == null || go == null) return;
            MainMenuButtonFx.MuteHoverThisFrame();
            es.SetSelectedGameObject(null);
            es.SetSelectedGameObject(go);
        }

        // ---- Rects ----------------------------------------------------------------------

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent, float inset = 0f)
        {
            RectTransform rt = NewRect(name, parent);
            Stretch(rt, inset);
            return rt;
        }

        public static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        public static RectTransform Anchored(string name, Transform parent, Vector2 anchor, Vector2 size, Vector2 pos)
        {
            RectTransform rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        public static RectTransform Center(string name, Transform parent, Vector2 size, Vector2 pos)
            => Anchored(name, parent, new Vector2(0.5f, 0.5f), size, pos);

        /// <summary>Horizontal band inside <paramref name="parent"/>: anchors x from <paramref name="x0"/> to <paramref name="x1"/> (0..1), full height.</summary>
        public static RectTransform Band(string name, Transform parent, float x0, float x1, float padding = 0f)
        {
            RectTransform rt = NewRect(name, parent);
            rt.anchorMin = new Vector2(x0, 0f);
            rt.anchorMax = new Vector2(x1, 1f);
            rt.offsetMin = new Vector2(padding, 0f);
            rt.offsetMax = new Vector2(-padding, 0f);
            return rt;
        }

        public static void SetLayoutSize(GameObject go, float width, float height)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            le.minHeight = height;
            le.preferredHeight = height;
        }

        public static VerticalLayoutGroup AddVertical(GameObject go, float spacing, int padding, TextAnchor align, bool expandWidth = true)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padding, padding, padding, padding);
            v.childAlignment = align;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = expandWidth;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup AddHorizontal(GameObject go, float spacing, int padding, TextAnchor align)
        {
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = new RectOffset(padding, padding, padding, padding);
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;
            return h;
        }

        // ---- Graphics -------------------------------------------------------------------

        public static Image NewImage(Transform parent, string name, Sprite sprite, Color color, bool sliced, bool raycast)
        {
            RectTransform rt = NewRect(name, parent);
            return StyleImage(rt.gameObject.AddComponent<Image>(), sprite, color, sliced, raycast);
        }

        public static Image StyleImage(Image img, Sprite sprite, Color color, bool sliced, bool raycast)
        {
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sliced && sprite != null)
            {
                img.type = Image.Type.Sliced;
                img.fillCenter = true;
                img.pixelsPerUnitMultiplier = ReferencePpu / sprite.pixelsPerUnit;
            }
            return img;
        }

        public static Image NewPanel(Transform parent, string name, MainMenuTheme theme, Color tint)
            => NewImage(parent, name, theme.Panel != null ? theme.Panel : theme.Pixel, tint, true, true);

        public static TextMeshProUGUI NewText(Transform parent, string name, MainMenuTheme theme, string locKey,
            float size, Color color, TextAlignmentOptions align)
        {
            RectTransform rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (theme != null && theme.Font != null) t.font = theme.Font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            UiTextFit.Apply(t, true);
            if (!string.IsNullOrEmpty(locKey))
            {
                MainMenuLoc.EnsureRegistered();
                t.text = Loc.Get(locKey);
                rt.gameObject.AddComponent<MainMenuLocalizedText>().SetKey(locKey);
            }
            return t;
        }

        // ---- Controls -------------------------------------------------------------------

        public static Button NewButton(Transform parent, string name, MainMenuTheme theme, string locKey, Vector2 size, float fontSize = 9f)
        {
            Image bg = NewPanel(parent, name, theme, Color.white);
            ((RectTransform)bg.transform).sizeDelta = size;
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = ButtonColors();
            bg.gameObject.AddComponent<MainMenuButtonFx>();
            SetLayoutSize(bg.gameObject, size.x, size.y);
            TextMeshProUGUI label = NewText(bg.transform, "Label", theme, locKey, fontSize, TextCol, TextAlignmentOptions.Center);
            Stretch((RectTransform)label.transform, 2f);
            return button;
        }

        public static ColorBlock ButtonColors()
        {
            ColorBlock c = ColorBlock.defaultColorBlock;
            c.normalColor = new Color(0.82f, 0.8f, 0.9f, 1f);
            c.highlightedColor = new Color(1f, 0.78f, 0.5f, 1f);
            c.selectedColor = new Color(1f, 0.78f, 0.5f, 1f);
            c.pressedColor = new Color(0.8f, 0.5f, 0.25f, 1f);
            c.disabledColor = new Color(0.4f, 0.4f, 0.45f, 0.6f);
            c.colorMultiplier = 1f;
            c.fadeDuration = 0.08f;
            return c;
        }

        public static Slider NewSlider(Transform parent, string name, MainMenuTheme theme, Vector2 size)
        {
            RectTransform root = NewRect(name, parent);
            root.sizeDelta = size;
            var slider = root.gameObject.AddComponent<Slider>();
            SetLayoutSize(root.gameObject, size.x, size.y);

            Image track = NewImage(root, "Track", theme.Pixel, Outline, false, true);
            var trackRt = (RectTransform)track.transform;
            trackRt.anchorMin = new Vector2(0f, 0.5f);
            trackRt.anchorMax = new Vector2(1f, 0.5f);
            trackRt.sizeDelta = new Vector2(0f, 4f);

            RectTransform fillArea = NewRect("FillArea", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.offsetMin = new Vector2(2f, -1f);
            fillArea.offsetMax = new Vector2(-2f, 1f);
            Image fill = NewImage(fillArea, "Fill", theme.Pixel, Ember, false, false);
            var fillRt = (RectTransform)fill.transform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;

            RectTransform handleArea = NewRect("HandleArea", root);
            Stretch(handleArea, 0f);
            handleArea.offsetMin = new Vector2(4f, 0f);
            handleArea.offsetMax = new Vector2(-4f, 0f);
            Image handle = NewImage(handleArea, "Handle", theme.Pixel, TextCol, false, true);
            var handleRt = (RectTransform)handle.transform;
            handleRt.sizeDelta = new Vector2(6f, 0f); // Slider stretches the handle vertically; a y size here would double its height.

            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.value = 1f;
            ColorBlock cb = ColorBlock.defaultColorBlock;
            cb.highlightedColor = Gold;
            cb.selectedColor = Gold;
            cb.pressedColor = Ember;
            slider.colors = cb;
            handle.gameObject.AddComponent<MainMenuSliderHandleFx>();
            return slider;
        }

        public static Toggle NewToggle(Transform parent, string name, MainMenuTheme theme, float size)
        {
            Image bg = NewPanel(parent, name, theme, Color.white);
            ((RectTransform)bg.transform).sizeDelta = new Vector2(size, size);
            var toggle = bg.gameObject.AddComponent<Toggle>();
            SetLayoutSize(bg.gameObject, size, size);
            Image check = NewImage(bg.transform, "Check", theme.Pixel, Ember, false, false);
            Stretch((RectTransform)check.transform, 3f);
            toggle.targetGraphic = bg;
            toggle.graphic = check;
            toggle.transition = Selectable.Transition.ColorTint;
            toggle.colors = ButtonColors();
            bg.gameObject.AddComponent<MainMenuButtonFx>();
            return toggle;
        }

        public static TMP_InputField NewInputField(Transform parent, string name, MainMenuTheme theme, string placeholderKey, int charLimit, Vector2 size)
        {
            Image bg = NewPanel(parent, name, theme, new Color(0.55f, 0.52f, 0.62f, 1f));
            var rt = (RectTransform)bg.transform;
            rt.sizeDelta = size;
            SetLayoutSize(bg.gameObject, size.x, size.y);
            var input = bg.gameObject.AddComponent<TMP_InputField>();

            RectTransform area = Stretch("TextArea", rt, 3f);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI placeholder = NewText(area, "Placeholder", theme, placeholderKey, 9f, Muted, TextAlignmentOptions.Left);
            Stretch((RectTransform)placeholder.transform, 0f);
            TextMeshProUGUI text = NewText(area, "Text", theme, null, 9f, TextCol, TextAlignmentOptions.Left);
            Stretch((RectTransform)text.transform, 0f);

            input.targetGraphic = bg;
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = placeholder;
            if (theme.Font != null) input.fontAsset = theme.Font;
            input.pointSize = 9f;
            input.characterLimit = charLimit;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = TMP_InputField.ContentType.Standard;
            input.onFocusSelectAll = false;
            input.caretColor = Ember;
            input.selectionColor = new Color(Ember.r, Ember.g, Ember.b, 0.4f);
            input.colors = ButtonColors();
            return input;
        }

        /// <summary>Vertical scroll view; <paramref name="content"/> uses a top pivot, a VerticalLayoutGroup and a size fitter.</summary>
        public static ScrollRect NewScroll(Transform parent, string name, out RectTransform content, float spacing, int padding)
        {
            RectTransform root = NewRect(name, parent);
            var scroll = root.gameObject.AddComponent<ScrollRect>();
            var bg = root.gameObject.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.001f);
            bg.raycastTarget = true;

            RectTransform viewport = Stretch("Viewport", root, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = NewRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(0f, 0f);
            content.offsetMax = new Vector2(0f, 0f);
            AddVertical(content.gameObject, spacing, padding, TextAnchor.UpperCenter);
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 14f;
            return scroll;
        }

        /// <summary>Full-screen overlay canvas root with scaler, raycaster and group.</summary>
        public static CanvasGroup SetupCanvasRoot(GameObject root, int sortingOrder)
        {
            var canvas = root.GetComponent<Canvas>();
            if (canvas == null) canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = root.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = MatchWidthOrHeight;
            scaler.referencePixelsPerUnit = ReferencePpu;
            if (root.GetComponent<GraphicRaycaster>() == null) root.AddComponent<GraphicRaycaster>();
            var group = root.GetComponent<CanvasGroup>();
            if (group == null) group = root.AddComponent<CanvasGroup>();
            return group;
        }

        // ---- Procedural sprites (runtime only; never serialized) ------------------------

        private static Sprite _glow;
        private const int GlowSize = 64;

        /// <summary>Soft radial white glow sprite (alpha falloff). Tint it with Image.color.</summary>
        public static Sprite GlowSprite()
        {
            if (_glow != null) return _glow;
            var tex = new Texture2D(GlowSize, GlowSize, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "MenuGlow" };
            var px = new Color32[GlowSize * GlowSize];
            float c = (GlowSize - 1) * 0.5f;
            for (int y = 0; y < GlowSize; y++)
            {
                for (int x = 0; x < GlowSize; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01(1f - d);
                    a *= a;
                    px[y * GlowSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _glow = Sprite.Create(tex, new Rect(0f, 0f, GlowSize, GlowSize), new Vector2(0.5f, 0.5f), 16f);
            _glow.name = "MenuGlow";
            return _glow;
        }

        /// <summary>Tiny pixel icon from an ASCII mask ('#' = fill, 'o' = outline-colour pixel). Point filtered.</summary>
        public static Sprite PixelIcon(string[] rows, Color fill, Color outline)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "MenuIcon" };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                string row = rows[h - 1 - y];
                for (int x = 0; x < w; x++)
                {
                    char ch = row[x];
                    px[y * w + x] = ch == '#' ? (Color32)fill : ch == 'o' ? (Color32)outline : new Color32(0, 0, 0, 0);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            Sprite s = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 1f);
            s.name = "MenuIcon";
            return s;
        }
    }
}
