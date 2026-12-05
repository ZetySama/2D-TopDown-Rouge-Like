using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Hub run door action: asks the game flow to continue the suspended run or start a new one (UnityEvent target of a HubInteractable).</summary>
    public sealed class HubRunGate : MonoBehaviour
    {
        public void StartRun() => EventBus<NavigationRequestEvent>.Raise(new NavigationRequestEvent { Target = GameStateId.Combat });
    }
}
