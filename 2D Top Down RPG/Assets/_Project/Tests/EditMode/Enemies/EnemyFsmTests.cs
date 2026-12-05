using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public class EnemyFsmTests
    {
        private const float Dt = 0.1f;
        private const float Near = 3f;
        private const float Far = 50f;
        private const float Epsilon = 0.001f;

        private static EnemyFsm Create()
        {
            return new EnemyFsm(new EnemyFsmConfig
            {
                TelegraphTime = 0.5f, ActiveTime = 0.3f, RecoverTime = 0.8f, Cooldown = 2f, DetectionRange = 10f
            });
        }

        private static void TickFor(EnemyFsm fsm, float seconds, float distance)
        {
            // Last tick carries a tiny epsilon so float accumulation never leaves a phase one tick short.
            int steps = (int)(seconds / Dt + 0.5f);
            for (int i = 0; i < steps - 1; i++) fsm.Tick(Dt, distance);
            if (steps > 0) fsm.Tick(Dt + Epsilon, distance);
        }

        [Test]
        public void Idle_BecomesChase_WhenTargetInDetectionRange()
        {
            var fsm = Create();
            fsm.Tick(Dt, Far);
            Assert.AreEqual(EnemyState.Idle, fsm.State);
            fsm.Tick(Dt, Near);
            Assert.AreEqual(EnemyState.Chase, fsm.State);
        }

        [Test]
        public void Chase_ReturnsToIdle_WhenTargetLost()
        {
            var fsm = Create();
            fsm.Tick(Dt, Near);
            fsm.Tick(Dt, -1f);
            Assert.AreEqual(EnemyState.Idle, fsm.State);
        }

        [Test]
        public void FullAttackCycle_FollowsTelegraphAttackRecoverChase()
        {
            var fsm = Create();
            fsm.Tick(Dt, Near);
            Assert.IsTrue(fsm.BeginTelegraph());
            Assert.AreEqual(EnemyState.Telegraph, fsm.State);

            TickFor(fsm, 0.5f, Near);
            Assert.AreEqual(EnemyState.Attack, fsm.State);

            TickFor(fsm, 0.3f, Near);
            Assert.AreEqual(EnemyState.Recover, fsm.State);

            TickFor(fsm, 0.8f, Near);
            Assert.AreEqual(EnemyState.Chase, fsm.State);
        }

        [Test]
        public void BeginTelegraph_Rejected_WhileOnCooldown()
        {
            var fsm = Create();
            fsm.Tick(Dt, Near);
            fsm.BeginTelegraph();
            TickFor(fsm, 0.5f + 0.3f + 0.8f, Near);
            Assert.AreEqual(EnemyState.Chase, fsm.State);
            Assert.IsFalse(fsm.CanBeginAttack, "cooldown (2s) started on Recover and outlasts it");
            Assert.IsFalse(fsm.BeginTelegraph());
            TickFor(fsm, 1.2f + Dt, Near);
            Assert.IsTrue(fsm.CanBeginAttack);
        }

        [Test]
        public void BeginTelegraph_Rejected_FromIdleAfterBusy()
        {
            var fsm = Create();
            fsm.Tick(Dt, Near);
            fsm.BeginTelegraph();
            Assert.IsFalse(fsm.BeginTelegraph());
        }

        [Test]
        public void FinishAttack_EndsActivePhaseEarly()
        {
            var fsm = Create();
            fsm.Tick(Dt, Near);
            fsm.BeginTelegraph();
            TickFor(fsm, 0.5f, Near);
            Assert.AreEqual(EnemyState.Attack, fsm.State);
            fsm.FinishAttack();
            Assert.AreEqual(EnemyState.Recover, fsm.State);
            Assert.Greater(fsm.CooldownRemaining, 0f);
        }

        [Test]
        public void Stun_InterruptsTelegraph_AndReturnsToChase()
        {
            var fsm = Create();
            fsm.Tick(Dt, Near);
            fsm.BeginTelegraph();
            fsm.Stun(1.5f);
            Assert.AreEqual(EnemyState.Stunned, fsm.State);
            TickFor(fsm, 1.4f, Near);
            Assert.AreEqual(EnemyState.Stunned, fsm.State);
            TickFor(fsm, 0.2f, Near);
            Assert.AreEqual(EnemyState.Chase, fsm.State);
        }

        [Test]
        public void Die_IsTerminal()
        {
            var fsm = Create();
            fsm.Tick(Dt, Near);
            fsm.Die();
            Assert.AreEqual(EnemyState.Dead, fsm.State);
            fsm.Stun(1f);
            TickFor(fsm, 5f, Near);
            Assert.AreEqual(EnemyState.Dead, fsm.State);
            Assert.IsFalse(fsm.BeginTelegraph());
        }

        [Test]
        public void StateChanged_FiresInOrder()
        {
            var fsm = Create();
            var seen = new System.Collections.Generic.List<EnemyState>();
            fsm.StateChanged += (from, to) => seen.Add(to);
            fsm.Tick(Dt, Near);
            fsm.BeginTelegraph();
            TickFor(fsm, 0.5f, Near);
            CollectionAssert.AreEqual(new[] { EnemyState.Chase, EnemyState.Telegraph, EnemyState.Attack }, seen);
        }

        [Test]
        public void Normalized_ReflectsTelegraphProgress()
        {
            var fsm = Create();
            fsm.Tick(Dt, Near);
            fsm.BeginTelegraph();
            TickFor(fsm, 0.3f, Near);
            Assert.AreEqual(0.6f, fsm.Normalized, 0.01f);
        }

        [Test]
        public void Reset_ClearsCooldownAndState()
        {
            var fsm = Create();
            fsm.Tick(Dt, Near);
            fsm.BeginTelegraph();
            fsm.FinishAttack();
            fsm.Die();
            fsm.Reset();
            Assert.AreEqual(EnemyState.Idle, fsm.State);
            Assert.AreEqual(0f, fsm.CooldownRemaining);
        }
    }

    public class PoiseTrackerTests
    {
        [Test]
        public void Disabled_WhenMaxZero()
        {
            var poise = new PoiseTracker();
            poise.Configure(0f, 3f);
            Assert.IsFalse(poise.Damage(100f));
        }

        [Test]
        public void Breaks_WhenDrained_AndOnlyOnce()
        {
            var poise = new PoiseTracker();
            poise.Configure(60f, 3f);
            Assert.IsFalse(poise.Damage(40f));
            Assert.IsTrue(poise.Damage(25f));
            Assert.IsFalse(poise.Damage(10f), "already broken");
        }

        [Test]
        public void Regenerates_AfterQuietDelay()
        {
            var poise = new PoiseTracker();
            poise.Configure(60f, 3f);
            poise.Damage(30f);
            poise.Tick(2.9f);
            Assert.AreEqual(30f, poise.Current, 0.001f);
            poise.Tick(0.2f);
            Assert.AreEqual(60f, poise.Current, 0.001f);
        }
    }
}
