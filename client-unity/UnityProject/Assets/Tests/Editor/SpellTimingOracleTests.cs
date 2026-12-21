using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Check the real lit renderers against the existing 701-row SpellArt pose page.</summary>
    public sealed class SpellTimingOracleTests : ObservedField
    {
        static readonly PropertyInfo Mode = typeof(Bootstrap).GetProperty("UseSculpture",
            BindingFlags.Static | BindingFlags.NonPublic);
        bool _prior;
        static bool Available => SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf) &&
            Resources.Load<Shader>("SpellArt/Glaze").isSupported;

        [SetUp] public void Bind()
        {
            _prior = (bool)Mode.GetValue(null);
            Mode.SetValue(null, true);
            Draw();
        }

        [TearDown] public void Restore() => Mode.SetValue(null, _prior);

        void Frame(float clock, double now, bool calm = false) =>
            Brush("Begin", calm, clock, now, false, Vector2.zero, Vector2.one, null);

        float Row(string key, float x, float y)
        {
            var model = Find(key);
            Near(model.transform.position, ArenaView.WorldPoint(x, y));
            Assert.AreEqual(701, model.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_Poses").height);
            return Ink(model, "_SpellPose").x * 701 - .5f;
        }

        [TestCase(AreaKind.QuestTurret, "Turret", 0, 14, 39)]
        [TestCase(AreaKind.QuestWard, "LanternWard", 51, 65, 90)]
        [TestCase(AreaKind.QuestSeed, "ForgetMeNotSeed", 327, 341, 366)]
        public void AnObservedMarkOpensOnceAtItsPointAndOnlyTimedMarksClose(
            AreaKind kind, string name, int rest, int hold, int finish)
        {
            var cue = new AreaView { Kind = kind, X = 240, Y = 176, EndsAt = kind == AreaKind.QuestSeed ? 0 : 4100 };
            float Sample(int ms, bool calm = false)
            {
                Frame(10 + ms / 1000f, 1000d + ms, calm);
                Assert.IsTrue((bool)Brush("Cue", cue));
                Brush("End");
                return Available ? Row(name, cue.X, cue.Y) : -1;
            }
            var opening = Sample(0);
            if (!Available)
            {
                Assert.IsNotEmpty(Figures(), "The ordinary shape still exists without half-float support");
                return;
            }
            Assert.That(opening, Is.EqualTo(rest + 1).Within(.01f));
            Assert.That(Sample(300), Is.EqualTo(rest + 7).Within(.02f));
            Assert.That(Sample(590), Is.InRange(rest + 12f, rest + 13f));
            Assert.That(Sample(610), Is.InRange((float)hold, hold + 1f));
            for (int i = 700; i < 2550; i += 100)
                Assert.That(Sample(i), Is.InRange((float)hold, hold + 24f));
            var closing = Sample(2860);
            if (cue.EndsAt == 0) Assert.That(closing, Is.InRange((float)hold, hold + 24f));
            else Assert.That(closing, Is.InRange(finish + 5f, finish + 8f));
            Assert.That(Sample(2960, true), Is.EqualTo(rest).Within(.01f));
            Frame(13, 4000); Brush("End");
            Assert.IsEmpty(Figures(), "Disappearance never spawns an afterimage");
        }

        [Test]
        public void TheCurrentLoopCannotMoveTheTwisterAtItsPublicDeadline()
        {
            var cue = new AreaView { Kind = AreaKind.QuestTornado, X = 119, Y = 154, EndsAt = 2020 };
            float Sample(int ms)
            {
                Frame(5.375f + ms / 1000f, 2020d + ms);
                Assert.IsTrue((bool)Brush("Cue", cue));
                Brush("End");
                return Available ? Row("Tornado", cue.X, cue.Y) : -1;
            }
            Sample(-140);
            if (!Available) return;
            Assert.That(Sample(-1), Is.InRange(440.8f, 441f));
            Assert.That(Sample(0), Is.EqualTo(442).Within(.01f));
            Assert.That(Sample(50), Is.InRange(443f, 444f));
            Frame(6, 2370);
            cue.EndsAt = 0;
            Assert.IsFalse((bool)Brush("Cue", cue));
            Brush("End");
            Assert.IsEmpty(Figures());
        }

        [Test]
        public void CageRailsAreSolidFromTheirFirstObservationThroughTheLast()
        {
            var wall = new AreaView { X = 336, Y = 336, StartedAt = 3000, EndsAt = 6000,
                Tiles = new[] { new MapTile(10,7), new MapTile(7,10), new MapTile(13,10) } };
            float[] Sample(int ms, bool calm = false)
            {
                Frame(9 + ms / 1000f, 3000d + ms, calm);
                Brush("Cage", wall);
                Brush("End");
                if (!Available) return Array.Empty<float>();
                return Figures().Where(m => m.sharedMesh.name.StartsWith("QuestCageRail_", StringComparison.Ordinal))
                    .Select(m => Ink(m,"_SpellPose").x * 701 - .5f -
                        (539 + 54 * (m.sharedMesh.name[m.sharedMesh.name.Length - 1] - '0'))).ToArray();
            }
            var first = Sample(0);
            if (!Available) return;
            Assert.AreEqual(3, first.Length);
            // Early and late keys below half height would obscure an active barrier.
            foreach (float key in first) Assert.That(key, Is.InRange(4f, 8f));
            foreach (float key in Sample(320)) Assert.That(key, Is.InRange(22.99f, 53.01f));
            foreach (float key in Sample(2850)) Assert.That(key, Is.InRange(12f, 17.1f));
            foreach (float key in Sample(2999)) Assert.That(key, Is.InRange(15f, 17.1f));
            foreach (float key in Sample(2999, true)) Assert.That(key, Is.EqualTo(0).Within(.01f));
        }

        [Test]
        public void CullingDoesNotReplayTheEntranceAndAnEmptyObservationRetiresIt()
        {
            var seed = new AreaView { Kind = AreaKind.QuestSeed, X = 300, Y = 240 };
            if (!Available) return;
            Brush("Begin", false, 14f, 1720d, true, new Vector2(-600, -600), Vector2.one, null);
            Brush("Cue", seed);
            Brush("End");
            Assert.IsEmpty(Figures());
            Frame(14.1f, 1820);
            Brush("Cue", seed);
            Brush("End");
            Assert.That(Row("ForgetMeNotSeed", seed.X, seed.Y), Is.InRange(341f, 365f));
            Frame(14.2f, 1920);
            Brush("End");
            Frame(14.3f, 2020);
            Brush("Cue", seed);
            Brush("End");
            Assert.That(Row("ForgetMeNotSeed", seed.X, seed.Y), Is.EqualTo(328f).Within(.01f));
        }

        [Test]
        public void StalledObservationKeepsTheTwisterInFlight()
        {
            if (!Available) return;
            var air = new AreaView { Kind = AreaKind.QuestTornado, X = 112, Y = 360, EndsAt = 2040 };
            Frame(20, 2000);
            Brush("Cue", air); Brush("End");
            Frame(20.24f, 2000);
            Brush("Cue", air); Brush("End");
            Assert.That(Row("Tornado", air.X, air.Y), Is.EqualTo(441f).Within(.02f));
            Frame(20.25f, 2060);
            Brush("Cue", air); Brush("End");
            Assert.That(Row("Tornado", air.X, air.Y), Is.EqualTo(442f).Within(.02f));
        }

        [Test]
        public void TwoMarksCanShareALifetimeAndTradeDrawingOrder()
        {
            var a = new AreaView { Kind = AreaKind.QuestWard, X = 120, Y = 270, EndsAt = 7300 };
            var b = a; b.X = 260;
            Frame(11f, 1100); Brush("Cue", a); Brush("End");
            if (!Available) return;
            Frame(11.32f, 1420); Brush("Cue", b); Brush("Cue", a); Brush("End");
            float[] keys = Figures().Where(m => m.sharedMesh.name == "LanternWard")
                .OrderBy(m => m.transform.position.x).Select(m => Ink(m, "_SpellPose").x * 701 - .5f).ToArray();
            Assert.AreEqual(2, keys.Length);
            Assert.That(keys[0], Is.EqualTo(58.4f).Within(.02f));
            Assert.That(keys[1], Is.EqualTo(52f).Within(.02f));
            Frame(11.35f, 1450, true); Brush("Cue", a); Brush("End");
            Frame(11.38f, 1480); Brush("Cue", a); Brush("End");
            Assert.That(Row("LanternWard", a.X, a.Y), Is.InRange(65f, 89f), "No delayed entrance on resume");
        }
    }
}
