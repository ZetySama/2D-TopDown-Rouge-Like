using System;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Short-lived damage window. While active, queries hurtboxes in a circle/arc in front of its position every frame
    /// and hits each target at most once per activation. Place it on a non-rotating child of the attacker.
    /// </summary>
    public sealed class Hitbox : MonoBehaviour
    {
        private const int MaxOverlaps = 32;
        private const int MaxRegistry = 64;
        private const float FullCircleDegrees = 360f;
        private const float MinDistanceSqr = 0.0001f;

        [SerializeField] private Team _team = Team.Player;
        [Tooltip("Extra layers the hitbox may hit besides the opposing hurtbox layer.")]
        [SerializeField] private LayerMask _extraMask;

        private readonly Collider2D[] _overlaps = new Collider2D[MaxOverlaps];
        private readonly IDamageable[] _registry = new IDamageable[MaxRegistry];
        private int _registryCount;
        private ContactFilter2D _filter;
        private DamageInfo _template;
        private float _timeLeft;
        private float _radius;
        private float _arcDegrees;
        private float _forwardOffset;
        private Vector2 _forward = Vector2.right;
        private bool _active;

        public bool IsActive => _active;
        public Team Team { get => _team; set => _team = value; }

        /// <summary>Raised for every target that was actually damaged.</summary>
        public event Action<IDamageable, DamageResult> OnHit;

        /// <summary>Opens the window. Offset is measured along <paramref name="forward"/>; arc >= 360 disables the angle test.</summary>
        public void Activate(in DamageInfo template, float duration, Vector2 forward, float radius, float arcDegrees, float forwardOffset)
        {
            _template = template;
            _template.SourceTeam = _team;
            _timeLeft = duration;
            _forward = forward.sqrMagnitude > MinDistanceSqr ? forward.normalized : Vector2.right;
            _radius = radius;
            _arcDegrees = arcDegrees;
            _forwardOffset = forwardOffset;
            _registryCount = 0;
            _filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = BuildMask() };
            _active = true;
            Scan();
        }

        public void Deactivate()
        {
            _active = false;
            _registryCount = 0;
        }

        private int BuildMask()
        {
            int mask = _extraMask.value;
            if (_team != Team.Enemy) mask |= GameLayers.Mask(GameLayers.EnemyHurtbox);
            if (_team != Team.Player) mask |= GameLayers.Mask(GameLayers.PlayerHurtbox);
            return mask;
        }

        private void Update()
        {
            if (!_active) return;
            Scan();
            _timeLeft -= Time.deltaTime;
            if (_timeLeft <= 0f) Deactivate();
        }

        private void Scan()
        {
            Vector2 origin = transform.position;
            Vector2 center = origin + _forward * _forwardOffset;
            int count = Physics2D.OverlapCircle(center, _radius, _filter, _overlaps);
            float halfArc = _arcDegrees * 0.5f;
            bool arcTest = _arcDegrees < FullCircleDegrees;
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _overlaps[i];
                _overlaps[i] = null;
                if (!col.TryGetComponent(out Hurtbox hurtbox)) continue;
                IDamageable target = hurtbox.Damageable;
                if (target == null || !target.CanReceiveDamage) continue;
                if (_team != Team.Neutral && target.Team == _team) continue;
                if (IsRegistered(target)) continue;

                Vector2 closest = col.ClosestPoint(origin);
                Vector2 to = closest - origin;
                if (arcTest && to.sqrMagnitude > MinDistanceSqr && Vector2.Angle(_forward, to) > halfArc) continue;

                DamageInfo info = _template;
                Vector2 toCenter = (Vector2)target.Transform.position - origin;
                info.Direction = toCenter.sqrMagnitude > MinDistanceSqr ? toCenter.normalized : _forward;
                info.HitPoint = closest;
                DamageResult result = hurtbox.ReceiveHit(in info);
                if (!result.Applied) continue;
                if (_registryCount < MaxRegistry) _registry[_registryCount++] = target;
                OnHit?.Invoke(target, result);
            }
        }

        private bool IsRegistered(IDamageable target)
        {
            for (int i = 0; i < _registryCount; i++)
                if (ReferenceEquals(_registry[i], target)) return true;
            return false;
        }
    }
}
