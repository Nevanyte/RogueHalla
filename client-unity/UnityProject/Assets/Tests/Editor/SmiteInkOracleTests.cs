using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Read the same zero-aim notice and lens projection used by the owner's brush.</summary>
    public sealed class SmiteInkOracleTests
    {
        const BindingFlags Access = BindingFlags.Instance | BindingFlags.NonPublic;
        const float Pixels = 400f / 18f;

        static (Vector3[] shape, Color32[] ink) Sample(float phase, float side, bool low, bool reduced)
        {
            using var canvas = new InkCanvas(null, false, 1530);
            canvas.Begin(reduced, low);
            typeof(InkCanvas).GetMethod("Receipt", Access).Invoke(canvas,
                new object[] { InkMove.Smite, Vector3.zero, side, phase, 5u, null, false });
            T[] Copy<T>(string field)
            {
                var result = new T[canvas.Used];
                Array.Copy((T[])typeof(InkCanvas).GetField(field, Access).GetValue(canvas), result, result.Length);
                return result;
            }
            Assert.Zero(canvas.Dropped);
            return (Copy<Vector3>("_position"), Copy<Color32>("_color"));
        }

        [TestCase(1f, true, false)]
        [TestCase(-1f, true, false)]
        [TestCase(1f, false, false)]
        [TestCase(-1f, false, false)]
        [TestCase(1f, true, true)]
        [TestCase(-1f, true, true)]
        public void BoltHasTwoContrastingKneesBesideTheOwner(float side, bool low, bool reduced)
        {
            // At the fully opened pose, the original receipt frame has a sideways
            // offset of 1.17 and an eased rise relative to its owner's ground point.
            const float phase = .36f;
            float lift = 1f - Mathf.Pow(1f - (.36f - .08f) / (.79f - .08f), 3);
            var centre = .91f * new Vector3(side * 1.17f, .78f * .12f + .626f * (.82f + lift * .61f));
            var (shape, paint) = Sample(phase, side, low, reduced);
            Assert.AreEqual(low || reduced ? 18 : 30, shape.Length);
            int edges = 0;
            bool pale = false, gold = false;
            for (int i = 0; i < shape.Length; i++)
            {
                var point = (shape[i] - centre) * Pixels;
                Assert.Greater(side * shape[i].x, .5f, "Keep the owner's face clear");
                Assert.Less(Mathf.Abs(point.x), 11, "Stay beside the original hand");
                Assert.Less(Mathf.Abs(point.y), 16, "Stay inside the hand's height band");
                var c = paint[i];
                if (c.a < 180) continue;
                if (c.r < 40 && c.g < 40 && c.b < 60) edges++;
                if (c.r > 240 && c.g > 230 && c.b > 190 && point.x < -5 && point.y < -1) pale = true;
                if (c.r > 240 && c.g > 150 && c.b < 100 && point.x > 5 && point.y > 1) gold = true;
            }
            Assert.GreaterOrEqual(edges, 6, "Both outer facets need dark ink on gold");
            Assert.IsTrue(pale && gold, "Two opposing corners should form a readable bolt");
        }

        [Test]
        public void SameCueOpensOnceAndStaysFixedWhenReduced()
        {
            var early = Sample(.08f, 1, true, false);
            var later = Sample(.36f, 1, true, false);
            Assert.That(early.shape.Length, Is.EqualTo(later.shape.Length));
            CollectionAssert.AreNotEqual(early.shape, later.shape);
            var quiet = Sample(.08f, 1, false, true);
            var end = Sample(.91f, 1, false, true);
            CollectionAssert.AreEqual(later.shape, quiet.shape);
            CollectionAssert.AreEqual(quiet.shape, end.shape);
            CollectionAssert.AreEqual(quiet.ink, end.ink);
            Assert.IsEmpty(Sample(-.01f, 1, false, false).shape);
            Assert.IsEmpty(Sample(1, 1, false, true).shape);
        }
    }
}
