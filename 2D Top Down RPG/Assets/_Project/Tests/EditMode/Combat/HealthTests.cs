using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests
{
    public class HealthTests
    {
        private GameObject _go;
        private Health _health;
        private int _deaths;
        private int _damageEvents;

        private void OnDied(EntityDiedEvent e) => _deaths++;
        private void OnDamage(DamageAppliedEvent e) => _damageEvents++;

        [SetUp]
        public void SetUp()
        {
            EventBus<EntityDiedEvent>.Clear();
            EventBus<DamageAppliedEvent>.Clear();
            _deaths = 0;
            _damageEvents = 0;
            EventBus<EntityDiedEvent>.Subscribe(OnDied);
            EventBus<DamageAppliedEvent>.Subscribe(OnDamage);
            _go = new GameObject("HealthTest");
            _health = _go.AddComponent<Health>();
            _health.SetTeam(Team.Enemy);
            _health.Configure(50f, 0.5f);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus<EntityDiedEvent>.Unsubscribe(OnDied);
            EventBus<DamageAppliedEvent>.Unsubscribe(OnDamage);
            EventBus<EntityDiedEvent>.Clear();
            EventBus<DamageAppliedEvent>.Clear();
            Object.DestroyImmediate(_go);
        }

        private static DamageInfo Hit(float amount, Team team = Team.Player) =>
            new DamageInfo { Amount = amount, SourceTeam = team, Direction = Vector2.right };

        [Test]
        public void Damage_ReducesHealth_AndRaisesEvent()
        {
            DamageResult r = _health.ApplyDamage(Hit(20f));
            Assert.IsTrue(r.Applied);
            Assert.AreEqual(30f, _health.Current);
            Assert.AreEqual(1, _damageEvents);
        }

        [Test]
        public void IFrames_BlockDamage_UntilTimerExpires()
        {
            _health.ApplyDamage(Hit(10f));
            Assert.IsFalse(_health.ApplyDamage(Hit(10f)).Applied);
            _health.Tick(0.6f);
            Assert.IsTrue(_health.ApplyDamage(Hit(10f)).Applied);
            Assert.AreEqual(30f, _health.Current);
        }

        [Test]
        public void IgnoreInvulnerabilityFlag_Bypasses()
        {
            _health.SetInvulnerable(1f);
            DamageInfo info = Hit(10f);
            info.Flags = DamageFlags.IgnoreInvulnerability;
            Assert.IsTrue(_health.ApplyDamage(info).Applied);
        }

        [Test]
        public void Lethal_RaisesDeathOnce_AndIgnoresFurtherDamage()
        {
            DamageResult r = _health.ApplyDamage(Hit(100f));
            Assert.IsTrue(r.Killed);
            Assert.IsTrue(_health.IsDead);
            Assert.AreEqual(1, _deaths);
            Assert.IsFalse(_health.ApplyDamage(Hit(10f)).Applied);
            Assert.AreEqual(1, _deaths);
        }

        [Test]
        public void SameTeam_IsIgnored()
        {
            Assert.IsFalse(_health.ApplyDamage(Hit(10f, Team.Enemy)).Applied);
        }

        [Test]
        public void Heal_ClampsToMax()
        {
            _health.ApplyDamage(Hit(10f));
            _health.Heal(100f);
            Assert.AreEqual(50f, _health.Current);
        }
    }
}
