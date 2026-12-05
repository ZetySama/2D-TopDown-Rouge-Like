using DG.Tweening;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>One Altar of Power row: name, description, tier pips, cost and a buy button.</summary>
    public sealed class AltarRowView : MonoBehaviour
    {
        public const int MaxPips = 6;

        [SerializeField] private RectTransform _root;
        [SerializeField] private Button _buy;
        [SerializeField] private TMP_Text _buyLabel;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _description;
        [SerializeField] private TMP_Text _cost;
        [SerializeField] private Image[] _pips = new Image[0];
        [SerializeField] private Image _glow;

        private Tween _fx;

        public Button Buy => _buy;
        public RectTransform Root => _root;

        public static AltarRowView Create(Transform parent, MainMenuTheme theme, Vector2 size)
        {
            Image bg = MainMenuUiKit.NewPanel(parent, "AltarRow", theme, new Color(0.7f, 0.68f, 0.78f, 1f));
            bg.raycastTarget = false;
            var row = bg.gameObject.AddComponent<AltarRowView>();
            row._root = bg.rectTransform;
            MainMenuUiKit.SetLayoutSize(bg.gameObject, size.x, size.y);
            Transform t = bg.transform;

            row._glow = MainMenuUiKit.NewImage(t, "Glow", theme.Pixel, new Color(1f, 0.7f, 0.25f, 0f), false, false);
            MainMenuUiKit.Stretch(row._glow.rectTransform, 0f);

            row._name = MainMenuUiKit.NewText(t, "Name", theme, null, 9f, MainMenuUiKit.TextCol, TextAlignmentOptions.Left);
            Place(row._name.rectTransform, 0f, 0.45f, 0.5f, 1f, 6f);
            row._description = MainMenuUiKit.NewText(t, "Description", theme, null, 6.5f, MainMenuUiKit.Muted, TextAlignmentOptions.Left);
            row._description.textWrappingMode = TextWrappingModes.Normal;
            Place(row._description.rectTransform, 0f, 0.45f, 0f, 0.5f, 6f);

            RectTransform pips = MainMenuUiKit.NewRect("Pips", t);
            pips.anchorMin = new Vector2(0.46f, 0f);
            pips.anchorMax = new Vector2(0.64f, 1f);
            pips.offsetMin = pips.offsetMax = Vector2.zero;
            MainMenuUiKit.AddHorizontal(pips.gameObject, 2f, 0, TextAnchor.MiddleLeft);
            row._pips = new Image[MaxPips];
            for (int i = 0; i < MaxPips; i++)
            {
                Image pip = MainMenuUiKit.NewImage(pips, "Pip" + i, theme.Pixel, MainMenuUiKit.Outline, false, false);
                MainMenuUiKit.SetLayoutSize(pip.gameObject, 6f, 6f);
                row._pips[i] = pip;
            }

            row._cost = MainMenuUiKit.NewText(t, "Cost", theme, null, 7.5f, MainMenuUiKit.Gold, TextAlignmentOptions.Right);
            Place(row._cost.rectTransform, 0.64f, 0.82f, 0f, 1f, 0f);
            row._cost.rectTransform.offsetMax = new Vector2(-4f, 0f);

            row._buy = MainMenuUiKit.NewButton(t, "Buy", theme, "altar.buy", new Vector2(56f, 16f), 7f);
            var buyRt = (RectTransform)row._buy.transform;
            buyRt.anchorMin = buyRt.anchorMax = new Vector2(1f, 0.5f);
            buyRt.pivot = new Vector2(1f, 0.5f);
            buyRt.anchoredPosition = new Vector2(-4f, 0f);
            row._buyLabel = row._buy.GetComponentInChildren<TMP_Text>();
            row._buy.gameObject.AddComponent<MainMenuScrollFollow>();
            return row;
        }

        private static void Place(RectTransform rt, float x0, float x1, float y0, float y1, float padLeft)
        {
            rt.anchorMin = new Vector2(x0, y0);
            rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = new Vector2(padLeft, 0f);
            rt.offsetMax = Vector2.zero;
        }

        public void Bind(in AltarEntryData e)
        {
            _name.text = e.DisplayName;
            _name.color = e.Locked ? MainMenuUiKit.Muted : MainMenuUiKit.TextCol;
            _description.text = e.Description;
            for (int i = 0; i < _pips.Length; i++)
            {
                bool shown = i < e.MaxLevel;
                _pips[i].gameObject.SetActive(shown);
                if (shown) _pips[i].color = i < e.Level ? MainMenuUiKit.Ember : MainMenuUiKit.Outline;
            }

            bool maxed = e.IsMaxed;
            if (maxed || e.Locked)
            {
                _cost.text = string.Empty;
                _buyLabel.text = Loc.Get(maxed ? "altar.maxed" : "altar.locked");
                _buy.interactable = false;
                return;
            }

            _cost.text = FormatCost(e.Cost, e.BossHeartCost);
            _cost.color = e.CanAfford ? MainMenuUiKit.Gold : MainMenuUiKit.Danger;
            _buyLabel.text = Loc.Get("altar.buy");
            _buy.interactable = true; // stays selectable when too expensive: click gives error feedback
        }

        /// <summary>"150 KP" or "300 KP + 1 BK".</summary>
        public static string FormatCost(int ember, int bossHearts)
        {
            string text = ember > 0 ? ember + " " + Loc.Get("hub.ember_short") : string.Empty;
            if (bossHearts > 0)
                text += (text.Length > 0 ? " + " : string.Empty) + bossHearts + " " + Loc.Get("hub.heart_short");
            return text;
        }

        /// <summary>Glow flash + punch, and a pop on the newly filled pip.</summary>
        public void PlayPurchaseFx(int newLevel)
        {
            _fx?.Kill();
            _root.localScale = Vector3.one;
            _glow.color = new Color(1f, 0.7f, 0.25f, 0.8f);
            Sequence s = DOTween.Sequence().SetUpdate(true).SetTarget(this);
            s.Append(_glow.DOFade(0f, 0.55f));
            s.Join(_root.DOPunchScale(Vector3.one * 0.06f, 0.35f, 6, 0.6f));
            int pip = newLevel - 1;
            if (pip >= 0 && pip < _pips.Length)
            {
                _pips[pip].transform.localScale = Vector3.one;
                s.Join(_pips[pip].transform.DOPunchScale(Vector3.one * 1.2f, 0.4f, 5, 0.6f));
            }
            _fx = s;
        }

        /// <summary>Shake used when the player cannot afford the tier.</summary>
        public void PlayDeniedFx()
        {
            _fx?.Kill();
            _root.localScale = Vector3.one;
            _fx = _cost.rectTransform.DOShakeAnchorPos(0.25f, new Vector2(3f, 0f), 18, 90f, false, true).SetUpdate(true);
        }

        private void OnDisable()
        {
            _fx?.Kill();
            _fx = null;
        }
    }
}
