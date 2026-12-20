// The item observer renews its whole public offer block when a shell starts hatching.
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class QuestEggRenewalTests : ObservedField
    {
        static PropView Egg(uint handle, bool raised, float x = 964, float y = 48) => new PropView
        {
            Kind = PropAppearance.RebirthEgg, Handle = new PickupHandle(handle),
            Hatching = raised, X = x, Y = y
        };

        void Deliver(uint tick, params PropView[] rows)
        {
            Feed("Tick", tick);
            Feed("Props", rows);
            Field("_sourceTimeMs", 25d * tick);
            Draw();
        }

        float Angle()
        {
            Vector4 pose = Ink(Find("RebirthEgg"), "_Hatch");
            Assert.That(pose.x * pose.x + pose.y * pose.y, Is.EqualTo(1).Within(.001f));
            return Mathf.Atan2(pose.x, pose.y);
        }

        [TestCase(13u, 964f, 48f)]
        [TestCase(14u, 2692f, 1136f)]
        public void ConsecutivePublicRowsLiftThePlatesWithFreshHandles(uint next, float x, float y)
        {
            Deliver(140, Egg(7, false, x, y));
            var shell = Find("RebirthEgg");
            Assert.AreEqual(Vector4.zero, Ink(shell, "_Hatch"));

            var raised = Egg(next, true, x, y);
            Deliver(141, raised);
            Assert.AreSame(shell, Find("RebirthEgg"));
            Near(shell.transform.position, ArenaView.WorldPoint(x, y));
            Assert.That(Angle(), Is.EqualTo(0).Within(.001f), "A changed public handle skipped the opening");
            var start = Time.unscaledTime;
            foreach (float age in new[] { .16f, .4f })
            {
                Begin(start + age);
                Brush("Item", raised, null);
                Brush("End");
                if (age < .3f) Assert.That(Angle(), Is.InRange(.5f, 1.1f));
                else Assert.Greater(Angle(), 1.4f);
            }
        }

        [Test]
        public void AnotherRenewalDuringTheLiftKeepsTheSameMotion()
        {
            Deliver(140, Egg(7, false));
            Deliver(141, Egg(13, true));
            Deliver(142, Egg(20, true));
            Assert.That(Angle(), Is.EqualTo(0).Within(.001f));
            Assert.AreEqual(new PickupHandle(20), View.Props[0].Handle);
        }

        [Test]
        public void AnUnknownOrAmbiguousShellUsesTheDeliveredPose()
        {
            Deliver(10, Egg(1, true));
            Assert.Greater(Angle(), 1.4f);
            Deliver(11, Egg(2, false));
            Deliver(12);
            Deliver(13, Egg(3, true));
            Assert.Greater(Angle(), 1.4f);
            Deliver(14, Egg(4, false));
            Deliver(15, Egg(5, true, 965));
            Assert.Greater(Angle(), 1.4f);
            Deliver(16, Egg(6, false), Egg(7, false));
            Deliver(17, Egg(8, true));
            Assert.Greater(Angle(), 1.4f);
            Deliver(18, Egg(9, false));
            Deliver(17, Egg(10, true));
            Assert.Greater(Angle(), 1.4f);
        }

        [Test]
        public void AHiddenClosedShellCannotSupplyTheStartOfALift()
        {
            Sight = false;
            Deliver(140, Egg(7, false));
            Assert.IsEmpty(Figures());
            Deliver(141, Egg(13, true));
            Assert.Greater(Angle(), 1.4f);
        }
    }
}
