using EmberWick.Roguelite.Audio;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Composition
{
    /// <summary>
    /// Starts the scene's looping ambience (manifest id, e.g. amb_forest / amb_hub_fire) through the persistent
    /// AudioService — works both with Boot (scene-local Audio root disabled) and when the scene is played directly.
    /// </summary>
    public sealed class AmbienceDirector : MonoBehaviour
    {
        [SerializeField] private string _ambienceId = "amb_forest";

        private void Start()
        {
            if (string.IsNullOrEmpty(_ambienceId)) return;
            if (Services.TryGet<IAudioServiceExtended>(out var audio)) audio.PlayNamed(_ambienceId);
        }
    }
}
