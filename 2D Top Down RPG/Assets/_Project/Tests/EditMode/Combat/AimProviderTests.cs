using System;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EmberWick.Roguelite.Tests.Combat
{
    public class AimProviderTests
    {
        private sealed class FakeInput : IInputService
        {
            public InputActionAsset Actions => null;
            public Vector2 Move { get; set; }
            public Vector2 PointerScreenPosition { get; set; }
            public Vector2 AimStick { get; set; }
            public bool LastUsedGamepad { get; set; }
            public GamepadGlyphStyle ActiveGamepadStyle => GamepadGlyphStyle.Xbox;
            public bool PrimaryHeld => false;
            public bool SecondaryHeld => false;
            public bool IsModalOpen => false;

            public event Action PrimaryPressed { add { } remove { } }
            public event Action PrimaryReleased { add { } remove { } }
            public event Action SecondaryPressed { add { } remove { } }
            public event Action SecondaryReleased { add { } remove { } }
            public event Action DashPressed { add { } remove { } }
            public event Action AbilityPressed { add { } remove { } }
            public event Action InteractPressed { add { } remove { } }
            public event Action PausePressed { add { } remove { } }
            public event Action<bool> InputDeviceChanged { add { } remove { } }
            public event Action BindingsChanged { add { } remove { } }

            public void SetGameplayEnabled(bool enabled) { }
            public void SetUIEnabled(bool enabled) { }
            public void SetModalOpen(bool open) { }
            public string GetBindingLabel(string actionName, bool uiMap = false) => string.Empty;
            public void NotifyBindingsChanged() { }
        }

        [Test]
        public void Gamepad_UsesRightStickPastDeadzone()
        {
            var aim = new AimProvider(0.25f, 0.25f);
            var input = new FakeInput { LastUsedGamepad = true, AimStick = new Vector2(0f, 0.8f) };

            Vector2 dir = aim.Evaluate(input, Vector2.zero, Vector2.left, 0.016f);
            Assert.AreEqual(Vector2.up.x, dir.x, 1e-4f);
            Assert.AreEqual(Vector2.up.y, dir.y, 1e-4f);
        }

        [Test]
        public void Gamepad_FallsBackToMoveDirectionWhenRightStickIdle()
        {
            var aim = new AimProvider(0.25f, 0.25f);
            var input = new FakeInput { LastUsedGamepad = true, AimStick = Vector2.zero };

            Vector2 dir = aim.Evaluate(input, Vector2.zero, new Vector2(1f, 0f), 0.016f);
            Assert.AreEqual(1f, dir.x, 1e-4f);
            Assert.AreEqual(0f, dir.y, 1e-4f);
        }

        [Test]
        public void Gamepad_HoldsRightStickAimBrieflyAfterReleaseBeforeFallingBackToMove()
        {
            var aim = new AimProvider(0.25f, 0.2f);
            var input = new FakeInput { LastUsedGamepad = true, AimStick = Vector2.right };

            aim.Evaluate(input, Vector2.zero, Vector2.left, 0.016f);
            input.AimStick = Vector2.zero;

            // Still inside 0.2s hold window: must NOT snap backward to left movement.
            Vector2 duringHold = aim.Evaluate(input, Vector2.zero, Vector2.left, 0.1f);
            Assert.AreEqual(1f, duringHold.x, 1e-4f);

            // After hold expires: smoothly resumes movement direction.
            Vector2 afterHold = aim.Evaluate(input, Vector2.zero, Vector2.left, 0.15f);
            Assert.AreEqual(-1f, afterHold.x, 1e-4f);
        }

        [Test]
        public void Gamepad_RemembersLastDirectionWhenBothSticksIdle()
        {
            var aim = new AimProvider(0.25f, 0.25f);
            var input = new FakeInput { LastUsedGamepad = true, AimStick = Vector2.zero };

            aim.Evaluate(input, Vector2.zero, Vector2.up, 0.016f);
            Vector2 idle = aim.Evaluate(input, Vector2.zero, Vector2.zero, 0.5f);
            Assert.AreEqual(0f, idle.x, 1e-4f);
            Assert.AreEqual(1f, idle.y, 1e-4f);
        }
    }
}
