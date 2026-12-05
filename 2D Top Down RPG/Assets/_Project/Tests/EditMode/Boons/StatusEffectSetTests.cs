using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public class StatusEffectSetTests
    {
        private StatusEffectSet _set;

        [SetUp]
        public void SetUp() => _set = new StatusEffectSet(new StatusEffectConfig());

        [Test]
        public void Burn_TicksFivePerSecondForThreeSeconds()
        {
            _set.ApplyBurn(3f, 5f);
            float total = 0f;
            for (int i = 0; i < 32; i++) { _set.Advance(0.125f); total += _set.FireDamage; }
            Assert.AreEqual(15f, total, 0.01f);
            Assert.IsFalse(_set.IsBurning);
        }

        [Test]
        public void Burn_ReapplyRefreshesDurationWithoutStacking()
        {
            _set.ApplyBurn(3f, 5f);
            _set.Advance(2f);
            _set.ApplyBurn(3f, 5f);
            float total = 0f;
            for (int i = 0; i < 32; i++) { _set.Advance(0.125f); total += _set.FireDamage; }
            Assert.AreEqual(15f, total, 0.01f);
        }

        [Test]
        public void Poison_StacksUpToMaxAndSlowsAtTen()
        {
            _set.ApplyPoison(4, 5f, 1.5f);
            _set.ApplyPoison(20, 5f, 1.5f);
            Assert.AreEqual(10, _set.PoisonStacks);
            Assert.AreEqual(0.85f, _set.SpeedMultiplier, 0.0001f);
            _set.Advance(1f);
            Assert.AreEqual(15f, _set.PoisonDamage, 0.01f);
        }

        [Test]
        public void Chill_ThreeStacksFreeze_ThenImmunity()
        {
            Assert.IsFalse(_set.ApplyChill(1));
            Assert.AreEqual(0.88f, _set.SpeedMultiplier, 0.0001f);
            Assert.IsFalse(_set.ApplyChill(1));
            Assert.IsTrue(_set.ApplyChill(1));
            Assert.IsTrue(_set.IsFrozen);
            Assert.AreEqual(0f, _set.SpeedMultiplier);
            _set.Advance(1.3f);
            Assert.IsFalse(_set.IsFrozen);
            Assert.IsTrue(_set.FreezeExpired);
            Assert.IsFalse(_set.ApplyChill(3)); // immune
            _set.Advance(4.1f);
            Assert.IsTrue(_set.ApplyChill(3));
        }

        [Test]
        public void BreakFreeze_EndsFreezeAndGivesImmunity()
        {
            _set.ApplyChill(3);
            Assert.AreEqual(1.5f, _set.FrozenDamageMultiplier, 0.0001f);
            Assert.IsTrue(_set.BreakFreeze());
            Assert.IsFalse(_set.IsFrozen);
            Assert.IsTrue(_set.IsFreezeImmune);
            Assert.IsFalse(_set.BreakFreeze());
        }

        [Test]
        public void Stun_StopsMovementUntilExpired()
        {
            _set.ApplyStun(1.5f);
            Assert.AreEqual(0f, _set.SpeedMultiplier);
            _set.Advance(1.6f);
            Assert.AreEqual(1f, _set.SpeedMultiplier);
        }

        [Test]
        public void Slow_AppliesToSpeedAndAttackSpeed_AndExpires()
        {
            _set.ApplySlow(0.5f, 4f);
            Assert.AreEqual(0.5f, _set.SpeedMultiplier, 0.0001f);
            Assert.AreEqual(0.5f, _set.AttackSpeedMultiplier, 0.0001f);
            _set.Advance(4.1f);
            Assert.AreEqual(1f, _set.SpeedMultiplier, 0.0001f);
        }

        [Test]
        public void DelayedBlastQueue_PopsInDueOrder()
        {
            var q = new DelayedBlastQueue(2);
            q.Schedule(new PendingBlast { DueTime = 2f });
            q.Schedule(new PendingBlast { DueTime = 1f });
            Assert.IsFalse(q.TryPopDue(0.5f, out _));
            Assert.IsTrue(q.TryPopDue(3f, out PendingBlast first));
            Assert.AreEqual(1f, first.DueTime);
            Assert.IsTrue(q.TryPopDue(3f, out PendingBlast second));
            Assert.AreEqual(2f, second.DueTime);
        }

        [Test]
        public void Bow_ChargeReleaseFiresChargedShotAndEarlyReleaseCancels()
        {
            var primary = new AttackDefinition(1f, 0.08f, 0.02f, 0.35f);
            var special = new AttackDefinition(4f, 0f, 0.05f, 0.25f);
            var bow = new BowBehaviour(primary, special, 1f, 0.8f, 0.3f);
            Assert.IsTrue(bow.TrySecondary(0f));
            bow.SetSecondaryHeld(true);
            bow.Tick(1.1f);
            Assert.IsTrue(bow.IsFullyCharged);
            bow.SetSecondaryHeld(false);
            bow.Tick(1.2f);
            Assert.AreEqual(WeaponPhase.Active, bow.Phase);
            Assert.AreEqual(ShotKind.Charged, bow.PendingShot.Kind);

            bow.Cancel();
            Assert.IsTrue(bow.TrySecondary(5f));
            bow.SetSecondaryHeld(false);
            bow.Tick(5.1f); // 10% charge, below minimum
            Assert.AreEqual(WeaponPhase.Idle, bow.Phase);
        }
    }
}
