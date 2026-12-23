using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>
    /// P-ANIM-REISSUE-1. The server renews every non-player id on every 50 ms tick. These drive the arena the way the match
    /// loop does: the newest rows on every rendered frame, several frames per tick, new ids on each tick.
    /// </summary>
    public sealed class AnimReissueEditModeTests
    {
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const float Tick = .05f, Home = 640, Speed = 96; // sim units; three tiles a second
        GameObject _root;
        ArenaView _arena;
        SpriteActorPresenter _actors;
        Func<float> _clock;
        float _now;
        uint _serial;
        int _tick;
        uint[] _ids;

        [SetUp]
        public void SetUp()
        {
            _clock = SpriteActorPresenter.FadeClock;
            _now = 50; _elapsed = 0; _serial = 1000; _tick = int.MinValue; _ids = null;
            SpriteActorPresenter.FadeClock = () => _now;
            SpriteActorPresenter.ContinuityEnabled = true;
            ShowcaseSprites.Initialize();
            _root = new GameObject("Per-tick ids");
            _arena = _root.AddComponent<ArenaView>();
            if (Read(_arena, "_propsRoot") == null) typeof(ArenaView).GetMethod("Awake", Members).Invoke(_arena, null);
            _arena.EnableSculpture();
            _actors = (SpriteActorPresenter)Read(_arena, "_actors");
            _actors.ExitFadesAllowed = true; // as in a running match
        }

        [TearDown]
        public void TearDown()
        {
            SpriteActorPresenter.FadeClock = _clock;
            _arena.ReleasePresentation();
            Object.DestroyImmediate(_root);
        }

        // ---- driving ----

        static object Read(object host, string name) => host.GetType().GetField(name, Members).GetValue(host);

        static InterpActor Mob(float x, MobTypeId type = MobTypeId.CinderHound, ActorStatus status = ActorStatus.Alive) =>
            new InterpActor {
                X = x, Y = 640, Status = status, HpPct = 100, Kind = ActorKind.RegionalMob, Faction = FactionId.Fire,
                MobType = type, Weapon = WeaponId.Fists
            };

        static InterpActor Dummy(float x) => new InterpActor {
            X = x, Y = 640, Status = ActorStatus.Alive, HpPct = 100, Kind = ActorKind.TrainingDummy, Weapon = WeaponId.Fists
        };

        static InterpActor Giver(float x) => new InterpActor {
            X = x, Y = 640, Status = ActorStatus.Alive, HpPct = 100, Kind = ActorKind.QuestGiver
        };

        /// <summary>One rendered frame after <paramref name="dt"/> seconds. Every new <paramref name="tick"/> renews the ids.</summary>
        void Frame(float dt, int tick, params InterpActor[] rows)
        {
            _now += dt;
            if (tick != _tick || _ids == null || _ids.Length != rows.Length)
            {
                _tick = tick;
                _ids = rows.Select(_ => ++_serial).ToArray();
            }
            for (int i = 0; i < rows.Length; i++) rows[i].Id = _ids[i];
            _arena.RetainObservedActors(new List<InterpActor>(rows), null);
        }

        float _elapsed;
        /// <summary>Stationary rows at 60 frames a second for <paramref name="seconds"/>, running <paramref name="each"/> per frame.</summary>
        void Hold(float seconds, Action each, params InterpActor[] rows)
        {
            for (int frame = 0, n = Mathf.RoundToInt(seconds * 60); frame < n; frame++)
            {
                _elapsed += 1f / 60;
                Frame(1f / 60, Mathf.FloorToInt(_elapsed / Tick), rows);
                each?.Invoke();
            }
        }

        object Art(int row = 0) => ((IDictionary)Read(_actors, "_active"))[_ids[row]];
        object Figure(int row = 0) => Read(Art(row), "Figure");
        string Pose(int row = 0)
        {
            var figure = Figure(row);
            return (string)figure.GetType().GetProperty("Pose", Members).GetValue(figure);
        }
        float Clock(int row = 0) => (float)Read(Figure(row), "_clock");
        static bool Walking(string pose) => pose == "Move" || pose == "Walk" || pose == "Run";

        void Cue(FxKind kind, ushort ms = 0)
        {
            uint id = _ids[0];
            var fx = new WireFx { Kind = kind, Weapon = (byte)WeaponId.Fists, Ms = ms, A = 0 };
            if (kind == FxKind.Windup) fx.By = id;
            else if (kind == FxKind.Hit) { fx.Victim = id; fx.Amount = 4; }
            else fx.Id = id;
            var message = new ServerMsg.Fx();
            message.List.Add(fx);
            _arena.ConfirmedFx(message, 0, double.NaN);
        }

        // ---- walking (item 1 and slow frames) ----
        // EditMode freezes Time.unscaledTime, so the art's remembered spawn point does not move here. Keep each walk
        // inside the two-tile renewal radius of where it starts.

        [TestCase(60)]
        [TestCase(144)]
        public void AWalkingCreatureKeepsWalkingBetweenTicks(int fps)
        {
            var broken = new List<string>();
            var figures = new HashSet<object>();
            for (int frame = 0, n = fps * 3 / 5; frame < n; frame++)
            {
                float t = frame / (float)fps;
                int tick = Mathf.FloorToInt(t / Tick + .0001f);
                if (tick == 8) tick = 7; // one snapshot arrives a tick late
                Frame(1f / fps, tick, Mob(Home + Speed * tick * Tick));
                figures.Add(Figure());
                if (t > .15f && !Walking(Pose())) broken.Add(t.ToString("F3") + " " + Pose());
            }
            Assert.IsEmpty(broken, "rendered frames that left the walk: " + string.Join(", ", broken.Take(8)));
            Assert.AreEqual(1, figures.Count, "one creature keeps one figure");
        }

        [Test]
        public void ACreatureThatStopsSettlesToIdleWithinAFifthOfASecond()
        {
            int tick = 0;
            for (int frame = 0; frame < 36; frame++)
            {
                tick = frame / 3;
                Frame(1f / 60, tick, Mob(Home + Speed * tick * Tick));
            }
            float stopped = Home + Speed * tick * Tick;
            Assert.IsTrue(Walking(Pose()), "walking on the last rendered frame before the stop, was " + Pose());
            // The last new position was delivered three frames before this loop starts.
            for (int frame = 1; frame <= 36; frame++)
            {
                Frame(1f / 60, tick + 1 + (frame - 1) / 3, Mob(stopped));
                float since = (frame + 2) / 60f;
                if (since >= .22f) Assert.AreEqual("Idle", Pose(), since + " s after the last step");
            }
        }

        [Test]
        public void AFigureKeepsWalkingWhenFramesAreSlow()
        {
            Frame(.15f, 0, Mob(Home));
            Frame(.15f, 3, Mob(Home + Speed * .15f));
            float before = Clock();
            for (int n = 2; n < 5; n++)
            {
                Frame(.15f, n * 3, Mob(Home + Speed * .15f * n));
                Assert.IsTrue(Walking(Pose()), "frame " + n + " was " + Pose());
            }
            Assert.Greater(Clock() - before, .4f, "the figure's animation time advances");
        }

        // ---- wind-ups (item 2) ----

        string StartWindup()
        {
            Hold(.3f, null, Mob(Home));
            Assert.AreEqual("Idle", Pose());
            Cue(FxKind.Windup, 600);
            Hold(1f / 60, null, Mob(Home));
            string pose = Pose();
            Assert.AreNotEqual("Idle", pose, "the delivered warning starts an attack pose");
            return pose;
        }

        void StillWindingUp(string pose, float seconds) =>
            Hold(seconds, () => Assert.AreEqual(pose, Pose(), "wind-up lost at " + _elapsed.ToString("F3") + " s, id " + _ids[0]),
                Mob(Home));

        [Test]
        public void AWindupLastsItsWholeLengthThenEnds()
        {
            var pose = StartWindup();
            StillWindingUp(pose, .5f);
            Hold(.7f, null, Mob(Home));
            Assert.AreEqual("Idle", Pose(), "an attack that nobody releases still ends");
        }

        [Test]
        public void ACancelOnTheNewestIdEndsTheWindup()
        {
            var pose = StartWindup();
            StillWindingUp(pose, .2f);
            Cue(FxKind.Cancel);
            Hold(.2f, () => Assert.AreNotEqual(pose, Pose()), Mob(Home));
        }

        [Test]
        public void ADeathEndsTheWindup()
        {
            var pose = StartWindup();
            StillWindingUp(pose, .2f);
            Hold(.2f, () => Assert.AreNotEqual(pose, Pose()), Mob(Home, status: ActorStatus.Dead));
        }

        [TestCase(MobTypeId.EmberImp, 0f, TestName = "ADifferentCreatureDoesNotInheritTheWindup")]
        [TestCase(MobTypeId.CinderHound, 48f, TestName = "ADisplacedLookalikeDoesNotInheritTheWindup")]
        public void SomebodyElseDoesNotInheritTheWindup(MobTypeId type, float offset)
        {
            var pose = StartWindup();
            StillWindingUp(pose, .2f);
            Hold(.2f, () => Assert.AreNotEqual(pose, Pose()), Mob(Home + offset, type));
        }

        // ---- ink attached to a creature (item 3) ----

        List<uint> StrokeOwners()
        {
            var strokes = (Array)Read(_arena, "_strokes");
            return Enumerable.Range(0, (int)Read(_arena, "_strokeCount"))
                .Select(i => (uint)Read(strokes.GetValue(i), "Actor")).ToList();
        }

        [TestCase(FxKind.Windup)]
        [TestCase(FxKind.Hit)]
        public void InkOnACreatureFollowsItsNewIds(FxKind kind)
        {
            Hold(.3f, null, Mob(Home));
            Cue(kind, kind == FxKind.Windup ? (ushort)600 : (ushort)0);
            CollectionAssert.AreEqual(new[] { _ids[0] }, StrokeOwners(), "the cue drew one mark");
            Hold(.2f, () => CollectionAssert.AreEqual(new[] { _ids[0] }, StrokeOwners(), "mark lost at id " + _ids[0]),
                Mob(Home));
        }

        [Test]
        public void TheWindupInkEndsWhenTheCreatureDies()
        {
            Hold(.3f, null, Mob(Home));
            Cue(FxKind.Windup, 600);
            Hold(.2f, null, Mob(Home));
            CollectionAssert.AreEqual(new[] { _ids[0] }, StrokeOwners(), "attached until the death");
            Hold(.1f, null, Mob(Home, status: ActorStatus.Dead));
            Assert.IsEmpty(StrokeOwners());
        }

        // ---- dummies and quest givers (item 4) ----

        [Test]
        public void TwoDummiesEachKeepTheirViewAndReaction()
        {
            var rows = new[] { Dummy(Home), Dummy(Home + 40) };
            Hold(.3f, null, rows);
            object first = Art(0), second = Art(1);
            Cue(FxKind.Hit);
            Hold(1f / 60, null, rows);
            string reaction = Pose(0), rest = Pose(1);
            Assert.AreNotEqual(rest, reaction, "only the struck dummy reacts");
            float began = Clock(1);
            Hold(.1f, () =>
            {
                Assert.AreSame(first, Art(0), "first dummy changed view");
                Assert.AreSame(second, Art(1), "second dummy changed view");
                Assert.AreEqual(reaction, Pose(0), "the reaction was dropped");
                Assert.AreEqual(rest, Pose(1));
            }, rows);
            Assert.Greater(Clock(1) - began, .08f, "idle animation restarted");
        }

        [Test]
        public void AQuestGiverKeepsItsViewAndIdleAnimation()
        {
            Hold(.1f, null, Giver(Home));
            object view = Art();
            float began = Clock();
            Hold(1f, () => Assert.AreSame(view, Art()), Giver(Home));
            Assert.Greater(Clock() - began, .9f, "idle animation restarted");
        }

        // ---- smaller (item 5) ----

        Quaternion[] Joints() => ((Transform[])Read(Figure(), "_joints")).Select(j => j.localRotation).ToArray();

        void Cull(bool away) => typeof(SpriteActorPresenter).GetMethod("SculptureViewport", Members)
            .Invoke(_actors, new object[] { away, new Vector3(10000, 10000), Vector2.one });

        [Test]
        public void ACorpseReturningToTheScreenDoesNotFallAgain()
        {
            var corpse = Mob(Home, status: ActorStatus.Dead);
            Hold(.3f, null, Mob(Home));
            Hold(3f, null, corpse);
            var lying = Joints();
            Cull(true);
            Hold(.3f, null, corpse);
            Cull(false);
            Hold(1f / 60, null, corpse);
            var back = Joints();
            float worst = lying.Select((q, i) => Quaternion.Angle(q, back[i])).Max();
            Assert.Less(worst, 1f, "degrees between the settled body and the body that came back");
        }

        [Test]
        public void PosingAHeroFigureMakesNoGarbage()
        {
            _actors.Begin();
            _actors.Present(1, Home, 640, 0, 100, FactionId.Fire, ActorStatus.Alive, WeaponId.Sword, ActorKind.Player,
                null, 0, 0, false);
            _actors.End();
            var figure = Read(((IDictionary)Read(_actors, "_active"))[1u], "Figure");
            var hero = (BrushFighter)Read(figure, "_hero");
            var pose = hero.Find("Idle");
            Assert.AreEqual(0, AllocationMeter.Samples(() => hero.Show(pose, .1f), 100));
        }

        [Test]
        public void ADefeatMarkWithMissingArtDoesNotThrow()
        {
            Hold(.1f, null, Mob(Home));
            var figure = Figure();
            var type = typeof(SpriteActorPresenter).Assembly.GetType("Roguehalla.Client.Afterimage", true);
            var mark = type.GetMethod("For", BindingFlags.Static | Members).Invoke(null, new[] {
                "NoSuchCreature", Read(figure, "_field"), Read(_actors, "_sculpture"), _root.transform,
                Read(figure, "_joints"), null });
            Assert.IsNotNull(mark, "this rig has a defeat mark");
            var place = type.GetMethod("Place", Members);
            void Defeated(float age) => place.Invoke(mark, new object[] { true, age, false, 0f, 0, 1f });
            LogAssert.ignoreFailingMessages = true; // reporting the missing art is welcome; throwing every frame is not
            Assert.DoesNotThrow(() => Defeated(.5f));
            Assert.DoesNotThrow(() => Defeated(.52f));
        }
    }
}
