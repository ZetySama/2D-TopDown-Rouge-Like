using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Art direction of a 3-direction enemy sprite set (west is the east art flipped).</summary>
    public enum EnemyDir { South = 0, East = 1, North = 2 }

    /// <summary>Pure direction helpers for <see cref="EnemyAnimatorBridge"/> (same rule as PlayerAnimator).</summary>
    public static class EnemyFacing
    {
        public const int DirCount = 3;
        private const float HorizontalBias = 0.8f;

        /// <summary>|x| &gt; |y| * 0.8 → East, otherwise North when y &gt; 0, else South.</summary>
        public static EnemyDir Select(float x, float y)
        {
            if (Mathf.Abs(x) > Mathf.Abs(y) * HorizontalBias) return EnemyDir.East;
            return y > 0f ? EnemyDir.North : EnemyDir.South;
        }

        /// <summary>
        /// Picks the direction whose clip exists: the wanted one, else East. Returns -1 when nothing directional exists
        /// (caller falls back to the legacy single-direction state name). The mask has bit (1 &lt;&lt; EnemyDir) set per available direction.
        /// </summary>
        public static int Resolve(EnemyDir wanted, int availableMask)
        {
            if ((availableMask & (1 << (int)wanted)) != 0) return (int)wanted;
            if ((availableMask & (1 << (int)EnemyDir.East)) != 0) return (int)EnemyDir.East;
            return -1;
        }

        /// <summary>The sprite is mirrored only for east art (or legacy single-direction art); south/north art is never flipped.</summary>
        public static bool ShouldFlip(int resolvedDir, bool facingRight, bool artFacesRight)
        {
            if (resolvedDir == (int)EnemyDir.South || resolvedDir == (int)EnemyDir.North) return false;
            return artFacesRight ? !facingRight : facingRight;
        }
    }
}
