using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Exercise the real Wish and actor presenters with public records and an independent pose clock.</summary>
    public sealed class SculptedCastTests
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const uint Id = 72;
        const float X = 839, Y = 1771;
        GameObject _root;
        Func<float> _prior;
        float _time;
        SpriteActorPresenter _actors;
        WishFxPresenter _fx;
        ShowcaseSettings _settings;
        bool _reduced;
        FactionId _role;
        AbilityId _kind;
        string _name;

        static T Read<T>(object o, string name) => (T)o.GetType().GetField(name, Fields).GetValue(o);
        static object Invoke(object o, string name, params object[] args) => o.GetType().GetMethod(name, Fields).Invoke(o, args);
        object Figure => Read<object>(Read<IDictionary>(_actors, "_active")[Id], "Figure");
        T Current<T>(string name) => (T)Figure.GetType().GetProperty(name, Fields).GetValue(Figure);
        string Pose => Current<string>("Pose");
        float Sample => Current<float>("PerformanceTime");
        BrushFighter Hero => Read<BrushFighter>(Figure, "_hero");
        float Mark => Hero.Find(_name).Release;
        void Reduce(bool reduced) => typeof(ShowcaseSettings).GetField("_reducedMotion", Fields).SetValue(_settings, reduced);

        [SetUp]
        public void Open()
        {
            _root = new GameObject("Cast receipts");
            _prior = SpriteActorPresenter.FadeClock;
            _time = 50;
            SpriteActorPresenter.FadeClock = () => _time;
            _settings = ShowcaseSettings.Current;
            if (_settings == null)
            {
                _settings = _root.AddComponent<ShowcaseSettings>();
                if (ShowcaseSettings.Current == null) Invoke(_settings, "Awake");
            }
            _reduced = _settings.ReducedMotion;
            Reduce(false);
            _actors = new SpriteActorPresenter(_root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            _actors.EnableSculpture();
            _fx = new WishFxPresenter(_root.transform, _actors);
            Choose(FactionId.Frost, AbilityId.Freeze, false);
        }

        [TearDown]
        public void Close()
        {
            SpriteActorPresenter.FadeClock = _prior;
            _fx?.Dispose();
            _actors?.DisposeSculpture();
            if (_settings) Reduce(_reduced);
            Object.DestroyImmediate(_root);
        }

        void Choose(FactionId role, AbilityId ability, bool wall)
        {
            _role = role;
            _kind = ability;
            _fx.FrostWish = wall ? FrostWishKind.Wall : FrostWishKind.Freeze;
            _name = MoveBook.Wish((byte)ability, wall).ToString();
            Frame();
        }

        void Frame(float dt = 0, float x = X, float y = Y, float angle = .95f, bool local = true,
            ushort effects = 0, ActorStatus status = ActorStatus.Alive)
        {
            _time += dt;
            _actors.Begin();
            _actors.Present(Id, x, y, angle, 76, _role, status, WeaponId.Wand, ActorKind.Player, null, effects, 0, local);
            _actors.End();
        }

        WireFx Record(FxKind phase, double at = 100, double length = 1000)
        {
            return new WireFx
            {
                Kind = phase, Ability = (byte)_kind, EventTime = at, Duration = length,
                Caster = Id, HasAnchor = true, AnchorX = X, AnchorY = Y,
                HasDestination = _kind == AbilityId.Blaze && phase == FxKind.WishLanded,
                DestinationX = X + 120, DestinationY = Y
            };
        }

        [TestCase(FactionId.Fire, AbilityId.Blaze, false)]
        [TestCase(FactionId.Frost, AbilityId.Freeze, false)]
        [TestCase(FactionId.Frost, AbilityId.Freeze, true)]
        [TestCase(FactionId.Sentenced, AbilityId.Trial, false)]
        [TestCase(FactionId.Plague, AbilityId.Swarm, false)]
        [TestCase(FactionId.Holy, AbilityId.LastStand, false)]
        public void AVisibleLandingOpensAtItsOwnMarkedFrame(FactionId role, AbilityId ability, bool wall)
        {
            Choose(role, ability, wall);
            var received = Record(FxKind.WishLanded);
            _fx.Accept(received);
            Frame();
            Assert.AreEqual(_name, Pose);
            Assert.That(Sample, Is.EqualTo(Mark).Within(.0001f));
            Frame(.05f, X + 3, Y + 5, -1.8f);
            Assert.That(Current<float>("Heading"), Is.EqualTo(-1.8f).Within(.0001f));
            _fx.Accept(received);
            Frame(.04f, X + 7, Y + 8, 2.81f);
            Assert.That(Sample, Is.EqualTo(Mark + .09f).Within(.0001f), "A duplicate release rewound the pose");
            Frame(2, X + 7, Y + 8);
            Assert.AreNotEqual(_name, Pose);
        }

        MeshRenderer Rime => Read<MeshRenderer>(Figure, "_ice");

        void Frozen(double ms, ushort status)
        {
            Frame(.04f, effects: status);
            _fx.BeginFrame();
            _fx.NoteActor(Id, ActorKind.Player, status, true);
            _fx.Tick(ms, .04f);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OnlyAnObservedStunAndFreezeCanRaiseIce(bool reduced)
        {
            Reduce(reduced);
            Frozen(50, WishEffectBits.Stunned);
            Assert.IsNull(Rime);
            _fx.Accept(Record(FxKind.WishLanded));
            Frozen(160, 0);
            Assert.IsNull(Rime);
            Frozen(190, WishEffectBits.Stunned);
            Assert.True(Rime.enabled);
            var bank = Rime;
            Assert.AreEqual(reduced, bank.transform.localScale.y >= .9999f);
            Frozen(400, WishEffectBits.Stunned);
            Assert.AreSame(bank, Rime);
            Assert.AreEqual(1, Rime.transform.localScale.y, .0001f);
            Frozen(440, 0);
            Assert.False(bank.enabled);
            Frozen(490, WishEffectBits.Stunned);
            Assert.True(bank.enabled);
            _fx.Reset();
            Assert.False(bank.enabled);
        }

        [Test]
        public void AWallOrRewindCannotDecorateAStunAtAnOldAnchor()
        {
            _fx.Accept(Record(FxKind.WishLanded));
            Frozen(350, WishEffectBits.Stunned);
            Assert.True(Rime.enabled);
            Frozen(200, WishEffectBits.Stunned);
            Assert.False(Rime.enabled);
            Choose(FactionId.Frost, AbilityId.Freeze, true);
            _fx.Accept(Record(FxKind.WishLanded, 300));
            Frozen(550, WishEffectBits.Stunned);
            Assert.False(Rime.enabled);
        }

        [TestCase(180)]
        [TestCase(600)]
        [TestCase(1550)]
        public void AWarningNeverCrossesItsReleaseWithoutALanding(int ms)
        {
            _fx.Accept(Record(FxKind.WishStarted, length: ms));
            Frame(ms * .0005f);
            Assert.AreEqual(_name, Pose);
            Assert.That(Sample, Is.EqualTo((Mark - 1f / 30) * .5f).Within(.0001f));
            Frame(ms * .00049f);
            Assert.That(Sample, Is.LessThan(Mark));
            Frame(.05f);
            Assert.AreNotEqual(_name, Pose);
            _fx.Accept(Record(FxKind.WishLanded, ms + 100));
            Frame();
            Assert.AreEqual(_name, Pose);
            Assert.That(Sample, Is.EqualTo(Mark).Within(.0001f));
        }

        [Test]
        public void MissingOwnerAndNonFiniteOrLateRecordsNeverCreateRelease()
        {
            var f = Record(FxKind.WishLanded);
            f.Caster = null;
            _fx.Accept(f);
            f.Caster = Id; f.AnchorX = float.NaN;
            _fx.Accept(f);
            f.AnchorX = X; f.EventTime = double.NaN;
            _fx.Accept(f);
            Frame(.03f);
            Assert.AreNotEqual(_name, Pose);
            _fx.Tick(2100, .01f);
            _fx.Accept(Record(FxKind.WishStarted));
            _fx.Accept(Record(FxKind.WishLanded, 1170));
            Frame(.05f);
            Assert.AreNotEqual(_name, Pose);
        }

        [Test]
        public void DelayedWarningJoinsInProgressAndIgnoresOlderEvents()
        {
            _fx.Tick(500, .01f);
            _fx.Accept(Record(FxKind.WishStarted, 200, 600));
            Frame();
            Assert.That(Sample, Is.EqualTo((Mark - 1f / 30) * .5f).Within(.0001f));
            _fx.Accept(Record(FxKind.WishEnded, 150));
            _fx.Accept(Record(FxKind.WishLanded, 199));
            _fx.Accept(Record(FxKind.WishStarted, 200, 600));
            Frame(.04f);
            Assert.AreEqual(_name, Pose);
            Assert.IsTrue(Current<bool>("Gathering"));
            Assert.That(Sample, Is.GreaterThan((Mark - 1f / 30) * .5f));
            _fx.Accept(Record(FxKind.WishEnded, 512));
            Frame(.025f);
            Assert.AreEqual("Interrupt", Pose);
            _fx.Accept(Record(FxKind.WishLanded, 490));
            Frame(.04f);
            Assert.AreNotEqual(_name, Pose);
        }

        [Test]
        public void HiddenRemoteAndUnobservedCastersHaveNoWindupOnReturn()
        {
            Frame(.02f, local: false, effects: 256);
            _fx.Accept(Record(FxKind.WishStarted));
            Frame(.03f, local: false);
            Assert.AreNotEqual(_name, Pose);
            _fx.Accept(Record(FxKind.WishStarted, 700));
            Frame(.04f, local: false);
            Assert.AreEqual(_name, Pose);
            _fx.Retain(new HashSet<uint>());
            Frame(.05f, local: false);
            Assert.AreNotEqual(_name, Pose);
        }

        [Test]
        public void ResetAndRewindDiscardTheOldPresentationTimeline()
        {
            _fx.Tick(500, 0);
            _fx.Accept(Record(FxKind.WishStarted, 530));
            Frame(.03f);
            Assert.AreEqual(_name, Pose);
            _fx.Tick(300, 0);
            Frame(.04f);
            Assert.AreNotEqual(_name, Pose);
            _fx.Accept(Record(FxKind.WishStarted, 310));
            Frame(.04f);
            Assert.AreEqual(_name, Pose);
            _fx.Reset();
            Frame(.03f);
            Assert.AreNotEqual(_name, Pose);
        }

        [Test]
        public void ReducedMotionHoldsDistinctPreparationAndRelease()
        {
            Reduce(true);
            _fx.Accept(Record(FxKind.WishStarted));
            Frame(.06f);
            float hold = Sample;
            Assert.That(hold, Is.LessThan(Mark));
            Frame(.23f);
            Assert.AreEqual(hold, Sample);
            _fx.Accept(Record(FxKind.WishLanded, 750));
            Frame(.035f);
            Assert.AreEqual(_name, Pose);
            Assert.AreEqual(Mark, Sample);
            Frame(.21f);
            Assert.AreEqual(Mark, Sample);
        }

        [Test]
        public void OnlyAnObservedBlinkCanKeepItsLandingAcrossTheCut()
        {
            Choose(FactionId.Fire, AbilityId.Blaze, false);
            Frame(.03f, X + 189);
            Assert.AreNotEqual(_name, Pose);
            _fx.Accept(Record(FxKind.WishLanded));
            Frame(.03f, X + 370);
            Assert.AreEqual(_name, Pose);
            Frame(.16f, X + 150);
            Assert.AreNotEqual(_name, Pose);
        }

        [TestCase(FactionId.Fire, AbilityId.Blaze)]
        [TestCase(FactionId.Sentenced, AbilityId.Trial)]
        [TestCase(FactionId.Plague, AbilityId.Swarm)]
        [TestCase(FactionId.Frost, AbilityId.Freeze)]
        [TestCase(FactionId.Holy, AbilityId.LastStand)]
        public void CrossingTheCameraDepthKeepsHeelAndClothAboveTheFloor(FactionId role, AbilityId ability)
        {
            Choose(role, ability, false);
            var mesh = new Mesh();
            try
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    float drift = pass == 0 ? -1f : 1f;
                    Frame(1f, angle: 2.35f);
                    var move = MoveBook.OwnerNotice("Reward received: Breaker's Helm");
                    Invoke(_actors, "PersonalGesture", Id, move);
                    for (int frame = 1; frame <= 14; frame++)
                    {
                        float x = X + drift * frame * 2.35f, y = Y + drift * frame * 3.93f;
                        Frame(1f / 30, x, y, 2.35f);
                        Assert.AreEqual("BreakersHelm", Pose);
                        Assert.IsTrue(_actors.TryPosition(Id, out var displayed));
                        Assert.Less(Vector3.Distance(displayed, ArenaView.WorldPoint(x, y)), .0001f);
                        Hero.body.BakeMesh(mesh);
                        mesh.RecalculateBounds();
                        Assert.GreaterOrEqual(mesh.bounds.min.y, -.001f, role + " at " + frame);
                    }
                }
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [TestCase(0f, 1)]
        [TestCase(3.14159f, -1)]
        public void AConfirmedPersonalStrokeFollowsTheMovingGrip(float heading, int side)
        {
            var brush = new InkCanvas(_root.transform, false, 1500);
            try
            {
                Frame(.03f, angle: heading);
                float hold = (float)Invoke(_actors, "NoticeSide", Id);
                Assert.AreEqual(side, hold);
                var move = MoveBook.OwnerNotice("Used Hook");
                Invoke(_actors, "PersonalGesture", Id, move);
                for (int i = 1; i <= 4; i++)
                {
                    Frame(.025f, X - 3 * i, Y + 2 * i, heading + .54f * i);
                    Assert.AreEqual("Hook", Pose);
                    Assert.IsTrue(_actors.TryPosition(Id, out var pos));
                    brush.Begin(false, false);
                    Assert.AreEqual(true, Invoke(_actors, "PaintNotice", brush, Id, move, pos, hold, .045f * i, 9u));
                    Assert.Greater(brush.Used, 40);
                    Vector2 tail = Read<Vector3[]>(brush, "_position")[0];
                    Assert.That(Vector2.Distance(tail, Hero.right.position), Is.LessThan(.00002f));
                }
                Invoke(_actors, "SculptureCue", Id, InkMove.Wand, 1.1f, 0f, false);
                Frame(.02f, X - 12, Y + 8);
                Assert.IsNull(Invoke(Figure, "NoticeGrip", move), "A queued symbol must not claim an unrelated hand");
            }
            finally { brush.Dispose(); }
        }

        [Test]
        public void NewWeaponCueAndDeathDoNotLeaveAnOldCastBehind()
        {
            _fx.Accept(Record(FxKind.WishStarted, 100, 1900));
            Frame(.025f);
            Invoke(_actors, "SculptureCue", Id, InkMove.Wand, -2.3f, 0f, false);
            Frame(.02f);
            StringAssert.StartsWith("Wand", Pose);
            Frame(.89f);
            Assert.AreNotEqual(_name, Pose);
            _fx.Accept(Record(FxKind.WishStarted, 2100));
            Frame(.03f);
            Assert.AreEqual(_name, Pose);
            Frame(.045f, status: ActorStatus.Dead);
            Assert.AreEqual("Fall", Pose);
            Frame(.045f);
            Assert.AreNotEqual(_name, Pose);
        }
    }
}
