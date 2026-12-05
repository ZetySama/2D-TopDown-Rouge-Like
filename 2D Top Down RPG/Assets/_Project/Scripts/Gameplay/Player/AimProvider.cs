using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Resolves a world-space aim direction from mouse or gamepad and remembers the last valid one.</summary>
    public sealed class AimProvider
    {
        private const float MinSqr = 0.0001f;
        private readonly float _stickDeadzoneSqr;
        private Camera _camera;
        private Vector2 _last = Vector2.down;

        public AimProvider(float stickDeadzone) { _stickDeadzoneSqr = stickDeadzone * stickDeadzone; }

        public Vector2 Last => _last;
        public void SetCamera(Camera camera) => _camera = camera;

        public Vector2 Evaluate(IInputService input, Vector2 origin, Vector2 moveDir)
        {
            if (input == null) return _last;
            if (input.LastUsedGamepad)
            {
                Vector2 stick = input.AimStick;
                if (stick.sqrMagnitude > _stickDeadzoneSqr) _last = stick.normalized;
                else if (moveDir.sqrMagnitude > MinSqr) _last = moveDir.normalized;
            }
            else if (_camera != null)
            {
                Vector3 world = _camera.ScreenToWorldPoint(new Vector3(input.PointerScreenPosition.x, input.PointerScreenPosition.y, -_camera.transform.position.z));
                Vector2 delta = (Vector2)world - origin;
                if (delta.sqrMagnitude > MinSqr) _last = delta.normalized;
            }
            return _last;
        }
    }
}
