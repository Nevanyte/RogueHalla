using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    // Pure presentation state. Native pose and camera review remain separate.
    public sealed class SculptedBodyMotionTests
    {
        const float Heading = -Mathf.PI / 2;
        const float Dt = 1f / 60;

        [Test]
        public void StartAndBrakeHaveOppositePitchForEveryRole()
        {
            for (int role = 0; role < 5; role++)
            {
                var motion = new HeroBodyMotion();
                Assert.That(motion.Step(role, Vector3.zero, Heading, Dt, false), Is.EqualTo(Vector3.zero));
                var start = motion.Step(role, Vector3.forward * 3, Heading, Dt, false);
                var brake = motion.Step(role, Vector3.zero, Heading, Dt, false);
                Assert.That(start.y, Is.GreaterThan(0), "start " + role);
                Assert.That(brake.y, Is.LessThan(0), "brake " + role);
                for (int i = 0; i < 120; i++)
                    motion.Step(role, Vector3.zero, Heading, Dt, false);
                Assert.That(motion.Step(role, Vector3.zero, Heading, Dt, false).sqrMagnitude, Is.LessThan(.000001f));
            }
        }

        [Test]
        public void StationaryTurnsWrapAndCutsDoNotInventRotation()
        {
            var motion = new HeroBodyMotion();
            motion.Step(0, Vector3.zero, 179 * Mathf.Deg2Rad, Dt, false);
            var wrap = motion.Step(0, Vector3.zero, -179 * Mathf.Deg2Rad, Dt, false);
            Assert.That(wrap.x, Is.LessThan(0));
            Assert.That(Mathf.Abs(wrap.x), Is.LessThan(1));
            Assert.That(motion.Step(0, Vector3.zero, 0, Dt, true), Is.EqualTo(Vector3.zero));
            Assert.That(motion.Step(0, Vector3.zero, 0, Dt, false), Is.EqualTo(Vector3.zero));
            Assert.That(motion.Step(0, Vector3.zero, Mathf.PI / 4, Dt, false).x, Is.LessThan(0));
            Assert.That(motion.Step(0, Vector3.zero, -Mathf.PI / 2, Dt, false).x, Is.EqualTo(0));
            Assert.That(motion.Step(0, Vector3.zero, 0, .5f, false), Is.EqualTo(Vector3.zero));
            Assert.That(motion.Step(0, Vector3.zero, float.NaN, Dt, false), Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void LeanRemainsBoundedAcrossDirectionChanges()
        {
            for (int role = 0; role < 5; role++)
            {
                var motion = new HeroBodyMotion();
                motion.Step(role, Vector3.zero, Heading, Dt, false);
                for (int i = 0; i < 240; i++)
                {
                    var velocity = (i % 2 == 0 ? Vector3.right : Vector3.back) * 9;
                    var tilt = motion.Step(role, velocity, Heading, Dt, false);
                    Assert.That(Mathf.Abs(tilt.x), Is.LessThanOrEqualTo(6));
                    Assert.That(Mathf.Abs(tilt.y), Is.LessThanOrEqualTo(5));
                    Assert.That(Mathf.Abs(tilt.z), Is.LessThanOrEqualTo(4));
                }
            }
        }
    }
}
