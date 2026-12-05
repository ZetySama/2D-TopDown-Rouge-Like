using System;
using DG.Tweening;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>No-op audio implementation registered until the Audio module (Phase 8) replaces it.</summary>
    public sealed class SilentAudioService : IAudioService
    {
        public void PlaySfx(SfxId id, Vector3 position) { }
        public void PlaySfx(SfxId id) { }
        public void PlayMusic(MusicId id, float fadeSeconds = 1f) { }
        public void StopMusic(float fadeSeconds = 1f) { }
    }

    /// <summary>
    /// Scene entry point. Registers the scene's service components into <see cref="Services"/>, creates the seeded
    /// run RNG, initialises DOTween and tears everything down again on destroy. Runs before every other script.
    /// CameraFxService registers itself, so it is intentionally not handled here.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class Bootstrapper : MonoBehaviour
    {
        private const int TweenCapacity = 200;
        private const int SequenceCapacity = 50;

        [SerializeField] private TimeService _time;
        [SerializeField] private PoolService _pool;
        [SerializeField] private InputService _input;
        [Tooltip("0 = derive a seed from the system tick count.")]
        [SerializeField] private int _runSeed;

        private IAudioService _audio;
        private RunRandomStreams _random;
        private bool _registered;

        public RunRandomStreams Random => _random;

        private void Awake()
        {
            if (_registered) return;
            _registered = true;

            DOTween.Init(true, true, LogBehaviour.ErrorsOnly).SetCapacity(TweenCapacity, SequenceCapacity);

            if (_time != null) Services.Register<ITimeService>(_time);
            else Debug.LogError("Bootstrapper: TimeService reference is missing.", this);
            if (_pool != null) Services.Register<IPoolService>(_pool);
            else Debug.LogError("Bootstrapper: PoolService reference is missing.", this);
            // Boot-owned persistent InputService wins (keeps LastUsedGamepad and live rebindings across scenes).
            if (Services.Has<IInputService>())
            {
                if (_input != null) _input.enabled = false;
            }
            else if (_input != null) Services.Register<IInputService>(_input);
            else Debug.LogError("Bootstrapper: InputService reference is missing.", this);

            // A real AudioService (Boot scene or this scene's Audio root) wins; Silent only fills the gap.
            if (!Services.Has<IAudioService>())
            {
                _audio = new SilentAudioService();
                Services.Register<IAudioService>(_audio);
            }

            int seed = _runSeed != 0 ? _runSeed : Environment.TickCount;
            _random = new RunRandomStreams(seed);
            Services.Register<RunRandomStreams>(_random);
        }

        private void OnDestroy()
        {
            if (!_registered) return;
            _registered = false;
            if (GameFlowController.KeepServices) return; // Boot-scene flow owns persistent services and event handlers
            Services.Reset();
            EventBusRegistry.ClearAll();
        }
    }
}
