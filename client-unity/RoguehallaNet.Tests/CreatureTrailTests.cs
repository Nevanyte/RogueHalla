using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Roguehalla.Net.Protocol;

namespace Roguehalla.Net.Tests
{
    /// <summary>P-CREATURE-GLIDE-1: a creature is delivered at its newest place, once a tick and under a new id each time. Drawn, it goes evenly, never ahead of the server, and it is
    /// drawn where the server judges the blow that is struck now.</summary>
    public class CreatureTrailTests
    {
        const float Speed = 195.5f; // the fastest creature, units a second

        struct Picture { public double Local, Judged, Newest; public float Drawn, Server; }

        // Server steps through the game's own clock. late: how many ms later than the fastest a message may come. miss: every n-th message is lost. twice: each message comes two times.
        static List<Picture> Walk(double seconds, double fps, double tick, double late, Func<double, float> place, int miss = 0, bool twice = false)
        {
            var trail = new CreatureTrail(); var clock = new RenderClock { DrawAhead = true, TickMs = tick }; var luck = new Random(3); var seen = new List<Picture>(); var on = new Queue<(double at, double ms)>(); double last = 0;
            for (int k = 0; k * tick < seconds * 1000; k++)
            {
                last = Math.Max(last, 1000 + k * tick + 30 + luck.NextDouble() * late); if (miss > 0 && k % miss == miss - 1) continue;
                on.Enqueue((last, 1000 + k * tick)); if (twice) on.Enqueue((last, 1000 + k * tick));
            }
            double newest = double.NaN;
            for (double now = 1000; now < 1000 + seconds * 1000; now += 1000 / fps)
            {
                while (on.Count > 0 && on.Peek().at <= now) { double ms = on.Dequeue().ms; if (ms != newest) clock.OnSnapshot(now, ms); newest = ms; trail.Note(ms, place(ms - 1000), 500); }
                if (!clock.Ready) continue;
                clock.Update(now); trail.At(clock.RenderMs, out float x, out float y); Assert.AreEqual(500, y, .001f);
                seen.Add(new Picture { Local = now, Judged = clock.RenderMs, Newest = newest, Drawn = x, Server = place(newest - 1000) });
            }
            return seen;
        }

        static float Even(double ms) { return (float)(Speed * ms / 1000); }

        [Test]
        public void ItGoesEvenly([Values(60, 144)] double fps, [Values(50, 25)] double tick, [Values(0, 20)] double late)
        {
            var seen = Walk(8, fps, tick, late, Even); var way = seen.Zip(seen.Skip(1), (a, b) => (b.Drawn - a.Drawn) * fps).Skip((int)(4 * fps)).Take((int)(3 * fps)).ToArray();
            double mean = way.Average(), wavers = Math.Sqrt(way.Average(s => (s - mean) * (s - mean))) / mean;
            Assert.AreEqual(Speed, mean, 4, "units a second"); Assert.Less(way.Count(s => s < Speed * .05) / (double)way.Length, .01, "share of the pictures in which it stands"); Assert.Less(wavers, .08, "how much its speed wavers");
        }

        [Test]
        public void ItIsNeverAheadAndAtMostOneMessageBehindWhenMessagesComeOnTime([Values(50, 25)] double tick)
        {
            foreach (var p in Walk(8, 60, tick, 0, Even).Skip(240))
            {
                Assert.LessOrEqual(p.Drawn, p.Server + .01f, "ahead of the server");
                Assert.LessOrEqual(p.Newest - p.Judged, tick + 17, "ms behind the newest message: one tick, and the picture in which it came");
            }
        }

        [Test]
        public void ItIsDrawnWhereTheServerJudges([Values(0, 20)] double late, [Values(0, 7)] int miss)
        {
            // The server's rule (FighterCore::position_at) for a body that goes evenly: the place at that time. One lost message is bridged on the line.
            foreach (var p in Walk(8, 60, 50, late, Even, miss).Skip(240)) if (p.Judged <= p.Newest) Assert.AreEqual(Even(p.Judged - 1000), p.Drawn, .05f, "at " + p.Local);
        }

        [Test]
        public void AMessageThatComesTwiceChangesNothing()
        {
            var once = Walk(3, 60, 50, 20, Even); var twice = Walk(3, 60, 50, 20, Even, 0, true); for (int i = 0; i < once.Count; i++) Assert.AreEqual(once[i].Drawn, twice[i].Drawn, 0);
        }

