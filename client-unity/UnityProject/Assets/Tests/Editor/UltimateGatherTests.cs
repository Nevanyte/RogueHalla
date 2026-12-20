using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class UltimateGatherTests
    {
        static readonly InkMove[] Moves = { InkMove.Blaze, InkMove.Swarm, InkMove.Trial,
            InkMove.Freeze, InkMove.IceWall, InkMove.LastStand };

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        public void LocalWindupsStayWithinBudget(bool reduced, bool economical)
        {
            var canvas = new InkCanvas(null, true, 0);
            foreach (var move in Moves)
            foreach (float phase in new[] { 0f, .2f, .5f, .8f, .999f })
            foreach (bool aimed in new[] { false, true })
            {
                canvas.Begin(reduced, economical);
                canvas.GatherWish(move, Vector3.zero, .4f, phase, .94f, 17, aimed);
                Assert.That(canvas.Used, Is.InRange(1, InkCanvas.VertexLimit), move.ToString());
                Assert.That(canvas.Dropped, Is.Zero, move.ToString());
                int count = canvas.Used;
                canvas.Begin(reduced, economical);
                canvas.GatherWish(move, Vector3.zero, .4f, phase, .94f, 17, aimed);
                Assert.That(canvas.Used, Is.EqualTo(count));
            }
        }

        [Test]
        public void InvalidPhasesLeaveNoGeometry()
        {
            var canvas = new InkCanvas(null, false, 0);
            foreach (float phase in new[] { -1f, 1f, float.NaN })
            {
                canvas.Begin(false, false);
                canvas.GatherWish(InkMove.Blaze, Vector3.zero, 0, phase, .94f, 17, true);
                Assert.That(canvas.Used, Is.Zero);
            }
        }
    }
}
