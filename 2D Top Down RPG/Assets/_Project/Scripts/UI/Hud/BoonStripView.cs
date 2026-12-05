using DG.Tweening;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Bottom-left row of owned boon icons. New boons pop in with a punch and glow, upgrades punch the existing icon;
    /// hovering an icon shows a tooltip (title + description). Slots are pre-built (no Instantiate).
    /// </summary>
    public sealed class BoonStripView : MonoBehaviour
    {
        [SerializeField] private BoonStripSlot[] _slots;
        [SerializeField] private RectTransform _tooltip;
        [SerializeField] private CanvasGroup _tooltipGroup;
        [SerializeField] private TMP_Text _tooltipTitle;
        [SerializeField] private TMP_Text _tooltipBody;
        [SerializeField] private Vector2 _tooltipOffset = new Vector2(0f, 4f);
        [SerializeField] private float _punchStrength = 0.6f;
        [SerializeField] private float _punchDuration = 0.35f;
        [SerializeField] private float _glowDuration = 0.5f;

        private int _used;

        private void Awake()
        {
            BoonUiText.Ensure();
            for (int i = 0; i < _slots.Length; i++) _slots[i].gameObject.SetActive(false);
            HideTooltip();
        }

        private void OnEnable()
        {
            EventBus<BoonAcquiredEvent>.Subscribe(OnAcquired);
            EventBus<GameStateChangedEvent>.Subscribe(OnStateChanged);
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].HoverEntered += ShowTooltip;
                _slots[i].HoverExited += OnHoverExited;
            }
        }

        private void OnDisable()
        {
            EventBus<BoonAcquiredEvent>.Unsubscribe(OnAcquired);
            EventBus<GameStateChangedEvent>.Unsubscribe(OnStateChanged);
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].HoverEntered -= ShowTooltip;
                _slots[i].HoverExited -= OnHoverExited;
                DOTween.Kill(_slots[i].Rect);
                DOTween.Kill(_slots[i].Glow);
            }
        }

        private void OnStateChanged(GameStateChangedEvent e)
        {
            // A finished run returns to Hub / menu: the strip starts empty again.
            if (e.To == GameStateId.Hub || e.To == GameStateId.MainMenu) Clear();
        }

        /// <summary>Hides all icons.</summary>
        public void Clear()
        {
            for (int i = 0; i < _used; i++)
            {
                DOTween.Kill(_slots[i].Rect);
                _slots[i].Rect.localScale = Vector3.one;
                _slots[i].gameObject.SetActive(false);
            }
            _used = 0;
            HideTooltip();
        }

        private void OnAcquired(BoonAcquiredEvent e)
        {
            int index = IndexOf(e.Card.Id);
            bool isNew = index < 0;
            if (isNew)
            {
                if (_used >= _slots.Length) return;
                index = _used++;
                _slots[index].gameObject.SetActive(true);
            }
            BoonStripSlot slot = _slots[index];
            slot.SetData(e.Card);

            DOTween.Kill(slot.Rect);
            slot.Rect.localScale = Vector3.one;
            slot.Rect.DOPunchScale(Vector3.one * (isNew ? _punchStrength * 1.5f : _punchStrength), _punchDuration, 8, 0.6f)
                .SetTarget(slot.Rect).SetUpdate(true);

            DOTween.Kill(slot.Glow);
            Color g = slot.Glow.color;
            g.a = 1f;
            slot.Glow.color = g;
            slot.Glow.DOFade(0f, _glowDuration).SetTarget(slot.Glow).SetUpdate(true);
        }

        private int IndexOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (int i = 0; i < _used; i++)
                if (string.Equals(_slots[i].Data.Id, id)) return i;
            return -1;
        }

        private void ShowTooltip(BoonStripSlot slot)
        {
            if (_tooltip == null) return;
            _tooltipTitle.text = slot.Data.Title;
            _tooltipTitle.color = BoonRarityPalette.GetRarityColor(slot.Data.Rarity);
            _tooltipBody.text = slot.Data.Description;
            Vector3 anchor = _tooltip.parent.InverseTransformPoint(slot.Rect.position);
            Rect r = slot.Rect.rect;
            _tooltip.localPosition = anchor + new Vector3(_tooltipOffset.x - r.width * slot.Rect.pivot.x, _tooltipOffset.y + r.height * (1f - slot.Rect.pivot.y), 0f);
            _tooltipGroup.alpha = 1f;
        }

        private void OnHoverExited(BoonStripSlot slot) => HideTooltip();

        private void HideTooltip()
        {
            if (_tooltipGroup != null) _tooltipGroup.alpha = 0f;
        }
    }
}
