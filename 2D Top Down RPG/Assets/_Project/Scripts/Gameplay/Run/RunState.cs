using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Serializable snapshot of a run in progress. The room graph is not stored: it is rebuilt from Seed + BiomeIndex.</summary>
    [Serializable]
    public sealed class RunState
    {
        public int Seed;
        public int BiomeIndex;
        public int CurrentNodeId;
        public List<int> VisitedPath = new List<int>();
        public float PlayerHp;
        public float PlayerMaxHp;
        public int Gold;
        public int RoomsCleared;
        public RunRandomStreamsState Rng;
    }
}
