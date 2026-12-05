using EmberWick.Roguelite.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Plays the UI hover sound when a slider gets hovered by pointer or selected via keyboard / gamepad.</summary>
    public sealed class MainMenuSliderHandleFx : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public void OnPointerEnter(PointerEventData eventData) => MainMenuUiKit.PlaySfx(SfxId.UiHover);
        public void OnSelect(BaseEventData eventData) => MainMenuUiKit.PlaySfx(SfxId.UiHover);
    }
}
