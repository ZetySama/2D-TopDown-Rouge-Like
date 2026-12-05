using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Plays a Sprite[] at fixed fps on a SpriteRenderer without an Animator (slash effects etc.). Optional pool despawn at end.</summary>
    public sealed class SpriteSheetPlayer : MonoBehaviour, IPoolable
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Sprite[] _frames;
        [SerializeField] private float _fps = 24f;
        [SerializeField] private bool _loop;
        [SerializeField] private bool _despawnOnComplete = true;

        private float _time;
        private bool _playing;

        public float Duration => _fps > 0f && _frames != null ? _frames.Length / _fps : 0f;

        public void Restart()
        {
            _time = 0f;
            _playing = _frames != null && _frames.Length > 0 && _fps > 0f;
            enabled = _playing;
            if (_playing) _renderer.sprite = _frames[0];
        }

        private void Update()
        {
            if (!_playing) return;
            _time += Time.deltaTime;
            int index = (int)(_time * _fps);
            if (index >= _frames.Length)
            {
                if (_loop) { _time -= Duration; index = (int)(_time * _fps) % _frames.Length; }
                else
                {
                    _playing = false;
                    enabled = false;
                    if (_despawnOnComplete) Despawn();
                    return;
                }
            }
            _renderer.sprite = _frames[index];
        }

        private void Despawn()
        {
            if (Services.TryGet(out IPoolService pool)) pool.Despawn(this);
            else gameObject.SetActive(false);
        }

        public void OnSpawned() { Restart(); }
        public void OnDespawned() { _playing = false; enabled = false; }
    }
}
