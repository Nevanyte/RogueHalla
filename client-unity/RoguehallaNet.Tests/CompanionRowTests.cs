using System.Collections.Generic;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;

namespace Roguehalla.Net.Tests
{
    /// <summary>P-ZOMBIE-RISE-2: a Plague companion's facts on their way from the frame to the row the client draws.</summary>
    public sealed class CompanionRowTests
    {
        static WireActor Row(byte kind, WireCompanion? c)
        {
            return new WireActor { Id = 7, Kind = kind, Faction = 2, X = 100, Y = 200, HpPct = 100, Status = Wire.DefaultStatus, Companion = c };
        }

        static ServerMsg.Snapshot Frame(uint tick, WireCompanion? c)
        {
            return new ServerMsg.Snapshot { Tick = tick, Actors = new[] { Row(2, c) } };
        }

        [Test]
        public void TheDrawnRowTakesTheFactsOfTheNewerSnapshot()
        {
            var rising = new WireCompanion { Stage = 1, Bodies = 1, RiseTick = 250 };
            var buffer = new SnapshotBuffer(); var drawn = new List<InterpActor>();
            buffer.Add(Frame(260, null)); buffer.Add(Frame(261, rising));
            Assert.IsTrue(buffer.Sample(260.5 * 50, drawn));
            Assert.AreEqual(rising, drawn[0].Companion);
            Assert.AreEqual(11, drawn[0].Companion.Value.RisingFor(buffer.Newest.Tick), "whole ticks, also past a full turn of the low byte");
            buffer.Add(Frame(262, new WireCompanion { Stage = 2, Bodies = 3 }));
            Assert.IsTrue(buffer.Sample(262 * 50, drawn));
            Assert.AreEqual((2, 3), (drawn[0].Companion.Value.Stage, drawn[0].Companion.Value.Bodies));
            Assert.IsNull(drawn[0].Companion.Value.RisingFor(262), "he stands");
        }

        [Test]
        public void ImpossibleFactsAreNotEncoded()
        {
            foreach (var bad in new[] { Row(2, new WireCompanion { Stage = 0, Bodies = 1 }), Row(2, new WireCompanion { Stage = 4 }),
                Row(2, new WireCompanion { Stage = 1, Bodies = 4 }), Row(0, new WireCompanion { Stage = 1 }) })
                Assert.Throws<System.ArgumentException>(() => new ServerMsg.Snapshot { Tick = 1, Actors = new[] { bad } }.Encode());
            foreach (var bad in new[] { new WireCompanion { Stage = 0 }, new WireCompanion { Stage = 4 }, new WireCompanion { Stage = 1, Bodies = 4 } })
            {
                var change = new ActorDelta { Id = 7, Mask = ActorDelta.MCompanion, Companion = bad };
                Assert.Throws<System.ArgumentException>(() => new ServerMsg.SnapshotDelta { Tick = 11, BaseTick = 10, ChangedCount = 1, Changed = new[] { change } }.Encode());
            }
        }

        [Test]
        public void ADeltaCannotLeaveTheFactsOnAnotherKind()
        {
            var tracker = new SnapshotTracker();
            byte[] full = Frame(10, new WireCompanion { Stage = 1 }).Encode();
            tracker.Decode(full, full.Length, null);
            var delta = new ServerMsg.SnapshotDelta { Tick = 11, BaseTick = 10, ChangedCount = 1,
                Changed = new[] { new ActorDelta { Id = 7, Mask = ActorDelta.MKind, Kind = 1 } } };
            byte[] bytes = delta.Encode();
            var error = Assert.Throws<DeltaException>(() => tracker.Decode(bytes, bytes.Length, null));
            Assert.AreEqual("companion", error.Code);
            Assert.AreEqual(10u, tracker.HeldTick, "and nothing changes");
        }
    }
}
