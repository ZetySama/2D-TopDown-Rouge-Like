using System;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Scene bridge of the run: creates the <see cref="RunService"/>, registers it in Services and starts a run.
    /// Place on a persistent Run scene object. Start() runs after every OnEnable, so RoomLoader is already listening.
    /// </summary>
    public sealed class RunDirector : MonoBehaviour
    {
        [SerializeField] private BiomeDefinition[] _biomes;
        [SerializeField] private bool _startOnStart = true;
        [Tooltip("0 = pick a fresh seed from the system clock.")]
        [SerializeField] private int _fixedSeed;

        private RunService _run;

        public IRunService Run => _run;

        private void OnEnable()
        {
            if (_biomes == null || _biomes.Length == 0) { Debug.LogError("[RunDirector] No biomes assigned.", this); return; }
            _run = RunService.FromBiomes(_biomes);
            Services.Register<IRunService>(_run);
        }

        private void Start()
        {
            if (_startOnStart && _run != null) StartRun();
        }

        private void OnDisable()
        {
            if (_run == null) return;
            Services.Unregister<IRunService>(_run);
            _run.Dispose();
            _run = null;
        }

        /// <summary>Starts a new run with the fixed seed, or a clock-based one.</summary>
        public void StartRun() => _run?.StartRun(_fixedSeed != 0 ? _fixedSeed : Environment.TickCount);
    }
}
