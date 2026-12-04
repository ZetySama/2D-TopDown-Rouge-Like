using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EmberWick.Roguelite.Core
{
    /// <summary>Single owner of Time.timeScale. Pause beats hitstop beats slow-mo.</summary>
    public interface ITimeService
    {
        bool IsPaused { get; }
        bool IsInHitstop { get; }
        /// <summary>Freeze gameplay for a short real-time duration (hit feedback). Overlapping requests keep the longest.</summary>
        void RequestHitstop(float seconds);
        /// <summary>Scale time for a real-time duration (e.g. last kill slow-mo). Overlapping requests keep the slowest.</summary>
        void RequestSlowMotion(float timeScale, float seconds);
        void SetPaused(bool paused);
        void ClearAll();
    }

    /// <summary>Optional callbacks for pooled objects.</summary>
    public interface IPoolable
    {
        void OnSpawned();
        void OnDespawned();
    }

    /// <summary>Prefab-keyed object pools. Gameplay never calls Instantiate/Destroy directly.</summary>
    public interface IPoolService
    {
        void Prewarm(Component prefab, int count);
        T Spawn<T>(T prefab, Vector3 position, Quaternion rotation, Transform parent = null) where T : Component;
        void Despawn(Component instance);
        /// <summary>Despawns after a scaled-time delay.</summary>
        void Despawn(Component instance, float delay);
        void DespawnAll();
    }

    /// <summary>Gameplay + UI input with device-agnostic aim. Events fire on press/release (performed/canceled).</summary>
    public interface IInputService
    {
        InputActionAsset Actions { get; }
        Vector2 Move { get; }
        /// <summary>Pointer position in screen pixels (mouse).</summary>
        Vector2 PointerScreenPosition { get; }
        /// <summary>Right stick vector; zero when not used.</summary>
        Vector2 AimStick { get; }
        bool LastUsedGamepad { get; }
        bool PrimaryHeld { get; }
        bool SecondaryHeld { get; }

        event Action PrimaryPressed;
        event Action PrimaryReleased;
        event Action SecondaryPressed;
        event Action SecondaryReleased;
        event Action DashPressed;
        event Action AbilityPressed;
        event Action InteractPressed;
        event Action PausePressed;

        void SetGameplayEnabled(bool enabled);
        void SetUIEnabled(bool enabled);
    }

    /// <summary>Camera feedback (Cinemachine impulse, zoom punch). Intensities are pre-multiplied by accessibility settings inside the service.</summary>
    public interface ICameraFxService
    {
        void Shake(float strength, Vector2 direction);
        void ZoomPunch(float amount, float duration);
        void SetFollowTarget(Transform target);
    }

    /// <summary>Plays sounds by id. Implemented in EmberWick.Audio (Phase 8); a silent stub is registered until then.</summary>
    public interface IAudioService
    {
        void PlaySfx(SfxId id, Vector3 position);
        void PlaySfx(SfxId id);
        void PlayMusic(MusicId id, float fadeSeconds = 1f);
        void StopMusic(float fadeSeconds = 1f);
    }
}
