using EmberWick.Roguelite.Core;
using System.Collections.Generic;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Plain C# counting logic of WaveDirector: wave sizes, spawned / alive tracking and the room-cleared condition.
    /// Alive includes enemies whose spawn telegraph is still running.
    /// </summary>
    public sealed class WaveProgress
    {
        private int[] _sizes = new int[0];
        private int _currentWave = -1;
        private int _spawnedInWave;

        public int WaveCount => _sizes.Length;
        public int CurrentWave => _currentWave;
        public int Alive { get; private set; }
        public int TotalSpawned { get; private set; }
        public int TotalKilled { get; private set; }
        public bool Started => _currentWave >= 0;
        public bool HasMoreWaves => _currentWave + 1 < _sizes.Length;
        public bool CurrentWaveFullySpawned => _currentWave >= 0 && _spawnedInWave >= _sizes[_currentWave];
        public int RemainingToSpawnInWave => _currentWave < 0 ? 0 : _sizes[_currentWave] - _spawnedInWave;
        public bool IsCleared => Started && !HasMoreWaves && CurrentWaveFullySpawned && Alive == 0;

        public void Configure(IReadOnlyList<int> waveSizes)
        {
            _sizes = new int[waveSizes.Count];
            for (int i = 0; i < _sizes.Length; i++) _sizes[i] = waveSizes[i] < 0 ? 0 : waveSizes[i];
            Reset();
        }

        public void Reset()
        {
            _currentWave = -1;
            _spawnedInWave = 0;
            Alive = 0;
            TotalSpawned = 0;
            TotalKilled = 0;
        }

        /// <summary>Starts the next wave. Returns false when none is left.</summary>
        public bool BeginNextWave()
        {
            if (!HasMoreWaves) return false;
            _currentWave++;
            _spawnedInWave = 0;
            return true;
        }

        /// <summary>True when the next wave may start: current one fully spawned and alive count at or below the threshold.</summary>
        public bool CanAdvance(int aliveThreshold) => HasMoreWaves && (!Started || (CurrentWaveFullySpawned && Alive <= aliveThreshold));

        /// <summary>True when another enemy may be started without exceeding the simultaneous cap.</summary>
        public bool CanSpawn(int maxAlive) => Started && RemainingToSpawnInWave > 0 && Alive < maxAlive;

        public void NotifySpawnStarted()
        {
            _spawnedInWave++;
            TotalSpawned++;
            Alive++;
        }

        /// <summary>Registers a tracked enemy death. Returns true when this kill clears the room.</summary>
        public bool NotifyKilled()
        {
            if (Alive <= 0) return false;
            Alive--;
            TotalKilled++;
            return IsCleared;
        }
    }
}
