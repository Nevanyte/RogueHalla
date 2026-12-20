using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    // Run as an EditMode test after applying the candidate. No mesh upload is needed.
    public sealed class SignatureImpactTests
    {
        static readonly byte[] Supported = { 1, 2, 3, 4, 16, 17, 18, 19, 20 };

        [TestCase(false)]
        [TestCase(true)]
        public void EverySupportedKindDrawsWithinTheBatchBudget(bool reduced)
        {
            var ink = new InkCanvas(null, false, 0);
            foreach (byte kind in Supported)
            {
                ink.Begin(reduced, false);
                Assert.That(ink.SignatureImpact(kind, Vector3.zero, .32f, .91f, 17), Is.True);
                Assert.That(ink.Used, Is.GreaterThan(0), "kind " + kind);
                Assert.That(ink.Used, Is.LessThanOrEqualTo(InkCanvas.VertexLimit));
                Assert.That(ink.Dropped, Is.Zero);
                int count = ink.Used;
                ink.Begin(reduced, false);
                ink.SignatureImpact(kind, Vector3.zero, .32f, .91f, 17);
                Assert.That(ink.Used, Is.EqualTo(count));
            }
        }

        [TestCase((byte)0)]
        [TestCase((byte)5)]
        [TestCase((byte)15)]
        [TestCase((byte)21)]
        public void UnknownOrReservedKindsKeepFallback(byte kind)
        {
            var ink = new InkCanvas(null, false, 0);
            ink.Begin(false, false);
            Assert.That(InkCanvas.SupportsSignatureImpact(kind), Is.False);
            Assert.That(ink.SignatureImpact(kind, Vector3.zero, .32f, .91f, 17), Is.False);
            Assert.That(ink.Used, Is.Zero);
        }

        [Test]
        public void InvalidSamplesDoNotWriteGeometry()
        {
            var ink = new InkCanvas(null, false, 0);
            ink.Begin(false, false);
            Assert.That(ink.SignatureImpact(1, Vector3.zero, float.NaN, .91f, 17), Is.False);
            Assert.That(ink.SignatureImpact(1, new Vector3(float.NaN, 0, 0), .32f, .91f, 17), Is.True);
            Assert.That(ink.Used, Is.Zero);
        }
    }
}
