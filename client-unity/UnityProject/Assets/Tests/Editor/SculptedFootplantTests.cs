using NUnit.Framework;
using Roguehalla.Client;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedFootplantTests
    {
        [Test]
        public void AContactNeedsAnAirborneToGroundTransition()
        {
            var latch = new FootContactLatch();
            Assert.That(latch.Land(true, 0), Is.False, "First observation seeds the foot.");
            Assert.That(latch.Land(true, .06f), Is.False, "Planted hysteresis.");
            Assert.That(latch.Land(true, .08f), Is.False, "Lift.");
            Assert.That(latch.Land(true, .05f), Is.False, "Not yet at the landing threshold.");
            Assert.That(latch.Land(true, .04f), Is.True);
            Assert.That(latch.Land(true, 0), Is.False, "No repeat on a planted foot.");
            latch.Reset();
            Assert.That(latch.Land(true, 0), Is.False, "A cut cannot stamp.");
        }

        [Test]
        public void IndependentFeetAndUnreliableSamplesDoNotCreateContacts()
        {
            var right = new FootContactLatch();
            var left = new FootContactLatch();
            right.Land(false, .2f);
            left.Land(true, 0);
            Assert.That(right.Land(true, 0), Is.True);
            Assert.That(left.Land(true, 0), Is.False);
            left.Land(false, 0);
            Assert.That(left.Land(true, 0), Is.True);
            right.Land(true, float.NaN);
            Assert.That(right.Land(true, 0), Is.False);
            right.Land(false, .2f);
            Assert.That(right.Land(true, -.13f), Is.False, "Deep penetration is rejected.");
            right.Reset();
            Assert.That(right.Land(true, .01f), Is.False);
        }
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void InvalidGroundReseedsTheFoot(float clearance)
        {
            var step = new FootContactLatch();
            Assert.IsFalse(step.Land(false, .2f));
            Assert.IsFalse(step.Land(true, clearance));
            Assert.IsFalse(step.Land(true, .001f));
            Assert.IsFalse(step.Land(false, .07f));
            Assert.IsTrue(step.Land(true, .02f));
            Assert.IsFalse(step.Land(true, .025f));
        }
    }
}
