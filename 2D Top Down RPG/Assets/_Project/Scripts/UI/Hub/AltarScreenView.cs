using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Altar of Power screen: tiered list (name, description, level pips, cost, buy). Standalone view: the hub controller
    /// feeds it with <see cref="SetEntries"/> and reacts to <see cref="PurchaseRequested"/> (entry id), then calls
    /// SetEntries again; a level increase plays the purchase animation automatically.
    /// </summary>
    public sealed class AltarScreenView : MainMenuScreenBase
    {
        [SerializeField] private int _prebuiltRows = 10;
        [SerializeField] private Vector2 _rowSize = new Vector2(346f, 32f);
        [SerializeField] private RectTransform _content;
        [SerializeField] private TMP_Text _emberText;
        [SerializeField] private TMP_Text _heartText;
        [SerializeField] private Button _close;
        [SerializeField] private AltarRowView[] _builtRows = new AltarRowView[0];

        private readonly List<AltarRowView> _rows = new List<AltarRowView>();
        private AltarEntryData[] _entries = new AltarEntryData[0];
        private readonly Dictionary<string, int> _lastLevels = new Dictionary<string, int>();
        private int _focusRow;

        /// <summary>Raised with the entry id when the player confirms buying the next tier.</summary>
        public event Action<string> PurchaseRequested;

        protected override void BuildContent()
        {
            Transform root = transform;
            Image dim = MainMenuUiKit.NewImage(root, "Dim", Theme.Pixel, new Color(0.04f, 0.03f, 0.06f, 0.88f), false, true);
            MainMenuUiKit.Stretch(dim.rectTransform, 0f);

            TextMeshProUGUI title = MainMenuUiKit.NewText(root, "Title", Theme, "altar.title", 14f, MainMenuUiKit.Ember, TextAlignmentOptions.Center);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.sizeDelta = new Vector2(300f, 20f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -8f);

            _emberText = BuildBalance(root, "EmberBalance", new Vector2(-12f, -12f), "hub.ember_short");
            _heartText = BuildBalance(root, "HeartBalance", new Vector2(-12f, -24f), "hub.heart_short");

            RectTransform listRoot = MainMenuUiKit.Center("List", root, new Vector2(_rowSize.x + 14f, 188f), new Vector2(0f, -8f));
            ScrollRect scroll = MainMenuUiKit.NewScroll(listRoot, "Scroll", out _content, 4f, 2);
            MainMenuUiKit.Stretch((RectTransform)scroll.transform, 0f);
            _builtRows = new AltarRowView[_prebuiltRows];
            for (int i = 0; i < _prebuiltRows; i++)
            {
                _builtRows[i] = AltarRowView.Create(_content, Theme, _rowSize);
                _builtRows[i].gameObject.SetActive(false);
            }

            _close = MainMenuUiKit.NewButton(root, "Close", Theme, "menu.close", new Vector2(90f, 16f));
            var rt = (RectTransform)_close.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 6f);
        }

        private TextMeshProUGUI BuildBalance(Transform parent, string name, Vector2 pos, string shortKey)
        {
            TextMeshProUGUI t = MainMenuUiKit.NewText(parent, name, Theme, null, 8f, MainMenuUiKit.Gold, TextAlignmentOptions.Right);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(1f, 1f);
            t.rectTransform.pivot = new Vector2(1f, 1f);
            t.rectTransform.sizeDelta = new Vector2(90f, 10f);
            t.rectTransform.anchoredPosition = pos;
            return t;
        }

        protected override void OnWire()
        {
            _rows.Clear();
            for (int i = 0; i < _builtRows.Length; i++) AddRowListener(_builtRows[i], i, true);
            _close.onClick.AddListener(RaiseBack);
            EventBus<CurrencyChangedEvent>.Subscribe(OnCurrencyChanged);
            SetBalances(0, 0);
        }

        protected override void OnUnwire()
        {
            EventBus<CurrencyChangedEvent>.Unsubscribe(OnCurrencyChanged);
            for (int i = 0; i < _rows.Count; i++) if (_rows[i] != null) _rows[i].Buy.onClick.RemoveAllListeners();
            if (_close != null) _close.onClick.RemoveListener(RaiseBack);
        }

        private void AddRowListener(AltarRowView row, int index, bool add)
        {
            if (add) _rows.Add(row);
            row.Buy.onClick.AddListener(() => OnBuyClicked(index));
        }

        private AltarRowView GetRow(int index)
        {
            while (_rows.Count <= index)
            {
                AltarRowView row = AltarRowView.Create(_content, Theme, _rowSize);
                AddRowListener(row, _rows.Count, true);
            }
            return _rows[index];
        }

        // ---- Public API -----------------------------------------------------------------

        /// <summary>Replaces the list. A higher level than before for the same id plays the purchase animation.</summary>
        public void SetEntries(AltarEntryData[] entries)
        {
            _entries = entries ?? new AltarEntryData[0];
            for (int i = 0; i < _entries.Length; i++)
            {
                AltarRowView row = GetRow(i);
                row.gameObject.SetActive(true);
                row.Bind(in _entries[i]);
                bool had = _lastLevels.TryGetValue(_entries[i].Id ?? string.Empty, out int previous);
                if (had && _entries[i].Level > previous)
                {
                    row.PlayPurchaseFx(_entries[i].Level);
                    MainMenuUiKit.PlaySfx(SfxId.Purchase);
                }
                _lastLevels[_entries[i].Id ?? string.Empty] = _entries[i].Level;
            }
            for (int i = _entries.Length; i < _rows.Count; i++) _rows[i].gameObject.SetActive(false);
            SetupNavigation();
            if (IsOpen) EnsureValidSelection();
        }

        private void SetupNavigation()
        {
            Selectable first = null;
            Selectable prev = null;
            for (int i = 0; i < _entries.Length; i++)
            {
                Button buy = _rows[i].Buy;
                if (buy == null || !buy.interactable) continue;
                if (first == null) first = buy;
                if (prev != null)
                {
                    Navigation prevNav = prev.navigation;
                    prevNav.selectOnDown = buy;
                    prev.navigation = prevNav;
                }
                buy.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = prev, selectOnDown = _close };
                prev = buy;
            }
            if (first != null && _close != null)
            {
                Navigation firstNav = first.navigation;
                firstNav.selectOnUp = _close;
                first.navigation = firstNav;
                _close.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = prev, selectOnDown = first };
            }
        }

        private void EnsureValidSelection()
        {
            UnityEngine.EventSystems.EventSystem es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return;
            GameObject current = es.currentSelectedGameObject;
            Selectable sel = current != null ? current.GetComponent<Selectable>() : null;
            if (current != null && current.activeInHierarchy && sel != null && sel.IsInteractable()) return;
            MainMenuUiKit.Select(FirstSelected());
        }

        /// <summary>Sets the balances shown in the header (also updated from CurrencyChangedEvent).</summary>
        public void SetBalances(int emberShards, int bossHearts)
        {
            _emberText.text = emberShards + " " + Loc.Get("hub.ember_short");
            _heartText.text = bossHearts + " " + Loc.Get("hub.heart_short");
        }

        private void OnCurrencyChanged(CurrencyChangedEvent e)
        {
            if (e.Currency == Currency.EmberShards) _emberText.text = e.Amount + " " + Loc.Get("hub.ember_short");
            else if (e.Currency == Currency.BossHearts) _heartText.text = e.Amount + " " + Loc.Get("hub.heart_short");
        }

        // ---- Handlers -------------------------------------------------------------------

        private void OnBuyClicked(int index)
        {
            if (index < 0 || index >= _entries.Length) return;
            _focusRow = index;
            AltarEntryData e = _entries[index];
            if (e.Locked || e.IsMaxed) return;
            if (!e.CanAfford)
            {
                MainMenuUiKit.PlaySfx(SfxId.UiError);
                _rows[index].PlayDeniedFx();
                return;
            }
            PurchaseRequested?.Invoke(e.Id);
        }

        protected override GameObject FirstSelected()
        {
            if (_entries.Length > 0)
            {
                if (_focusRow >= 0 && _focusRow < _entries.Length && _rows[_focusRow].Buy.interactable)
                    return _rows[_focusRow].Buy.gameObject;
                for (int i = 0; i < _entries.Length; i++)
                    if (_rows[i].Buy.interactable) return _rows[i].Buy.gameObject;
            }
            return _close != null ? _close.gameObject : null;
        }
    }
}
