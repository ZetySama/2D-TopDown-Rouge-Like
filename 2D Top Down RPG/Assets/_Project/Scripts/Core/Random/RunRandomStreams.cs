using System;

namespace EmberWick.Roguelite.Core
{
    /// <summary>Serializable snapshot of all streams.</summary>
    [Serializable]
    public struct RunRandomStreamsState
    {
        public int Seed;
        public RunRandomState Rooms;
        public RunRandomState Loot;
        public RunRandomState Boons;
        public RunRandomState Combat;
    }

    /// <summary>Independent sub-streams derived from the run seed, so e.g. combat rolls never shift loot rolls.</summary>
    public sealed class RunRandomStreams
    {
        private const ulong RoomsSalt = 0xA1B2C3D4E5F60718UL;
        private const ulong LootSalt = 0x1F2E3D4C5B6A7988UL;
        private const ulong BoonsSalt = 0x7766554433221100UL;
        private const ulong CombatSalt = 0xDEADBEEFCAFEF00DUL;
        private const int SeedBits = 32;

        public int Seed { get; private set; }
        public RunRandom Rooms { get; } = new RunRandom();
        public RunRandom Loot { get; } = new RunRandom();
        public RunRandom Boons { get; } = new RunRandom();
        public RunRandom Combat { get; } = new RunRandom();

        public RunRandomStreams(int seed) { Reseed(seed); }

        public void Reseed(int seed)
        {
            Seed = seed;
            ulong baseSeed = (ulong)(uint)seed;
            Rooms.SeedWide((baseSeed << SeedBits) ^ RoomsSalt ^ baseSeed);
            Loot.SeedWide((baseSeed << SeedBits) ^ LootSalt ^ baseSeed);
            Boons.SeedWide((baseSeed << SeedBits) ^ BoonsSalt ^ baseSeed);
            Combat.SeedWide((baseSeed << SeedBits) ^ CombatSalt ^ baseSeed);
        }

        public RunRandomStreamsState GetState() => new RunRandomStreamsState
        {
            Seed = Seed,
            Rooms = Rooms.GetState(),
            Loot = Loot.GetState(),
            Boons = Boons.GetState(),
            Combat = Combat.GetState()
        };

        public void SetState(RunRandomStreamsState state)
        {
            Seed = state.Seed;
            Rooms.SetState(state.Rooms);
            Loot.SetState(state.Loot);
            Boons.SetState(state.Boons);
            Combat.SetState(state.Combat);
        }
    }
}
