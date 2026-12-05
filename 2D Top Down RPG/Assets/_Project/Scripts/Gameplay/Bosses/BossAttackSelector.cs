using System.Collections.Generic;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Weighted attack pick over a phase's attack list that avoids repeating the previous attack when an alternative exists. Allocation-free after construction.</summary>
    public sealed class BossAttackSelector
    {
        private const int InitialCapacity = 8;

        private readonly List<float> _scratch = new List<float>(InitialCapacity);

        /// <summary>Returns the chosen index into <paramref name="weights"/>, or -1 when nothing is selectable.</summary>
        public int Pick(RunRandom rng, IReadOnlyList<float> weights, int lastIndex)
        {
            if (weights == null || weights.Count == 0) return -1;
            _scratch.Clear();
            int positive = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                float w = weights[i] > 0f ? weights[i] : 0f;
                if (w > 0f) positive++;
                _scratch.Add(w);
            }
            if (positive == 0) return -1;
            if (positive > 1 && lastIndex >= 0 && lastIndex < _scratch.Count) _scratch[lastIndex] = 0f;
            return rng.WeightedIndex(_scratch);
        }
    }
}
