using System;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Pure damage math: base x multipliers x stat, with a crit roll supplied by the caller (seeded RNG).</summary>
    public static class DamageCalculator
    {
        public const float MinDamage = 1f;

        /// <summary>Computes the final damage amount. <paramref name="roll01"/> returns a value in [0,1).</summary>
        public static float ComputeAmount(float baseDamage, float attackMultiplier, float damageStat,
            float critChance, float critMultiplier, Func<float> roll01, out bool critical)
        {
            float amount = baseDamage * attackMultiplier * damageStat;
            critical = roll01 != null && critChance > 0f && roll01() < Mathf.Clamp01(critChance);
            if (critical) amount *= critMultiplier;
            return Mathf.Max(MinDamage, Mathf.Round(amount));
        }

        /// <summary>Builds a full DamageInfo template for an attack. Direction/HitPoint are filled in by the Hitbox per target.</summary>
        public static DamageInfo Build(float baseDamage, float attackMultiplier, float damageStat,
            float critChance, float critMultiplier, Func<float> roll01,
            Team sourceTeam, GameObject source, float knockback, float hitstopScale,
            DamageFlags flags = DamageFlags.None, DamageElement element = DamageElement.None)
        {
            float amount = ComputeAmount(baseDamage, attackMultiplier, damageStat, critChance, critMultiplier, roll01, out bool crit);
            if (crit) flags |= DamageFlags.Critical;
            return new DamageInfo
            {
                Amount = amount,
                Element = element,
                Flags = flags,
                Knockback = knockback,
                SourceTeam = sourceTeam,
                Source = source,
                HitstopScale = hitstopScale
            };
        }
    }
}
