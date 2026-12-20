using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedEdgefitTests
    {
        static readonly MethodInfo Wrist = typeof(SpriteActorPresenter).Assembly.GetType("Roguehalla.Client.SculptedActor")
            .GetMethod("GripTurn", BindingFlags.NonPublic | BindingFlags.Static);

        static Quaternion Turn(Vector3 ray, Vector3 normal, float distance)
            => (Quaternion)Wrist.Invoke(null, new object[] { ray, normal, distance });

        [Test]
        public void RolledBladeKeepsItsLengthAsTheProjectedNormalTurns()
        {
            for (int i = 0; i < 64; i++)
            {
                var h = i * (2 * Mathf.PI / 64);
                var normal = new Vector3(Mathf.Cos(h), -Mathf.Sin(h) / ArenaView.GroundSquash);
                var edge = Vector3.Cross(Vector3.forward, normal).normalized;
                var ray = edge * .95f + Vector3.forward * .56f - normal.normalized * .14f;
                var rotation = Turn(ray, normal, .09f);
                var turned = rotation * ray;
                Assert.That(turned.magnitude, Is.EqualTo(ray.magnitude).Within(.00001f));
                Assert.That(Vector3.Dot(normal, turned - ray), Is.InRange(.08998f, .09025f));
                Assert.That(Quaternion.Angle(rotation, Quaternion.identity), Is.LessThan(19.001f));
            }
        }

        [Test]
        public void ASubDegreeSpillStillGetsTheInwardNudge()
        {
            // At this scale FromToRotation may consider the rays parallel.
            var ray = new Vector3(1.1f, -.0005f, .03f);
            var rotation = Turn(ray, Vector3.up, .0005f);
            var corrected = rotation * ray;
            Assert.That(corrected.y, Is.InRange(.00009f, .00011f));
            Assert.That(corrected.magnitude, Is.EqualTo(ray.magnitude).Within(.000001f));
        }

        [Test]
        public void MissingOrImpossibleEdgesCannotStretchTheGrip()
        {
            Assert.AreEqual(Quaternion.identity, Turn(Vector3.zero, Vector3.right, 1));
            Assert.AreEqual(Quaternion.identity, Turn(Vector3.right, Vector3.zero, 1));
            Assert.AreEqual(Quaternion.identity, Turn(Vector3.forward, Vector3.up, -.2f));
            var capped = Turn(Vector3.forward, Vector3.up, 3f);
            Assert.That(Quaternion.Angle(capped, Quaternion.identity), Is.EqualTo(19f).Within(.001f));
        }
    }
}
