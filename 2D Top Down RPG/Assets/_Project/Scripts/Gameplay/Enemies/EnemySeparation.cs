using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Soft push away from neighbouring enemies, recomputed on an interval. EnemyBrain adds <see cref="Push"/> to its velocity.</summary>
    public sealed class EnemySeparation : MonoBehaviour
    {
        private const int ListCapacity = 16;
        private const int StaggerSlots = 5;
        private const float StaggerStep = 0.02f;
        private const float MinDistance = 0.001f;
        private static int _staggerCounter;

        [SerializeField] private Rigidbody2D _body;
        [SerializeField] private float _interval = 0.1f;
        [Tooltip("Layer mask of enemy body colliders.")]
        [SerializeField] private LayerMask _enemyMask = 1 << GameLayers.Enemy;

        private readonly List<Collider2D> _neighbours = new List<Collider2D>(ListCapacity);
        private ContactFilter2D _filter;
        private float _radius = 0.8f;
        private float _strength = 1f;
        private float _timer;

        public Vector2 Push { get; private set; }

        private void Awake()
        {
            if (_body == null) _body = GetComponent<Rigidbody2D>();
            _filter = new ContactFilter2D { useLayerMask = true, layerMask = _enemyMask, useTriggers = false };
        }

        private void OnEnable()
        {
            Push = Vector2.zero;
            _timer = (_staggerCounter++ % StaggerSlots) * StaggerStep;
        }

        public void Configure(float radius, float strength)
        {
            _radius = radius;
            _strength = strength;
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = _interval;
            Recompute();
        }

        private void Recompute()
        {
            Vector2 origin = _body != null ? _body.position : (Vector2)transform.position;
            _neighbours.Clear();
            Physics2D.OverlapCircle(origin, _radius, _filter, _neighbours);
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < _neighbours.Count; i++)
            {
                Collider2D other = _neighbours[i];
                if (other == null || other.attachedRigidbody == _body) continue;
                Vector2 away = origin - (Vector2)other.transform.position;
                float dist = away.magnitude;
                if (dist >= _radius) continue;
                if (dist < MinDistance) { away = Vector2.right; dist = MinDistance; }
                float weight = 1f - dist / _radius;
                sum += away / dist * weight;
            }
            Push = sum * _strength;
        }
    }
}
