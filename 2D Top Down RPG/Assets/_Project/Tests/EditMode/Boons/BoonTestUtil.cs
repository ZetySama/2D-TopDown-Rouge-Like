using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEngine;

namespace EmberWick.Roguelite.Tests
{
    internal static class BoonTestUtil
    {
        private static int s_source;

        public static BoonDefinition Make(string id, Rarity min = Rarity.Common, BoonCategory cat = BoonCategory.Damage,
            bool duo = false, string[] prereq = null, int levels = 3, float damagePerLevel = 0.1f)
        {
            var def = ScriptableObject.CreateInstance<BoonDefinition>();
            var lv = new BoonLevel[levels];
            for (int i = 0; i < levels; i++)
                lv[i] = new BoonLevel("+{0}", (i + 1) * 10f,
                    new[] { new BoonStatMod(StatType.Damage, ModifierKind.PercentAdd, damagePerLevel * (i + 1)) }, null);
            def.Configure(id, ++s_source, cat, DamageElement.None, min, 1f, duo, prereq, null, null, id, lv);
            return def;
        }

        public static StatBlock Stats()
        {
            var s = new StatBlock();
            s.SetBase(StatType.Damage, 1f);
            return s;
        }
    }
}
