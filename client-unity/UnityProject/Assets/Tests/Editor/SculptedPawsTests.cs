using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedPawsTests
    {
        static readonly Type Profiles = typeof(BrushFighter).Assembly.GetType(
            "Roguehalla.Client.PawProfiles", true);
        static readonly MethodInfo Get = Profiles.GetMethod("Get",
            BindingFlags.Static | BindingFlags.NonPublic);
        static object Profile(string id) => Get.Invoke(null, new object[] { id });
        static object Field(object value, string name) => value.GetType()
            .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(value);

        [TestCase("CinderHound", "Paw", 4)]
        [TestCase("RimeStalker", "Paw", 4)]
        [TestCase("Wyrmling", "Claw", 4)]
        [TestCase("PoxBehemoth", "Pad", 4)]
        [TestCase("RatOgre", "Claw", 2)]
        [TestCase("Archon", "Plate", 2)]
        [TestCase("Acolyte", "Sandal", 2)]
        public void FittedProfilesHaveDistinctUnitAxes(string id, string shape, int count)
        {
            var profile = Profile(id);
            Assert.NotNull(profile);
            Assert.AreEqual(shape, Field(profile, "shape").ToString());
            var limbs = (Array)Field(profile, "limbs");
            Assert.AreEqual(count, limbs.Length);
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (var limb in limbs)
            {
                Assert.IsTrue(names.Add((string)Field(limb, "bone")));
                Assert.That(((Vector3)Field(limb, "forward")).magnitude,
                    Is.EqualTo(1f).Within(.0001f));
            }
        }

        [TestCase("Bloatfly")]
        [TestCase("FrostWisp")]
        [TestCase("SeraphShard")]
        public void AirborneHasNoFittedSoles(string id)
        {
            var profile = Profile(id);
            Assert.AreEqual(0, ((Array)Field(profile, "limbs")).Length);
        }

        [Test]
        public void DrakeRequiresExplicitGeometryOptIn()
        {
            var profile = Profile("AshDrake");
            var shape = Field(profile, "shape").ToString();
            // Only the matched mesh and travel bank enable the four Drake claws.
            Assert.That(shape, Is.EqualTo("Boot").Or.EqualTo("Claw"));
            Assert.AreEqual(shape == "Boot" ? 0 : 4, ((Array)Field(profile, "limbs")).Length);
        }

        [TestCase(.0054f, .0079f)]
        [TestCase(.030f, .075f)]
        public void ShortShuffleAndHighStrideBothRequireAnObservedLift(float touch, float lift)
        {
            var land = typeof(FootContactLatch).GetMethod("LandFitted", BindingFlags.Instance | BindingFlags.NonPublic);
            object latch = new FootContactLatch();
            bool Hit(float y) => (bool)land.Invoke(latch, new object[] { y, touch, lift });
            float middle = (touch + lift) * .5f;
            Assert.IsFalse(Hit(middle));
            Assert.IsFalse(Hit(.004f));
            Assert.IsFalse(Hit(lift));
            Assert.IsFalse(Hit(middle));
            Assert.IsTrue(Hit(.004f));
            Assert.IsFalse(Hit(.004f));
            Assert.IsFalse(Hit(lift));
            Assert.IsFalse(Hit(float.NaN));
            Assert.IsFalse(Hit(.004f));
            Assert.IsFalse(Hit(lift));
            Assert.IsFalse(Hit(-.14f));
            Assert.IsFalse(Hit(.004f));
        }

        [Test]
        public void ContactRequiresLiftAndReset()
        {
            var latch = new FootContactLatch();
            Assert.IsFalse(latch.Land(true, 0));
            Assert.IsFalse(latch.Land(true, .06f));
            Assert.IsFalse(latch.Land(true, .13f));
            Assert.IsTrue(latch.Land(true, .03f));
            Assert.IsFalse(latch.Land(true, .01f));
            latch.Reset();
            Assert.IsFalse(latch.Land(true, 0));
            Assert.IsFalse(latch.Land(true, float.NaN));
        }
    }
}
