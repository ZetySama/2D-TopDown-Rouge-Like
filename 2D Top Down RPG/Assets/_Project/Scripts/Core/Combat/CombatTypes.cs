using System;
using UnityEngine;

namespace EmberWick.Roguelite.Core
{
    public enum Team { Neutral = 0, Player = 1, Enemy = 2 }

    public enum DamageElement { None = 0, Fire = 1, Poison = 2, Ice = 3, Lightning = 4 }

    [Flags]
    public enum DamageFlags
    {
        None = 0,
        Heavy = 1 << 0,
        Projectile = 1 << 1,
        DamageOverTime = 1 << 2,
        Critical = 1 << 3,
        Finisher = 1 << 4,
        IgnoreInvulnerability = 1 << 5
    }

    /// <summary>Everything a hit carries. Built by attackers (via DamageCalculator), consumed by IDamageable.</summary>
    public struct DamageInfo
    {
        public float Amount;
        public DamageElement Element;
        public DamageFlags Flags;
        /// <summary>Knockback impulse in world units per second applied along Direction.</summary>
        public float Knockback;
        /// <summary>Normalized direction from attacker to target.</summary>
        public Vector2 Direction;
        public Vector2 HitPoint;
        public Team SourceTeam;
        public GameObject Source;
        /// <summary>Multiplier on the default hitstop for this hit (heavy finisher > 1).</summary>
        public float HitstopScale;

        public bool IsCritical => (Flags & DamageFlags.Critical) != 0;
        public bool IsHeavy => (Flags & DamageFlags.Heavy) != 0;
    }

    public struct DamageResult
    {
        public bool Applied;
        public float FinalAmount;
        public bool Killed;
        public static DamageResult Ignored => default;
    }

    /// <summary>Anything that can be hit: player, enemies, destructibles, bosses.</summary>
    public interface IDamageable
    {
        Team Team { get; }
        bool CanReceiveDamage { get; }
        Transform Transform { get; }
        DamageResult ApplyDamage(in DamageInfo info);
    }
}
