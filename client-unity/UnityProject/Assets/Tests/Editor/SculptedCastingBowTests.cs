using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    // The runtime helper stays internal. This probe exercises it without widening its API.
    public sealed class SculptedCastingBowTests
    {
        readonly Type type = Type.GetType("Roguehalla.Client.BowTravelInk, Roguehalla.Client", true);
        object state;
        MethodInfo turn, envelope, side;

        [SetUp]
        public void SetUp()
        {
            state = Activator.CreateInstance(type);
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            turn = type.GetMethod("Turn", flags);
            envelope = type.GetMethod("Envelope", flags);
            side = type.GetMethod("Side", flags);
        }

        float Turn(float now, float cue, float time, Vector3 velocity) =>
            (float)turn.Invoke(state, new object[] { now, cue, time, 14f / 30, 31f / 30, velocity });

        [Test]
        public void ReleaseAndEndpointsRemainProtected()
        {
            for (int f = 0; f <= 16; f++)
                Assert.That((float)envelope.Invoke(null, new object[] { f / 30f, 14f / 30, 31f / 30 }), Is.Zero);
            Assert.That((float)envelope.Invoke(null, new object[] { 31f / 30, 14f / 30, 31f / 30 }), Is.Zero);
            Assert.That((float)envelope.Invoke(null, new object[] { 23.5f / 30, 14f / 30, 31f / 30 }), Is.EqualTo(1).Within(.0001f));
        }

        [Test]
        public void TravelReversalIsRateLimitedAndCutResets()
        {
            float previous = 0;
            for (int f = 16; f <= 30; f++)
            {
                float value = Turn(f / 30f, 0, f / 30f, f < 23 ? Vector3.right * 3 : Vector3.left * 3);
                Assert.That(Mathf.Abs(value), Is.LessThanOrEqualTo(10.001f));
                Assert.That(Mathf.Abs(value - previous), Is.LessThan(6f));
                previous = value;
            }
            Assert.That(Turn(2, 1, 23f / 30, Vector3.right * 3), Is.Zero);
        }

        [Test]
        public void StraightAndStationaryTravelHaveNoSide()
        {
            foreach (var v in new[] { Vector3.zero, Vector3.forward * 3, Vector3.back * 3 })
                Assert.That((float)side.Invoke(null, new object[] { v }), Is.Zero);
            Assert.That((float)side.Invoke(null, new object[] { Vector3.right * 3 }), Is.EqualTo(1));
            Assert.That((float)side.Invoke(null, new object[] { Vector3.left * 3 }), Is.EqualTo(-1));
        }
    }
}
