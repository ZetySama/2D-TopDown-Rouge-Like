using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Plain decision of <see cref="SceneSystemsGuard"/>: which scene objects duplicate what the Boot scene owns.</summary>
    public static class SceneSystemsGuardLogic
    {
        /// <summary>True when a Boot flow is running and <paramref name="objectName"/> is one of the Boot-owned object names.</summary>
        public static bool ShouldSuppress(bool flowActive, string objectName, IReadOnlyList<string> bootOwnedNames)
        {
            if (!flowActive || bootOwnedNames == null || string.IsNullOrEmpty(objectName)) return false;
            for (int i = 0; i < bootOwnedNames.Count; i++)
                if (bootOwnedNames[i] == objectName) return true;
            return false;
        }
    }

    /// <summary>
    /// Put on every content scene (MainMenu, Hub, Run). When the Boot scene's <see cref="GameFlowController"/> exists, the
    /// scene-local audio stack ("Audio" root), EventSystems and AudioListeners are switched off before any other Awake so
    /// they do not duplicate Boot's. "Systems" (Bootstrapper: time, pool, input, RNG) is kept because every gameplay
    /// scene needs it; Bootstrapper keeps services alive on unload while the flow exists (see KeepServices).
    /// Without Boot (direct Play of a scene) nothing happens. Bootstrapper registers a silent IAudioService; the guard
    /// puts Boot's real audio services back in Start.
    /// </summary>
    [DefaultExecutionOrder(-2000)]
    public sealed class SceneSystemsGuard : MonoBehaviour
    {
        [Tooltip("Root object names switched off when Boot owns them.")]
        [SerializeField] private string[] _bootOwnedNames = { "Audio" };

        private IAudioService _audio;

        private void Awake()
        {
            bool flow = GameFlowController.KeepServices;
            if (!flow) return;
            Services.TryGet(out _audio);

            GameObject[] roots = gameObject.scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (SceneSystemsGuardLogic.ShouldSuppress(true, roots[i].name, _bootOwnedNames)) roots[i].SetActive(false);
            }
            for (int i = 0; i < roots.Length; i++)
            {
                if (!roots[i].activeSelf) continue;
                EventSystem[] systems = roots[i].GetComponentsInChildren<EventSystem>(true);
                for (int s = 0; s < systems.Length; s++) systems[s].gameObject.SetActive(false);
                AudioListener[] listeners = roots[i].GetComponentsInChildren<AudioListener>(true);
                for (int l = 0; l < listeners.Length; l++) listeners[l].enabled = false;
            }
        }

        private void Start()
        {
            if (_audio != null) Services.Register(_audio);
        }
    }
}
