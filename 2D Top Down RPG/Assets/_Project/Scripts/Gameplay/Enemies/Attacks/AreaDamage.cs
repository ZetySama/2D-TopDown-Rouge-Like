using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Allocation-free circular area damage against hurtboxes. One instance per attack component (owns its buffers).</summary>
    public sealed class AreaDamage
    {
        private const int MaxOverlaps = 32;
        private const float MinDistanceSqr = 0.0001f;

        private readonly Collider2D[] _overlaps = new Collider2D[MaxOverlaps];
        private readonly IDamageable[] _hit = new IDamageable[MaxOverlaps];
        private ContactFilter2D _filter;

        public AreaDamage(int layerMask)
        {
            _filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = layerMask };
        }

        /// <summary>Damages every distinct IDamageable inside the circle except <paramref name="self"/>. Returns the number actually hurt.</summary>
        public int Apply(Vector2 center, float radius, in DamageInfo template, Transform self)
        {
            int count = Physics2D.OverlapCircle(center, radius, _filter, _overlaps);
            int hitCount = 0;
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _overlaps[i];
                _overlaps[i] = null;
                if (col == null || !col.TryGetComponent(out Hurtbox hurtbox)) continue;
                IDamageable target = hurtbox.Damageable;
                if (target == null || !target.CanReceiveDamage) continue;
                if (self != null && target.Transform.IsChildOf(self)) continue;
                if (Contains(target, hitCount)) continue;

                DamageInfo info = template;
                Vector2 toTarget = (Vector2)target.Transform.position - center;
                info.Direction = toTarget.sqrMagnitude > MinDistanceSqr ? toTarget.normalized : Vector2.up;
                info.HitPoint = col.ClosestPoint(center);
                DamageResult result = hurtbox.ReceiveHit(in info);
                if (!result.Applied) continue;
                _hit[hitCount++] = target;
            }
            for (int i = 0; i < hitCount; i++) _hit[i] = null;
            return hitCount;
        }

        private bool Contains(IDamageable target, int hitCount)
        {
            for (int i = 0; i < hitCount; i++)
                if (ReferenceEquals(_hit[i], target)) return true;
            return false;
        }
    }
}
