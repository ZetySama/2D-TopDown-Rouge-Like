using System.Collections.Generic;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Caches "cur/max" strings so repeated values never allocate again.</summary>
    public sealed class ValueTextCache
    {
        private readonly Dictionary<long, string> _pairs = new Dictionary<long, string>(64);

        public int Count => _pairs.Count;

        public string Get(int current, int max)
        {
            long key = ((long)current << 32) | (uint)max;
            if (!_pairs.TryGetValue(key, out string s))
            {
                s = current.ToString() + "/" + max.ToString();
                _pairs[key] = s;
            }
            return s;
        }
    }
}
