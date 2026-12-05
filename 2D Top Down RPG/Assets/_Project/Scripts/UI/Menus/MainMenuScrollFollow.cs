using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Scrolls the parent ScrollRect so a selected child (keyboard / gamepad navigation) stays visible.</summary>
    public sealed class MainMenuScrollFollow : MonoBehaviour, ISelectHandler
    {
        private ScrollRect _scroll;
        private RectTransform _self;

        private void Awake()
        {
            _self = (RectTransform)transform;
            _scroll = GetComponentInParent<ScrollRect>();
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (_scroll == null || _scroll.content == null || _scroll.viewport == null) return;
            RectTransform content = _scroll.content;
            float viewH = _scroll.viewport.rect.height;
            float scrollable = content.rect.height - viewH;
            if (scrollable <= 0f) return;

            // Content pivot is top (y = 1): item local y is in [-contentHeight, 0].
            float centerY = content.InverseTransformPoint(_self.TransformPoint(_self.rect.center)).y;
            float half = _self.rect.height * 0.5f;
            float itemTop = -(centerY + half);
            float itemBottom = -(centerY - half);
            float offset = (1f - _scroll.verticalNormalizedPosition) * scrollable;
            if (itemTop < offset) offset = itemTop;
            else if (itemBottom > offset + viewH) offset = itemBottom - viewH;
            _scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(offset / scrollable);
        }
    }
}
