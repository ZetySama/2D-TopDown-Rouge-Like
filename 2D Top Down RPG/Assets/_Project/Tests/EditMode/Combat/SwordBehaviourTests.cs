using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public class SwordBehaviourTests
    {
        private SwordBehaviour _sword;

        [SetUp]
        public void SetUp()
        {
            var combo = new[]
            {
                new AttackDefinition(1f, 0.06f, 0.08f, 0.14f),
                new AttackDefinition(1f, 0.06f, 0.08f, 0.14f),
                new AttackDefinition(1.7f, 0.12f, 0.10f, 0.30f, isHeavy: true)
            };
            var special = new AttackDefinition(1.3f, 0.5f, 0.25f, 0.3f, arcAngle: 360f);
            _sword = new SwordBehaviour(combo, special, 0.35f, 3f);
        }

        [Test]
        public void PhasesAdvance_WithTime()
        {
            Assert.IsTrue(_sword.TryPrimary(0f));
            Assert.AreEqual(WeaponPhase.Windup, _sword.Phase);
            _sword.Tick(0.07f);
            Assert.AreEqual(WeaponPhase.Active, _sword.Phase);
            _sword.Tick(0.15f);
            Assert.AreEqual(WeaponPhase.Recovery, _sword.Phase);
            _sword.Tick(0.29f);
            Assert.AreEqual(WeaponPhase.Idle, _sword.Phase);
        }

        [Test]
        public void CannotStartWhileBusy()
        {
            _sword.TryPrimary(0f);
            Assert.IsFalse(_sword.TryPrimary(0.1f));
        }

        [Test]
        public void ComboContinues_InsideWindow_AndResetsAfter()
        {
            _sword.TryPrimary(0f);
            _sword.Tick(0.3f); // ends at 0.28
            Assert.AreEqual(1, _sword.NextComboIndex(0.3f));
            Assert.AreEqual(0, _sword.NextComboIndex(0.28f + 0.36f));
        }

        [Test]
        public void ThirdHit_ResetsComboToFirst()
        {
            float[] starts = { 0f, 0.29f, 0.58f };
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(_sword.TryPrimary(starts[i]));
                Assert.AreEqual(i, _sword.CurrentComboIndex);
                _sword.Tick(starts[i] + 0.6f > (i < 2 ? starts[i + 1] : 99f) ? (i < 2 ? starts[i + 1] : 99f) : starts[i] + 0.6f);
            }
            float t = 1.2f;
            _sword.Tick(t);
            Assert.AreEqual(0, _sword.NextComboIndex(t));
        }

        [Test]
        public void Special_HasCooldown()
        {
            Assert.IsTrue(_sword.TrySecondary(0f));
            _sword.Tick(2f);
            Assert.IsFalse(_sword.TrySecondary(2f));
            Assert.IsTrue(_sword.TrySecondary(3.1f));
        }

        [Test]
        public void DashCancel_NotDuringActive_AllowedLateInRecovery()
        {
            _sword.TryPrimary(0f);
            _sword.Tick(0.1f);
            Assert.AreEqual(WeaponPhase.Active, _sword.Phase);
            Assert.IsFalse(_sword.CanCancelIntoDash(0.1f));
            _sword.Tick(0.15f);
            Assert.IsFalse(_sword.CanCancelIntoDash(0.15f)); // start of recovery
            Assert.IsTrue(_sword.CanCancelIntoDash(0.25f));
        }

        [Test]
        public void AttackSpeed_ShortensPhases()
        {
            _sword.AttackSpeed = 2f;
            _sword.TryPrimary(0f);
            _sword.Tick(0.15f);
            Assert.AreEqual(WeaponPhase.Idle, _sword.Phase);
        }
    }
}
