using EmberWick.Roguelite.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Plays UiHover when the pointer enters or the element gets selected (used by the reroll button).</summary>
    public sealed class BoonUiHoverSfx : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public void OnPointerEnter(PointerEventData eventData) => BoonUiAudio.Play(SfxId.UiHover);

        public void OnSelect(BaseEventData eventData) => BoonUiAudio.Play(SfxId.UiHover);
    }
}
