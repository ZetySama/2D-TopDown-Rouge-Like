using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Resolves a world-space aim direction from mouse or gamepad and remembers the last valid one.
    /// Keeps the right-stick aim for a short grace window after release so twin-stick shots never snap backward to movement.
    /// </summary>
    public sealed class AimProvider
    {
        public const float DefaultStickHoldSeconds = 0.25f;
        private const float MinSqr = 0.0001f;

        private readonly float _stickDeadzoneSqr;
        private readonly float _stickHoldDuration;
        private Camera _camera;
        private Vector2 _last = Vector2.down;
        private float _stickHoldRemaining;

        public AimProvider(float stickDeadzone, float stickHoldSeconds = DefaultStickHoldSeconds)
        {
            _stickDeadzoneSqr = stickDeadzone * stickDeadzone;
            _stickHoldDuration = stickHoldSeconds > 0f ? stickHoldSeconds : 0f;
        }

        public Vector2 Last => _last;
        public void SetCamera(Camera camera) => _camera = camera;

        public Vector2 Evaluate(IInputService input, Vector2 origin, Vector2 moveDir, float dt = 0f)
        {
            if (input == null) return _last;
            if (input.LastUsedGamepad)
            {
                Vector2 stick = input.AimStick;
                if (stick.sqrMagnitude > _stickDeadzoneSqr)
                {
                    _last = stick.normalized;
                    _stickHoldRemaining = _stickHoldDuration;
                }
                else
                {
                    if (_stickHoldRemaining > 0f)
                        _stickHoldRemaining = dt > 0f ? Mathf.Max(0f, _stickHoldRemaining - dt) : 0f;
                    if (_stickHoldRemaining <= 0f && moveDir.sqrMagnitude > MinSqr)
                        _last = moveDir.normalized;
                }
            }
            else if (_camera != null)
            {
                _stickHoldRemaining = 0f;
                Vector3 world = _camera.ScreenToWorldPoint(new Vector3(input.PointerScreenPosition.x, input.PointerScreenPosition.y, -_camera.transform.position.z));
                Vector2 delta = (Vector2)world - origin;
                if (delta.sqrMagnitude > MinSqr) _last = delta.normalized;
            }
            return _last;
        }
    }
}
