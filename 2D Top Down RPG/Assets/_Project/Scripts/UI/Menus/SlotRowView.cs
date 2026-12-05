using System;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>One row of the slot list: empty slot ("Yeni Oyun") or a filled slot summary.</summary>
    public sealed class SlotRowView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _number;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _info;
        [SerializeField] private TMP_Text _progress;
        [SerializeField] private GameObject _badge;
        [SerializeField] private Image[] _weaponIcons = new Image[0];
        [SerializeField] private TMP_Text _overflow;

        private const float ColumnPad = 6f;
        private const float NumberColumnWidth = 56f;
        private const float ContentLeft = ColumnPad + NumberColumnWidth + 6f;
        private const float TextSplit = 0.62f;

        public Button Button => _button;

        /// <summary>Creates the row widgets under <paramref name="parent"/>. Called by SlotSelectView.BuildContent.</summary>
        public static SlotRowView Create(Transform parent, MainMenuTheme theme, Vector2 size, int iconCount)
        {
            Button button = MainMenuUiKit.NewButton(parent, "Row", theme, null, size);
            var row = button.gameObject.AddComponent<SlotRowView>();
            row._button = button;
            Transform t = button.transform;
            DestroyChild(t.Find("Label"));
            button.gameObject.AddComponent<MainMenuScrollFollow>();

            // Left column: fixed-width "SLOT 01" (top) and the run badge (bottom); right block: profile name + progress on the
            // top line, playtime / last played + weapon icons on the bottom line. Nothing shares a rect, so nothing overlaps.
            row._number = MainMenuUiKit.NewText(t, "Number", theme, null, 8f, MainMenuUiKit.Muted, TextAlignmentOptions.Left);
            RectTransform numRt = row._number.rectTransform;
            numRt.anchorMin = new Vector2(0f, 0.4f);
            numRt.anchorMax = new Vector2(0f, 1f);
            numRt.pivot = new Vector2(0f, 0.5f);
            numRt.offsetMin = new Vector2(ColumnPad, 0f);
            numRt.offsetMax = new Vector2(ColumnPad + NumberColumnWidth, -1f);
            row._title = MainMenuUiKit.NewText(t, "Title", theme, null, 10f, MainMenuUiKit.TextCol, TextAlignmentOptions.Left);
            SetRect(row._title.rectTransform, 0f, TextSplit, ContentLeft, 0.5f, 1f);
            row._title.rectTransform.offsetMax = new Vector2(0f, -2f);
            row._info = MainMenuUiKit.NewText(t, "Info", theme, null, 6.5f, MainMenuUiKit.Muted, TextAlignmentOptions.Left);
            SetRect(row._info.rectTransform, 0f, TextSplit, ContentLeft, 0f, 0.5f);
            row._info.rectTransform.offsetMin = new Vector2(ContentLeft, 2f);
            row._progress = MainMenuUiKit.NewText(t, "Progress", theme, null, 7f, MainMenuUiKit.Gold, TextAlignmentOptions.Right);
            SetRect(row._progress.rectTransform, TextSplit, 1f, 2f, 0.5f, 1f);
            row._progress.rectTransform.offsetMax = new Vector2(-6f, -2f);

            row._weaponIcons = new Image[iconCount];
            RectTransform icons = MainMenuUiKit.NewRect("Icons", t);
            icons.anchorMin = new Vector2(TextSplit, 0f);
            icons.anchorMax = new Vector2(1f, 0.5f);
            icons.offsetMin = new Vector2(0f, 2f);
            icons.offsetMax = new Vector2(-6f, -1f);
            MainMenuUiKit.AddHorizontal(icons.gameObject, 2f, 0, TextAnchor.MiddleRight);
            for (int i = 0; i < iconCount; i++)
            {
                Image icon = MainMenuUiKit.NewImage(icons, "Icon" + i, null, Color.white, false, false);
                MainMenuUiKit.SetLayoutSize(icon.gameObject, 11f, 11f);
                icon.preserveAspect = true;
                row._weaponIcons[i] = icon;
            }
            row._overflow = MainMenuUiKit.NewText(icons, "Overflow", theme, null, 6.5f, MainMenuUiKit.Muted, TextAlignmentOptions.Right);
            MainMenuUiKit.SetLayoutSize(row._overflow.gameObject, 14f, 11f);

            Image badge = MainMenuUiKit.NewPanel(t, "Badge", theme, MainMenuUiKit.Ember);
            var badgeRt = badge.rectTransform;
            badgeRt.anchorMin = badgeRt.anchorMax = new Vector2(0f, 0f);
            badgeRt.pivot = new Vector2(0f, 0f);
            badgeRt.sizeDelta = new Vector2(NumberColumnWidth, 10f);
            badgeRt.anchoredPosition = new Vector2(ColumnPad, 3f);
            badge.raycastTarget = false;
            TextMeshProUGUI badgeText = MainMenuUiKit.NewText(badge.transform, "Text", theme, "slot.run_badge", 6f, MainMenuUiKit.Outline, TextAlignmentOptions.Center);
            MainMenuUiKit.Stretch(badgeText.rectTransform, 0f);
            row._badge = badge.gameObject;
            return row;
        }

        private static void DestroyChild(Transform child)
        {
            if (child == null) return;
            if (Application.isPlaying) Destroy(child.gameObject);
            else DestroyImmediate(child.gameObject);
        }

        private static void SetRect(RectTransform rt, float x0, float x1, float padLeft, float y0 = 0f, float y1 = 1f)
        {
            rt.anchorMin = new Vector2(x0, y0);
            rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = new Vector2(padLeft, 0f);
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>Fills the row from a save summary. <paramref name="icons"/> resolves a weapon id to a sprite (may return null).</summary>
        public void Bind(int index, in SlotSummary summary, Func<string, Sprite> icons)
        {
            _number.text = Loc.Get("slot.slot_fmt").Replace("{0}", SlotSelectLogic.FormatSlotNumber(index));
            if (summary.IsEmpty)
            {
                _title.text = Loc.Get("slot.empty");
                _title.color = MainMenuUiKit.Muted;
                _info.text = string.Empty;
                _progress.text = string.Empty;
                _badge.SetActive(false);
                SetIcons(null, icons);
                return;
            }

            _title.text = string.IsNullOrEmpty(summary.ProfileName) ? Loc.Get("slot.none") : summary.ProfileName;
            _title.color = MainMenuUiKit.TextCol;
            _info.text = Loc.Get("slot.playtime") + " " + SlotSelectLogic.FormatPlayTime(summary.PlaySeconds)
                         + "   " + Loc.Get("slot.last_played") + " " + SlotSelectLogic.FormatLastPlayed(summary.LastPlayedIso);
            _progress.text = SlotSelectLogic.FormatFurthestBiome(summary.FurthestBiome, Loc.Get("slot.biome_fmt"))
                             + "   " + SlotSelectLogic.FormatCompletion(summary.CompletionPercent);
            _badge.SetActive(summary.HasSuspendedRun);
            SetIcons(summary.UnlockedWeaponIds, icons);
        }

        private void SetIcons(string[] ids, Func<string, Sprite> resolver)
        {
            int total = ids != null ? ids.Length : 0;
            for (int i = 0; i < _weaponIcons.Length; i++)
            {
                Sprite sprite = i < total && resolver != null ? resolver(ids[i]) : null;
                bool on = sprite != null;
                _weaponIcons[i].gameObject.SetActive(on);
                if (on) _weaponIcons[i].sprite = sprite;
            }
            int extra = total - _weaponIcons.Length;
            _overflow.text = extra > 0 ? "+" + extra : string.Empty;
            _overflow.gameObject.SetActive(extra > 0);
        }
    }
}
