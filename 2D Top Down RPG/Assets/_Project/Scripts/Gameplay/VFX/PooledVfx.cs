using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Pooled particle effect: plays on spawn and returns itself to the pool when its lifetime ends. Uses scaled time (freezes with hitstop).</summary>
    public sealed class PooledVfx : MonoBehaviour, IPoolable
    {
        [SerializeField] private ParticleSystem[] _particles;
        [Tooltip("Seconds before despawn. 0 = derived from the particle systems.")]
        [SerializeField] private float _lifetime;

        private float _remaining;
        private float _resolvedLifetime;
        private bool _active;

        private void Awake()
        {
            if (_particles == null || _particles.Length == 0) _particles = GetComponentsInChildren<ParticleSystem>(true);
            _resolvedLifetime = _lifetime;
            if (_resolvedLifetime <= 0f)
            {
                for (int i = 0; i < _particles.Length; i++)
                {
                    ParticleSystem.MainModule m = _particles[i].main;
                    float t = m.duration + m.startLifetime.constantMax;
                    if (t > _resolvedLifetime) _resolvedLifetime = t;
                }
            }
        }

        public void OnSpawned()
        {
            _remaining = _resolvedLifetime;
            _active = true;
            for (int i = 0; i < _particles.Length; i++)
            {
                _particles[i].Clear(true);
                _particles[i].Play(true);
            }
        }

        public void OnDespawned()
        {
            _active = false;
            for (int i = 0; i < _particles.Length; i++) _particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void Update()
        {
            if (!_active) return;
            _remaining -= Time.deltaTime;
            if (_remaining > 0f) return;
            _active = false;
            if (Services.TryGet(out IPoolService pool)) pool.Despawn(this);
            else gameObject.SetActive(false);
        }
    }
}
