using System.Collections.Generic;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Owns the current run: seeded streams, biome room graph and the player's position in it.</summary>
    public interface IRunService
    {
        bool IsActive { get; }
        RunState State { get; }
        RoomGraph Graph { get; }
        RoomNode CurrentNode { get; }
        BiomeDefinition CurrentBiome { get; }
        RunRandomStreams Random { get; }
        int BiomeCount { get; }

        /// <summary>Starts a fresh run at the Start node of biome 0.</summary>
        void StartRun(int seed);
        /// <summary>Resumes a run from a saved state (graph is rebuilt from the seed).</summary>
        void Restore(RunState state);
        /// <summary>Exits of the current node. The returned list is reused; do not keep it.</summary>
        IReadOnlyList<RoomNode> GetExits();
        /// <summary>Moves to an exit of the current node. False when the node is not a valid exit.</summary>
        bool ChooseExit(int nodeId);
        /// <summary>Called after the boss is cleared: next biome, or run victory when it was the last one.</summary>
        void CompleteBiome();
        void EndRun(bool victory);
        void AddGold(int amount);
        /// <summary>Copies live values (RNG, hp) into <see cref="State"/> and returns it.</summary>
        RunState Capture();
    }
}
