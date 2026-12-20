using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Contacts belong to the visible figure. Numeric receipts remain independent of the ink.</summary>
    public sealed class SculptedContactTests : ObservedField
    {
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const uint Id = 41;
        static object Value(object target, string key) => target.GetType().GetField(key, Members).GetValue(target);
        static object Run(object target, string key, params object[] args) =>
            target.GetType().GetMethod(key, Members).Invoke(target, args);
        SpriteActorPresenter Actors => (SpriteActorPresenter)Get("_actors");
        IList Flashes => (IList)Get("_flashes");
        object Figure => Value(((IDictionary)Value(Actors, "_active"))[Id], "Figure");
        int StrokeCount => (int)Get("_strokeCount");
        object Stroke => ((Array)Get("_strokes")).GetValue(0);
        InkMove Current => (InkMove)Value(Stroke, "Move");

        int _countBefore;
        [SetUp] public void SaveCounter() => _countBefore = ArenaView.DiagCritFx;
        [TearDown] public void RestoreCounter() => ArenaView.DiagCritFx = _countBefore;

        void Show(bool fitted = true)
        {
            if (fitted) Arena.EnableSculpture();
            var me = new SelfView { Id = Id, Weapon = WeaponId.Axe, Faction = FactionId.Fire,
                Hp = 100, MaxHp = 100, Status = ActorStatus.Alive };
            Arena.Present(new List<InterpActor>(), me, null, 0);
        }

        void Send(WireFx cue) => Arena.ConfirmedFx(new ServerMsg.Fx { List = new List<WireFx> { cue } });
        void Hit(float amount, bool critical = false, bool passive = false) =>
            Send(new WireFx { Kind = FxKind.Hit, Victim = Id, By = 57,
                Amount = amount, Critical = critical, Passive = passive });

        [TestCase(true, false)]
        [TestCase(true, true)]
        [TestCase(false, false)]
        public void NumbersAndPlatesSurviveWhileOnlyFallbacksUseTheOldFlash(bool fitted, bool passive)
        {
            Show(fitted);
            Assert.AreEqual(fitted, (bool)Run(Actors, "HasSculpture", Id));
            Hit(19, passive: passive);
            Assert.AreEqual(1, Flashes.Count);
            var item = Flashes[0];
            var text = (TMP_Text)Value(item, "Text");
            Assert.IsTrue(text.gameObject.activeSelf);
            Assert.AreEqual("19", text.text);
            Assert.IsTrue(((SpriteRenderer)Value(item, "Plate")).gameObject.activeSelf);
            Assert.AreEqual(!fitted, ((SpriteRenderer)Value(item, "Sprite")).gameObject.activeSelf);
            Assert.AreEqual(passive ? InkMove.Glance : InkMove.Hit, Current);
            if (fitted) Assert.Zero(((CombatSparks)Get("_sparks")).Live);
        }

        [TestCase(FxKind.Block, InkMove.Block)]
        [TestCase(FxKind.Stagger, InkMove.Stagger)]
        public void ShieldAndStaggerDoNotAddAnUnrelatedFlash(FxKind kind, InkMove move)
        {
            Show();
            Send(new WireFx { Kind = kind, Id = Id, By = 57 });
            Assert.AreEqual(1, StrokeCount);
            Assert.AreEqual(move, Current);
            Assert.Zero(Flashes.Count);
        }

        [Test]
        public void SimultaneousHitsCanPromoteOneStrokeWithoutLosingANumber()
        {
            Show();
            int previous = ArenaView.DiagCritFx;
            Hit(30);
            Assert.IsFalse((bool)Value(Figure, "_strong"));
            Hit(43, true);
            Assert.IsTrue((bool)Value(Figure, "_strong"));
            Assert.AreEqual(InkMove.Critical, Current);
            var seed = Value(Stroke, "Seed");
            Hit(6);
            Assert.AreEqual(1, StrokeCount);
            Assert.AreEqual(seed, Value(Stroke, "Seed"));
            Assert.AreEqual(3, Flashes.Count);
            Assert.AreEqual(previous + 1, ArenaView.DiagCritFx);
            Arena.ResetTransientPresentation();
            Assert.Zero(StrokeCount);
            Assert.Zero(Flashes.Count);
        }

        [Test]
        public void AThirdContactCanStrengthenThePoseWithoutCreatingACriticalReceipt()
        {
            Show();
            int previous = ArenaView.DiagCritFx;
            Hit(30);
            Run(Arena, "StartStroke", Id, InkMove.Hit, 1, .6f, 0f, false, true);
            Assert.AreEqual(1, StrokeCount);
            Assert.AreEqual(InkMove.Critical, Current);
            Assert.IsTrue((bool)Value(Figure, "_strong"));
            Assert.AreEqual(1, Flashes.Count);
            Assert.AreEqual(previous, ArenaView.DiagCritFx);
            Assert.AreEqual("30", ((TMP_Text)Value(Flashes[0], "Text")).text);
        }

        [Test]
        public void LosingAVisibleMissileDoesNotLeaveASecondPuffOrHideTheNextLaunch()
        {
            var sparks = new CombatSparks(Host.transform);
            uint state = 23;
            int count = 0;
            void Fired(uint id, ProjectileKind kind, float x, float y, float turn)
            {
                Assert.AreEqual(123u, id);
                Assert.AreEqual(ProjectileKind.Arrow, kind);
                count++;
            }
            var shot = new NetProjectileView { Owner = 123, X = 160, Y = 160,
                Facing = .5f, Height = 30, Kind = ProjectileKind.Arrow };
            var centre = ArenaView.WorldPoint(160, 160);
            void Observe(uint tick, bool visible) =>
                sparks.Observe(tick, visible ? new[] { shot } : Array.Empty<NetProjectileView>(),
                    centre, 10, 10, ref state, Fired, true);
            Observe(1, false);
            Observe(2, true);
            Observe(3, true);
            Observe(4, false);
            Observe(5, true);
            Assert.AreEqual(2, count);
            Assert.Zero(sparks.Live);
            Assert.AreEqual(23u, state);
        }

        [Test]
        public void ZombieInkUsesEachLiveHandAtRelease()
        {
            Arena.EnableSculpture();
            float now = 1;
            var previous = SpriteActorPresenter.FadeClock;
            using var ink = new InkCanvas(Host.transform, false, 1500);
            try
            {
                SpriteActorPresenter.FadeClock = () => now;
                void Draw()
                {
                    Actors.Begin();
                    Actors.Present(Id, 320, 400, -.2f, 100, FactionId.Plague, ActorStatus.Alive,
                        WeaponId.Fists, ActorKind.Zombie, null, 0, 0, false);
                    Actors.End();
                }
                Draw();
                for (int stage = 0; stage < 3; stage++)
                {
                    now += .32f;
                    Draw();
                    Run(Actors, "SculptureCue", Id, InkMove.Fists, .47f, 0f, false);
                    Draw();
                    ink.Begin(false, false);
                    Run(Actors, "PaintFigure", ink, Id, InkMove.Fists, ArenaView.WorldPoint(320, 400),
                        -.47f, 0f, false, 2, 32u, false);
                    var args = new object[] { Value(Actors, "_traces"), InkMove.Fists, false, 0f, null };
                    Assert.IsTrue((bool)Run(Figure, "BrushPose", args));
                    var sample = args[4];
                    var trace = Value(sample, "Trace");
                    var pivot = (Vector3)trace.GetType().GetProperty("Pivot", Members).GetValue(trace);
                    var bones = (Transform[])Value(Figure, "_joints");
                    var basis = (Transform)Value(Figure, "_face");
                    Vector3 Palm(bool left)
                    {
                        var point = pivot;
                        if (left) point.x *= -1;
                        var hand = bones.Single(b => b.name == (left ? "Shoulder -1" : "Shoulder 1"));
                        var q = basis.InverseTransformPoint(hand.TransformPoint(point));
                        return new Vector3(q.z, -q.x, q.y);
                    }
                    Near((Vector3)Value(sample, "Tip"), Palm(stage == 1));
                    if (stage == 2) Near((Vector3)Value(sample, "OtherPalm"), Palm(true));
                    else Assert.IsNull(Value(sample, "OtherPalm"));
                    Assert.Greater(ink.Used, 0);
                }
            }
            finally { SpriteActorPresenter.FadeClock = previous; }
        }

        [Test]
        public void LastStandKeepsBothSidesAndLeavesTheCentreClear()
        {
            using var ink = new InkCanvas(Host.transform, false, 1900);
            foreach (bool reduced in new[] { false, true })
            {
                ink.Begin(reduced, false);
                var signature = new[] { typeof(Vector3), typeof(float), typeof(uint), typeof(bool) };
                typeof(InkCanvas).GetMethod("Mantle", Members, null, signature, null)
                    .Invoke(ink, new object[] { Vector3.zero, .56f, 77u, true });
                var points = ((Vector3[])Value(ink, "_position")).Take(ink.Used).ToArray();
                Assert.IsTrue(points.Any(p => p.x > .6f));
                Assert.IsTrue(points.Any(p => p.x < -.6f));
                Assert.IsTrue(points.All(p => Mathf.Abs(p.x) > .34f));
                Assert.Zero(ink.Dropped);
            }
        }
    }
}
