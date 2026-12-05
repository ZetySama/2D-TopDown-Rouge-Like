using System;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Data for one attack step (combo hit or special). Times in seconds, distances in world units.</summary>
    [Serializable]
    public sealed class AttackDefinition
    {
        [SerializeField] private float _damageMultiplier = 1f;
        [SerializeField] private float _windup = 0.06f;
        [SerializeField] private float _activeTime = 0.08f;
        [SerializeField] private float _recovery = 0.14f;
        [SerializeField] private float _hitboxRadius = 1.4f;
        [Tooltip("Offset of the hit circle centre along the aim direction.")]
        [SerializeField] private float _hitboxOffset;
        [SerializeField] private float _arcAngle = 120f;
        [Tooltip("Push distance in units over the default knockback duration.")]
        [SerializeField] private float _knockback = 1f;
        [SerializeField] private float _lungeDistance = 0.3f;
        [SerializeField] private float _hitstopScale = 1f;
        [SerializeField] private bool _isHeavy;
        [Tooltip("Visual sweep of the held weapon in degrees.")]
        [SerializeField] private float _swingArcDegrees = 120f;
        [Tooltip("Camera shake strength for this attack (consumed by the feel layer).")]
        [SerializeField] private float _cameraShake;

        public AttackDefinition() { }

        public AttackDefinition(float damageMultiplier, float windup, float activeTime, float recovery,
            float hitboxRadius = 1.4f, float arcAngle = 120f, float knockback = 1f, float lungeDistance = 0.3f,
            float hitstopScale = 1f, bool isHeavy = false, float swingArcDegrees = 120f, float cameraShake = 0f)
        {
            _damageMultiplier = damageMultiplier; _windup = windup; _activeTime = activeTime; _recovery = recovery;
            _hitboxRadius = hitboxRadius; _arcAngle = arcAngle; _knockback = knockback; _lungeDistance = lungeDistance;
            _hitstopScale = hitstopScale; _isHeavy = isHeavy; _swingArcDegrees = swingArcDegrees; _cameraShake = cameraShake;
        }

        public float DamageMultiplier => _damageMultiplier;
        public float Windup => _windup;
        public float ActiveTime => _activeTime;
        public float Recovery => _recovery;
        public float HitboxRadius => _hitboxRadius;
        public float HitboxOffset => _hitboxOffset;
        public float ArcAngle => _arcAngle;
        public float Knockback => _knockback;
        public float LungeDistance => _lungeDistance;
        public float HitstopScale => _hitstopScale;
        public bool IsHeavy => _isHeavy;
        public float SwingArcDegrees => _swingArcDegrees;
        public float CameraShake => _cameraShake;
    }
}
