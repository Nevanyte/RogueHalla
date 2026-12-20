using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Public preparation, cancellation and replacement cues on the real champion presenter.</summary>
    public sealed class SculptedRecoveryTests
    {
        const BindingFlags Lookup = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const uint Id = 394;
        const float Aim = 1.08f;
        GameObject _root;
        SpriteActorPresenter _actors;
        Func<float> _previous;
        FactionId _class;
        WeaponId _gear;
        float _time, _x;
        object _figure;

        static object Field(object target, string name)
            => target.GetType().GetField(name, Lookup).GetValue(target);
        T State<T>(string key) => (T)_figure.GetType().GetProperty(key, Lookup).GetValue(_figure);

        [SetUp]
        public void Start()
        {
            _root = new GameObject("Interrupted attack");
            _actors = new SpriteActorPresenter(_root.transform, null);
            _actors.EnableSculpture();
            _time = 33;
            _x = 302;
            _previous = SpriteActorPresenter.FadeClock;
            SpriteActorPresenter.FadeClock = () => _time;
        }

        [TearDown]
        public void Finish()
        {
            SpriteActorPresenter.FadeClock = _previous;
            _actors.DisposeSculpture();
            Object.DestroyImmediate(_root);
        }

        string Draw(float elapsed, float face, float dx = 0, bool dead = false)
        {
            _time += elapsed;
            _x += dx;
            _actors.Begin();
            _actors.Present(Id, _x, 980, face, 88, _class, dead ? ActorStatus.Dead : ActorStatus.Alive,
                _gear, ActorKind.Player, null, 0, 0, true);
            _actors.End();
            _actors.StepFades();
            _figure = Field(((IDictionary)Field(_actors, "_active"))[Id], "Figure");
            var expected = ArenaView.WorldPoint(_x, 980);
            var root = (Transform)Field(_figure, "Root");
            Assert.Less(Vector3.Distance(expected, root.position), .0005f);
            return State<string>("Pose");
        }

        void Cue(float direction, float seconds)
        {
            var move = MoveBook.Weapon((byte)_gear);
            typeof(SpriteActorPresenter).GetMethod("SculptureCue", Lookup).Invoke(
                _actors, new object[] { Id, move, direction, seconds, false });
        }

        void Prepare()
        {
            Cue(Aim, .32f);
            for (int i = 0; i < 4; i++) Draw(.05f, Aim, i % 2 == 0 ? -3 : 1);
            Assert.IsTrue(State<bool>("Prepared"));
        }

        [Test]
        public void AllCarryPosesCanWithdrawAndTheNextReleaseStillOwnsTheSameOrdinal()
        {
            for (int hero = 0; hero < 5; hero++)
            for (int gear = 0; gear < 6; gear++)
            {
                _class = (FactionId)hero;
                _gear = (WeaponId)gear;
                Draw(1, Aim, 108);
                for (int n = 0; n < 3; n++)
                {
                    Prepare();
                    Assert.AreEqual(n, State<int>("Ordinal"));
                    _actors.ConfirmedCue(Id, FxKind.Cancel);
                    Assert.AreEqual("Cancel", Draw(0, Aim));
                    Assert.IsFalse(State<bool>("Prepared"));
                    Assert.AreEqual("Cancel", Draw(.018f, Aim + .07f, -1));
                    Assert.AreEqual(Aim + .07f, State<float>("Heading"), .00001f);
                    float next = -2.7f + n * .79f;
                    Cue(next, 0);
                    Assert.AreNotEqual("Cancel", Draw(0, Aim));
                    Assert.AreEqual(next, State<float>("Heading"), .00001f);
                    Assert.AreEqual(n, State<int>("Ordinal"));
                    Assert.IsTrue((bool)Field(_figure, "_released"));
                    for (int i = 0; i < 8; i++) Draw(.09f, Aim, -1);
                }
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void AReplacementObservationCannotBringTheOldWeaponBack(int change)
        {
            _gear = WeaponId.Axe;
            Draw(0, Aim);
            Prepare();
            _actors.ConfirmedCue(Id, FxKind.Cancel);
            Assert.AreEqual("Cancel", Draw(.005f, Aim));
            if (change == 0) _gear = WeaponId.Bow;
            if (change == 4) Cue(-.7f, .4f);
            var next = Draw(.01f, change == 1 ? Aim + .27f : Aim, change == 2 ? 120 : 0, change == 3);
            Assert.AreNotEqual("Cancel", next);
            if (change == 1) Assert.AreEqual(Aim + .27f, State<float>("Heading"), .00001f);
            Assert.AreNotEqual("Cancel", Draw(.012f, Aim, 0, change == 3));
            Assert.IsFalse((bool)Field(_figure, "_released"));
        }

        [Test]
        public void CrossingTheAngleWrapAtSmallSeparationKeepsTheReturn()
        {
            _gear = WeaponId.Shield;
            Draw(0, 3.13f);
            Cue(3.13f, .4f);
            for (int i = 0; i < 5; i++) Draw(.04f, -3.13f);
            _actors.ConfirmedCue(Id, FxKind.Cancel);
            Assert.AreEqual("Cancel", Draw(.01f, -3.13f));
            for (int i = 0; i < 6; i++) Draw(.04f, -3.13f);
            Assert.AreEqual("Idle", State<string>("Pose"));
            Assert.IsFalse((bool)Field(_figure, "_released"));
        }
    }
}
