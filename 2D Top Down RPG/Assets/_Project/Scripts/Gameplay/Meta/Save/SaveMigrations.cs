using System;
using System.Collections.Generic;

namespace EmberWick.Roguelite.Gameplay
{
    public enum MigrationResult { UpToDate, Migrated, TooNew, MissingStep, Invalid }

    /// <summary>
    /// Version upgrade chain. A step registered for version N upgrades a loaded <see cref="SaveData"/> from N to N+1
    /// (new fields already carry their defaults after JsonUtility parsing; steps fix up semantics / renamed data).
    /// Example for a future v2: <c>migrations.Add(1, d =&gt; d.unlockedAspects.Clear());</c> and bump <see cref="SaveData.CurrentVersion"/>.
    /// </summary>
    public sealed class SaveMigrations
    {
        private readonly Dictionary<int, Action<SaveData>> _steps = new Dictionary<int, Action<SaveData>>();

        public SaveMigrations(int currentVersion = SaveData.CurrentVersion) { CurrentVersion = currentVersion; }

        public int CurrentVersion { get; }

        /// <summary>The chain shipped with the game (v1 is the only version, so it is empty).</summary>
        public static SaveMigrations CreateDefault() => new SaveMigrations();

        public SaveMigrations Add(int fromVersion, Action<SaveData> step)
        {
            _steps[fromVersion] = step ?? throw new ArgumentNullException(nameof(step));
            return this;
        }

        public MigrationResult Migrate(SaveData data)
        {
            if (data == null || data.saveVersion <= 0) return MigrationResult.Invalid;
            if (data.saveVersion > CurrentVersion) return MigrationResult.TooNew;
            if (data.saveVersion == CurrentVersion) return MigrationResult.UpToDate;
            while (data.saveVersion < CurrentVersion)
            {
                if (!_steps.TryGetValue(data.saveVersion, out Action<SaveData> step)) return MigrationResult.MissingStep;
                step(data);
                data.saveVersion++;
            }
            return MigrationResult.Migrated;
        }
    }
}
