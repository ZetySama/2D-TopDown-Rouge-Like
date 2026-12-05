using EmberWick.Roguelite.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Plays the UI hover sound when a slider (parent) gets selected.</summary>
    public sealed class MainMenuSliderHandleFx : MonoBehaviour, IPointerEnterHandler
    {
        public void OnPointerEnter(PointerEventData eventData) => MainMenuUiKit.PlaySfx(SfxId.UiHover);
    }
}
