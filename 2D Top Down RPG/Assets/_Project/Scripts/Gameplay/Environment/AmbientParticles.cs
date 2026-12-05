using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Persistent ambient emitter root (fireflies, leaves): follows the camera so the effect always surrounds the view.</summary>
    public sealed class AmbientParticles : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private Vector2 _offset;

        private void LateUpdate()
        {
            if (_target == null) return;
            Vector3 p = _target.position;
            transform.position = new Vector3(p.x + _offset.x, p.y + _offset.y, 0f);
        }
    }
}