        [Test]
        public void StandingItIsExactlyOnTheServersPlace()
        {
            float Stops(double ms) { return (float)Math.Min(300.25, Speed * ms / 1000); }
            var seen = Walk(5, 60, 50, 20, Stops); int stop = seen.FindIndex(p => p.Server == 300.25f); double at = seen[stop].Local;
            Assert.Less(seen[stop].Drawn, 300.25f, "it still has the last step to go");
            foreach (var p in seen) if (p.Local > at + 120) Assert.AreEqual(300.25f, p.Drawn, 0, "to the bit, and it does not drift on");
        }

        /// <summary>The server holds a creature still while it winds up a swing, 100 ms at the least (weapons.rs, move_multiplier). When the message of its blow is there, its body has arrived.</summary>
        [Test]
        public void InItsOwnBlowItStandsWhereItStrikesFrom([Values(0, 20)] double late, [Values(50, 25)] double tick)
        {
            const double blow = 5000; float Holds(double ms) { return (float)(Speed * Math.Min(ms, blow - 100) / 1000); }
            var hit = Walk(7, 60, tick, late, Holds).First(p => p.Newest >= 1000 + blow); Assert.AreEqual(Holds(blow), hit.Drawn, .01f, "units beside the place it strikes from, in the first picture of the hit");
        }

        /// <summary>Heroes are drawn at DrawMs, one tick ahead of the time at which blows are judged. The server judges every blow at least one tick back (weapons.rs, rewind_t), so in the
        /// picture of a hero's hit the creature stands where it was judged. Side by side on a run that is one tick of the creature's way.</summary>
        [Test]
        public void BesideAHeroItIsOneTickOfItsWayBehind([Values(0, 20)] double late)
        {
            const float pace = 170; var clock = new RenderClock { DrawAhead = true, TickMs = 50 }; var trail = new CreatureTrail(); var buffer = new SnapshotBuffer(); var draw = new RemoteDraw(buffer) { Map = new MapBlob(400, 40, new byte[16000]), TickMs = 50 };
            var luck = new Random(3); var seen = new List<InterpActor>(); int next = 0; double wait = 30, most = 0, least = 99;
            for (double now = 1000; now < 9000; now += 1000 / 60.0)
            {
                for (double sent = 1000 + next * 50; sent + wait <= now; sent = 1000 + next * 50)
                {
                    float x = (float)(300 + pace * (sent - 1000) / 1000); buffer.Add(new ServerMsg.Snapshot { Tick = (uint)(20 + next), ServerTimeOverrideMs = sent, Actors = new[] { new WireActor { Id = 7, X = x, Y = 500, HpPct = 100, Status = Wire.DefaultStatus, WalkTicks = 3 } } });
                    trail.Note(sent, x, 500); clock.OnSnapshot(now, sent); next++; wait = 30 + luck.NextDouble() * late;
                }
                if (!clock.Ready) continue; clock.Update(now); draw.Sample(clock.DrawMs, seen); trail.At(clock.RenderMs, out float creature, out _); if (now < 5000) continue;
                most = Math.Max(most, seen[0].X - creature); least = Math.Min(least, seen[0].X - creature);
            }
            Assert.LessOrEqual(most, pace * .05 + 1.5, "units a hero is drawn ahead of a creature that runs beside him"); Assert.GreaterOrEqual(least, pace * .05 - 1.5, "and the gap does not waver");
        }

        [Test]
        public void NothingIsDrawnAcrossAJump()
        {
            var trail = new CreatureTrail(); trail.Note(1000, 100, 100); trail.Note(1050, 110, 100); trail.Reset(); trail.Note(1100, 400, 100); trail.At(1060, out float x, out _); Assert.AreEqual(400, x, 0);
            trail.Note(900, 50, 50); trail.At(1200, out x, out _); Assert.AreEqual(50, x, 0, "an earlier time starts anew");
        }

        [Test]
        public void TheNewestPlaceStaysTheServers()
        {
            var trail = new CreatureTrail(); trail.Note(1000, 100, 100); trail.Note(1050, 110, 104); trail.At(1025, out float x, out float y); Assert.AreEqual(105, x, .001f); Assert.AreEqual(102, y, .001f);
            Assert.AreEqual(110, trail.NewestX, 0); Assert.AreEqual(104, trail.NewestY, 0);
        }

        [Test]
        public void SixtyCreaturesMakeNoGarbage()
        {
            var all = new CreatureTrail[60]; for (int i = 0; i < 60; i++) all[i] = new CreatureTrail(); float sum = 0;
            Assert.AreEqual(0.0, AllocationProbe.PerCall(f => { for (int i = 0; i < 60; i++) { all[i].Note(1000 + f / 3 * 50, i + f, i); all[i].At(960 + f * 16.7, out float x, out float y); sum += x + y; } }, 2000), "bytes a picture"); Assert.Greater(sum, 0);
        }
    }
}
