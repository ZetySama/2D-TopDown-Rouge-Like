using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Game flow facade (registered in Services by the Boot scene). UI may also raise NavigationRequestEvent.</summary>
    public interface IGameFlow
    {
        GameStateId State { get; }
        bool IsLoading { get; }
        /// <summary>Counters of the current run (elites, bosses, damage...).</summary>
        RunTally Tally { get; }
        /// <summary>Loads the Run scene with a fresh run; any suspended run is abandoned.</summary>
        void StartNewRun();
        /// <summary>Loads the Run scene and resumes the slot's suspended run (falls back to a new run when none).</summary>
        void ContinueRun();
        void GoTo(GameStateId target);
        /// <summary>Run scene asks once at start: true when the suspended run must be restored.</summary>
        bool ConsumeResumeRequest();
    }
}
