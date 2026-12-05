using System;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>One icon of the HUD boon strip; reports pointer hover to <see cref="BoonStripView"/> for the tooltip.</summary>
    public sealed class BoonStripSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private RectTransform _rect;
        [SerializeField] private Image _icon;
        [SerializeField] private Image _border;
        [SerializeField] private Image _glow;
        [SerializeField] private TMP_Text _level;

        public event Action<BoonStripSlot> HoverEntered;
        public event Action<BoonStripSlot> HoverExited;

        public RectTransform Rect => _rect;
        public Image Glow => _glow;
        public BoonCardData Data { get; private set; }

        public void SetData(in BoonCardData data)
        {
            Data = data;
            _icon.sprite = data.Icon;
            _icon.enabled = data.Icon != null;
            _border.color = BoonRarityPalette.GetRarityColor(data.Rarity);
            Color glow = _border.color;
            glow.a = 0f;
            _glow.color = glow;
            _level.text = data.Level > 1 ? BoonLevelPips.Roman(data.Level - 1) : string.Empty;
        }

        public void OnPointerEnter(PointerEventData eventData) => HoverEntered?.Invoke(this);

        public void OnPointerExit(PointerEventData eventData) => HoverExited?.Invoke(this);
    }
}
