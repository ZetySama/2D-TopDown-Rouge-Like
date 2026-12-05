using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Loops a Sprite[] on a SpriteRenderer at fixed fps without an Animator (campfire, torch). Starts on enable.</summary>
    public sealed class PropFrameAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Sprite[] _frames;
        [SerializeField, Min(0.1f)] private float _fps = 10f;

        private float _offset;

        private void OnEnable()
        {
            if (_renderer == null || _frames == null || _frames.Length == 0) { enabled = false; return; }
            Vector3 p = transform.position;
            _offset = Mathf.Abs(p.x * 0.37f + p.y * 0.73f);
        }

        private void Update()
        {
            int index = (int)((Time.time + _offset) * _fps) % _frames.Length;
            _renderer.sprite = _frames[index];
        }
    }
}
