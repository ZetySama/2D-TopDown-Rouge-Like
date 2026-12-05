using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Bouncing orb primary; secondary casts a delayed area blast with a cooldown.</summary>
    public sealed class StaffBehaviour : RangedBehaviourBase
    {
        private readonly float _blastCooldown;
        private float _blastReady;

        public StaffBehaviour(AttackDefinition primary, AttackDefinition special, float blastCooldown) : base(primary, special)
        {
            _blastCooldown = blastCooldown;
        }

        public bool IsBlastReady(float now) => SpecialDef != null && now >= _blastReady;

        public override bool TrySecondary(float now)
        {
            Tick(now);
            if (Phase != WeaponPhase.Idle || !IsBlastReady(now)) return false;
            _blastReady = now + _blastCooldown;
            Begin(SpecialDef, new ShotRequest(ShotKind.Blast, SpecialDef.DamageMultiplier, 1f, SpecialDef), true, now, true);
            return true;
        }
    }

    /// <summary>A scheduled blast waiting for its detonation time.</summary>
    public struct PendingBlast
    {
        public Vector2 Position;
        public float DueTime;
        public float Radius;
        public DamageInfo Template;
    }

    /// <summary>Fixed-capacity queue of delayed blasts (telegraph then explosion). No allocations.</summary>
    public sealed class DelayedBlastQueue
    {
        private readonly PendingBlast[] _items;
        private int _count;

        public DelayedBlastQueue(int capacity) { _items = new PendingBlast[Mathf.Max(1, capacity)]; }

        public int Count => _count;

        /// <summary>Adds a blast; when full the oldest one is dropped.</summary>
        public void Schedule(in PendingBlast blast)
        {
            if (_count == _items.Length)
            {
                for (int i = 1; i < _count; i++) _items[i - 1] = _items[i];
                _count--;
            }
            _items[_count++] = blast;
        }

        /// <summary>Removes and returns the earliest blast that is due.</summary>
        public bool TryPopDue(float now, out PendingBlast blast)
        {
            int best = -1;
            for (int i = 0; i < _count; i++)
                if (_items[i].DueTime <= now && (best < 0 || _items[i].DueTime < _items[best].DueTime)) best = i;
            if (best < 0) { blast = default; return false; }
            blast = _items[best];
            _items[best] = _items[--_count];
            return true;
        }

        public void Clear() => _count = 0;
    }
}
