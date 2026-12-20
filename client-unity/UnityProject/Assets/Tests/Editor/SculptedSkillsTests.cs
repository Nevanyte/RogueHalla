using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedSkillsTests
    {
        static readonly InkMove[] Moves =
        {
            InkMove.Potion, InkMove.CrownPower, InkMove.TheBargain, InkMove.TradeUp,
            InkMove.ChefsKiss, InkMove.FeedOrHuntDamage, InkMove.WarmCoat, InkMove.BreakersHelm,
            InkMove.Smite, InkMove.Cleanse, InkMove.Warhorn
        };

        static MethodInfo Method(string name, bool isStatic = false) =>
            typeof(InkCanvas).GetMethod(name, BindingFlags.NonPublic |
                (isStatic ? BindingFlags.Static : BindingFlags.Instance));

        static int Sample(InkMove move, float phase, bool reduced, bool camp, out int hash)
        {
            var canvas = new InkCanvas(null, false, 1530);
            try
            {
                canvas.Begin(reduced, false);
                var receipt = Method("Receipt");
                Assert.That(receipt, Is.Not.Null);
                receipt.Invoke(canvas, new object[] { move, Vector3.zero, 1f, phase, 57u, null, camp });
                var field = typeof(InkCanvas).GetField("_position", BindingFlags.NonPublic | BindingFlags.Instance);
                var vertices = (Vector3[])field.GetValue(canvas);
                hash = 17;
                for (int i = 0; i < canvas.Used; i++)
                {
                    Assert.That(float.IsNaN(vertices[i].sqrMagnitude) || float.IsInfinity(vertices[i].sqrMagnitude), Is.False);
                    Assert.That(vertices[i].sqrMagnitude, Is.LessThan(16f), move.ToString());
                    unchecked { hash = hash * 31 + vertices[i].GetHashCode(); }
                }
                return canvas.Used;
            }
            finally { canvas.Dispose(); }
        }

        [Test]
        public void AllSelectedReceiptsHaveBoundedDistinctGeometry()
        {
            var supports = Method("HasSkillReceipt", true);
            Assert.That(supports, Is.Not.Null);
            var hashes = new System.Collections.Generic.HashSet<int>();
            foreach (var move in Moves)
            {
                Assert.That((bool)supports.Invoke(null, new object[] { move }), Is.True, move.ToString());
                int used = Sample(move, .36f, false, false, out int hash);
                Assert.That(used, Is.InRange(1, 4095), move.ToString());
                Assert.That(hashes.Add(hash), Is.True, move.ToString());
                foreach (float phase in new[] { 0f, .15f, .7f, .99f })
                    Assert.That(Sample(move, phase, false, false, out _), Is.GreaterThan(0));
            }
            Assert.That((bool)supports.Invoke(null, new object[] { InkMove.Hook }), Is.False);
        }

        [Test]
        public void CampAndSmallDifferAndReducedMotionIsStable()
        {
            Sample(InkMove.Potion, .36f, false, false, out int small);
            Sample(InkMove.Potion, .36f, false, true, out int camp);
            Assert.That(camp, Is.Not.EqualTo(small));
            Sample(InkMove.Cleanse, .1f, true, false, out int first);
            Sample(InkMove.Cleanse, .8f, true, false, out int later);
            Assert.That(later, Is.EqualTo(first));
            Assert.That(Sample(InkMove.Potion, -1f, false, false, out _), Is.Zero);
            Assert.That(Sample(InkMove.Potion, 1f, false, false, out _), Is.Zero);
        }

        [TestCase("Reward received: Crown Power", InkMove.CrownPower)]
        [TestCase("Reward received: The Bargain", InkMove.TheBargain)]
        [TestCase("Reward received: Trade Up", InkMove.TradeUp)]
        [TestCase("Reward received: Chef's Kiss", InkMove.ChefsKiss)]
        [TestCase("Reward received: Feed or Hunt", InkMove.FeedOrHuntDamage)]
        [TestCase("Reward received: Warm Coat", InkMove.WarmCoat)]
        [TestCase("Reward received: Breaker's Helm", InkMove.BreakersHelm)]
        [TestCase("Used Smite", InkMove.Smite)]
        [TestCase("Used Cleanse", InkMove.Cleanse)]
        [TestCase("Used Warhorn", InkMove.Warhorn)]
        public void ExactOwnerNoticeMapsToDrawing(string notice, InkMove expected)
        {
            Assert.That(MoveBook.OwnerNotice(notice), Is.EqualTo(expected));
        }

        [Test]
        public void UnrecognisedNoticeDoesNotBecomeAnAction()
        {
            Assert.That(MoveBook.OwnerNotice("Used Unknown"), Is.EqualTo(InkMove.None));
        }
    }
}
