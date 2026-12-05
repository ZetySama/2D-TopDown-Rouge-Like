using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public class AttackTokenServiceTests
    {
        [Test]
        public void Acquire_RespectsLimit()
        {
            var svc = new AttackTokenService(3);
            var a = new object(); var b = new object(); var c = new object(); var d = new object();
            Assert.IsTrue(svc.TryAcquire(a));
            Assert.IsTrue(svc.TryAcquire(b));
            Assert.IsTrue(svc.TryAcquire(c));
            Assert.IsFalse(svc.TryAcquire(d));
            Assert.AreEqual(3, svc.InUse);
        }

        [Test]
        public void Acquire_IsIdempotentPerOwner()
        {
            var svc = new AttackTokenService(1);
            var a = new object();
            Assert.IsTrue(svc.TryAcquire(a));
            Assert.IsTrue(svc.TryAcquire(a));
            Assert.AreEqual(1, svc.InUse);
        }

        [Test]
        public void Release_FreesSlotForOthers()
        {
            var svc = new AttackTokenService(1);
            var a = new object(); var b = new object();
            svc.TryAcquire(a);
            Assert.IsFalse(svc.TryAcquire(b));
            svc.Release(a);
            Assert.IsFalse(svc.Has(a));
            Assert.IsTrue(svc.TryAcquire(b));
        }

        [Test]
        public void Release_OfUnknownOwner_IsHarmless()
        {
            var svc = new AttackTokenService(2);
            svc.Release(new object());
            Assert.AreEqual(0, svc.InUse);
        }

        [Test]
        public void SetMaxTokens_RaisesLimit_AndNeverRevokes()
        {
            var svc = new AttackTokenService(3);
            var owners = new object[4];
            for (int i = 0; i < 3; i++) { owners[i] = new object(); svc.TryAcquire(owners[i]); }
            owners[3] = new object();
            Assert.IsFalse(svc.TryAcquire(owners[3]));
            svc.SetMaxTokens(4);
            Assert.IsTrue(svc.TryAcquire(owners[3]));
            svc.SetMaxTokens(1);
            Assert.AreEqual(4, svc.InUse);
            Assert.IsFalse(svc.TryAcquire(new object()));
        }

        [Test]
        public void NullOwner_Rejected()
        {
            Assert.IsFalse(new AttackTokenService(3).TryAcquire(null));
        }
    }
}
