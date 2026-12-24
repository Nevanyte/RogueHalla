using NUnit.Framework;
using Roguehalla.Net.Ui;

namespace Roguehalla.Net.Tests
{
    /// <summary>When the own figure may gather (ADR 0008, amendment of 2026-12-23): it starts a pose and nothing else.</summary>
    public sealed class OwnSwingTests
    {
        const double Step = 50, Longest = 190;

        // Through reflection, so that these tests are red and not broken before the class exists.
        sealed class Swing
        {
            readonly object _swing;
            public Swing()
            {
                var type = typeof(HitZoneModel).Assembly.GetType("Roguehalla.Net.Ui.OwnSwing");
                Assert.That(type, Is.Not.Null, "not there yet: Roguehalla.Net.Ui.OwnSwing");
                _swing = System.Activator.CreateInstance(type);
            }
            object Do(string name, params object[] with) { return _swing.GetType().GetMethod(name).Invoke(_swing, with); }
            public void Snapshot(double now, double ready) { Do("Snapshot", now, ready); }
            public void Press(double now) { Do("Press", now); }
            public void Release() { Do("Release"); }
            public void Landed() { Do("Landed"); }
            public bool Begin(double now, double rtt, bool free, out double expected)
            {
                var with = new object[] { now, rtt, Step, free, 0.0 };
                bool begun = (bool)Do("Begin", with);
                expected = (double)with[4];
                return begun;
            }
            public bool Begin(double now, double rtt, bool free) { return Begin(now, rtt, free, out _); }
        }

        [Test]
        public void AClickOnAReadyWeaponStartsAtOnceAndExpectsTheWayThereAndBack()
        {
            var swing = new Swing();
            swing.Snapshot(1000, 0);
            swing.Press(1000);
            Assert.That(swing.Begin(1000, 90, true, out double expected), Is.True);
            Assert.That(expected, Is.EqualTo(115).Within(.01));
            Assert.That(swing.Begin(1016, 90, true), Is.False, "one gathering for one strike");
        }

        [Test]
        public void AClickDuringTheCooldownStartsNothing()
        {
            var swing = new Swing();
            swing.Snapshot(1000, 600);
            swing.Press(1000);
            swing.Release();
            for (double now = 1000; now < 1800; now += 16) Assert.That(swing.Begin(now, 40, true), Is.False);
        }

        [Test]
        public void APressTheServerStillKeepsStartsWhenTheWeaponIsNearlyReady()
        {
            var swing = new Swing();
            swing.Snapshot(1000, 120);
            swing.Press(1000);
            swing.Release();
            Assert.That(swing.Begin(1000, 40, true, out double expected), Is.True);
            Assert.That(expected, Is.EqualTo(145).Within(.01));
        }

        [Test]
        public void AHeldButtonGathersInTimeForEveryStrike()
        {
            var swing = new Swing();
            swing.Snapshot(0, 0);
            swing.Press(0);
            Assert.That(swing.Begin(0, 40, true), Is.True);
            swing.Landed();
            swing.Snapshot(60, 490);
            double began = -1, expected = 0;
            for (double now = 60; now < 700 && began < 0; now += 8) if (swing.Begin(now, 40, true, out expected)) began = now;
            Assert.That(began + expected, Is.EqualTo(575).Within(1), "the blow meets the end of the cooldown");
            Assert.That(expected, Is.LessThanOrEqualTo(Longest));
        }

        [Test]
        public void StunDeathAndMenusStartNothingAndRememberNothing()
        {
            var swing = new Swing();
            swing.Snapshot(0, 0);
            swing.Press(0);
            Assert.That(swing.Begin(0, 40, false), Is.False);
            Assert.That(swing.Begin(16, 40, true), Is.False, "the click belongs to the time before");
        }

        [Test]
        public void WithoutAnAnswerTheNextClickCountsAgain()
        {
            var swing = new Swing();
            swing.Snapshot(0, 0);
            swing.Press(0); swing.Release();
            Assert.That(swing.Begin(0, 40, true), Is.True);
            swing.Press(200); swing.Release();
            Assert.That(swing.Begin(200, 40, true), Is.False, "still waiting for the first answer");
            Assert.That(swing.Begin(700, 40, true), Is.False, "an old click");
            swing.Press(720);
            Assert.That(swing.Begin(720, 40, true), Is.True);
        }
    }
}
