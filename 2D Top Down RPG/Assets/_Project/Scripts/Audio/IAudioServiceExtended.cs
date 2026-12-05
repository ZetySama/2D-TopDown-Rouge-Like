using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Audio
{
    /// <summary>Audio features beyond Core's IAudioService. Registered by AudioService alongside it.</summary>
    public interface IAudioServiceExtended : IAudioService
    {
        /// <summary>0 = exploration layer only, 1 = full combat layer. Smoothed internally.</summary>
        void SetCombatIntensity(float intensity01);
        /// <summary>Temporarily lowers music volume (boss dialogue). amount 0..1 is the fraction removed; released after duration.</summary>
        void Duck(float amount, float duration);
        /// <summary>Starts a looping sfx (idempotent per id), e.g. low-health heartbeat.</summary>
        void StartLoop(SfxId id);
        void StopLoop(SfxId id, float fadeSeconds = 0.2f);
        /// <summary>Plays a voice/ambience clip by manifest id (voice_grumhal_intro).</summary>
        void PlayNamed(string id);
        void SetListener(UnityEngine.Transform listener);
    }
}
