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
    public sealed partial class SculptedPerformanceTests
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
            _root = new GameObject("Cast overlap");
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

        void Receive(InkMove move, bool hard = false) =>
            Invoke(_actors, "SculptureCue", Id, move, 0f, 0f, hard);

        Vector4 Response()
        {
            var block = new MaterialPropertyBlock();
            Hero.body.GetPropertyBlock(block);
            return block.GetVector("_Response");
        }

        [TestCase(FactionId.Sentenced, AbilityId.Trial, false, 350)]
        [TestCase(FactionId.Plague, AbilityId.Swarm, false, 250)]
        [TestCase(FactionId.Frost, AbilityId.Freeze, false, 250)]
        [TestCase(FactionId.Frost, AbilityId.Freeze, true, 250)]
        public void BothOrdersOfReceiptShowTheWholeWindupAndFirstLandingFrame(
            FactionId role, AbilityId kind, bool wall, int ms)
        {
            Choose(role, kind, wall);
            Receive(InkMove.Hit);
            Frame(.01f);
            Assert.AreEqual("Hit", Pose);
            _fx.Accept(Record(FxKind.WishStarted, length: ms));
            for (int i = 0; i < 8; ++i)
            {
                if (i > 0) Receive(i % 2 == 0 ? InkMove.Critical : InkMove.Glance);
                float angle = i * Mathf.PI * .25f - Mathf.PI;
                Frame(ms * .00012f, X + i * 4, Y - i * 3, angle);
                Assert.AreEqual(_name, Pose);
                Assert.That(Current<float>("Heading"), Is.EqualTo(angle).Within(.0001f));
                Assert.That(Sample, Is.EqualTo((Mark - 1f / 30) * .12f * (i + 1)).Within(.0001f));
                Assert.Positive(Response().y);
            }
            _fx.Accept(Record(FxKind.WishLanded, 100 + ms));
            Receive(InkMove.Hit, true);
            Frame();
            Assert.AreEqual(_name, Pose);
            Assert.AreEqual(Mark, Sample);
            Assert.AreEqual(1, Response().x);
            Frame(.048f);
            Assert.Zero(Response().x);
            Assert.Positive(Response().y);
            Assert.That(Sample, Is.EqualTo(Mark + .048f).Within(.0001f));
            Frame(.117f);
            Assert.Zero(Response().y);
        }

        [TestCase(FactionId.Holy, AbilityId.LastStand, false)]
        [TestCase(FactionId.Fire, AbilityId.Blaze, true)]
        public void InstantReceiptsUnderFireKeepTheirMark(FactionId role, AbilityId kind, bool reduced)
        {
            Reduce(reduced);
            Choose(role, kind, false);
            Receive(InkMove.Critical);
            _fx.Accept(Record(FxKind.WishLanded));
            Frame();
            Assert.AreEqual(_name, Pose);
            Assert.AreEqual(Mark, Sample);
            Receive(InkMove.Block);
            Frame(.025f);
            Assert.AreEqual(_name, Pose);
            Assert.That(Sample, Is.EqualTo(Mark + (reduced ? 0 : .025f)).Within(.0001f));
            Assert.AreEqual(reduced, Response().y == 0);
        }

        [Test]
        public void StaggerStillInterruptsAndAnOldWarningCannotReopen()
        {
            var warning = Record(FxKind.WishStarted, length: 250);
            _fx.Accept(warning);
            Receive(InkMove.Stagger);
            Receive(InkMove.Hit);
            Frame(.016f);
            Assert.AreEqual("Stagger", Pose);
            _fx.Accept(warning);
            Frame(.022f);
            Assert.IsFalse(Current<bool>("Gathering"));
            Assert.AreEqual("Stagger", Pose);
            Frame(.8f);
            Assert.AreNotEqual(_name, Pose);
        }

        [Test]
        public void EndedWarningRetiresWithoutAnInventedContact()
        {
            _fx.Accept(Record(FxKind.WishStarted, length: 250));
            Receive(InkMove.Critical);
            Frame(.041f);
            Assert.AreEqual(_name, Pose);
            _fx.Accept(Record(FxKind.WishEnded, 142));
            Frame(.01f);
            Assert.AreEqual("Interrupt", Pose);
            Assert.IsFalse(Current<bool>("Recovering"));
            _fx.Accept(Record(FxKind.WishLanded, 120));
            Frame(.08f);
            Assert.AreNotEqual(_name, Pose);
        }

        [Test]
        public void ExpiredWarningDoesNotHideTheNextOrdinaryReaction()
        {
            _fx.Accept(Record(FxKind.WishStarted, length: 250));
            Frame(.24f);
            Receive(InkMove.Hit);
            Frame(.04f);
            Assert.AreNotEqual("Hit", Pose);
            Assert.AreNotEqual(_name, Pose);
            Receive(InkMove.Critical);
            Frame(.01f);
            Assert.AreEqual("Critical", Pose);
        }
    }
}
