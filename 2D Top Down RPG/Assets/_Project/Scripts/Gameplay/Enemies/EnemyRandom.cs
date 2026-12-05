using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Resolves the run RNG for enemy systems; falls back to a fixed-seed instance when no RunRandom is registered.</summary>
    public static class EnemyRandom
    {
        private const int FallbackSeed = 1337;
        private static RunRandom _fallback;

        public static RunRandom Get()
        {
            if (Services.TryGet(out RunRandom rng)) return rng;
            return _fallback ?? (_fallback = new RunRandom(FallbackSeed));
        }
    }
}
