using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedMotionTests
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const uint Id = 41;
        GameObject _root;
        SpriteActorPresenter _actors;
        Func<float> _prior;
        float _time;
        static object Read(object o, string key) => o.GetType().GetField(key, Fields).GetValue(o);
        static T Prop<T>(object o, string key) => (T)o.GetType().GetProperty(key, Fields).GetValue(o);
        static object Call(object o, string key, params object[] data) => o.GetType().GetMethod(key, Fields).Invoke(o, data);
        object Figure => Read(((IDictionary)Read(_actors, "_active"))[Id], "Figure");
        string Pose => Prop<string>(Figure, "Pose");
        Transform Root => (Transform)Read(Figure, "Root");
        BrushFighter Hero => (BrushFighter)Read(Figure, "_hero");
        Transform Tool => (Transform)Read(Figure, "_shownProp");

        [SetUp]
        public void Begin()
        {
            _root = new GameObject("Moving pose checks");
            _actors = new SpriteActorPresenter(_root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            _actors.EnableSculpture();
            _prior = SpriteActorPresenter.FadeClock;
            _time = 10;
            SpriteActorPresenter.FadeClock = () => _time;
        }

        [TearDown]
        public void End()
        {
            SpriteActorPresenter.FadeClock = _prior;
            _actors.DisposeSculpture();
            Object.DestroyImmediate(_root);
        }

        void Facts(bool parcel = false, bool arena = false, bool immune = false, float due = -1)
        {
            var m = _actors.GetType().GetMethod("HandState", Fields);
            var t = m.GetParameters()[1].ParameterType;
            object state = Activator.CreateInstance(t);
            t.GetField("Known").SetValue(state, true);
            t.GetField("Carrier").SetValue(state, parcel);
            t.GetField("Coliseum").SetValue(state, arena);
            t.GetField("Immune").SetValue(state, immune);
            t.GetField("Departure").SetValue(state, due);
            m.Invoke(_actors, new[] { (object)Id, state });
        }

        void Draw(int role = 0, ushort effects = 0, ActorStatus status = ActorStatus.Alive,
            WeaponId weapon = WeaponId.Sword, float facing = .85f, float x = 514, float y = 321, bool local = true)
        {
            _actors.Begin();
            _actors.Present(Id, x, y, facing, 82, (FactionId)role, status, weapon, ActorKind.Player, null, effects, 0, local);
            _actors.End();
        }

        void Potion(bool large) => Call(_actors, "PersonalAction", Id, InkMove.Potion, large);
        void Cue(InkMove move, float aim = 0, float prep = 0) => Call(_actors, "SculptureCue", Id, move, aim, prep, false);

        [Test]
        public void AllHeroesUseBothOpenBottlesAtEightHeadingsWithoutRootOrLegKeys()
        {
            int drinks = 0;
            float largest = 0;
            for (int role = 0; role < 5; role++)
            {
                Draw(role);
                var h = Hero;
                var mask = (int[])Read(h, "upper");
                foreach (string joint in new[] { "Hips", "Thigh.L", "Thigh.R", "Foot.L", "Foot.R", "Shin.L", "Shin.R" })
                    Assert.IsFalse(mask.Any(ix => h.joints[ix].name == joint), joint);
                foreach (string key in new[] { "Drink", "GuardEnter", "GuardExit", "PickCarry", "Arrival",
                    "TeleportIn", "TeleportOut", "Channel", "Interrupt" })
                    Assert.IsTrue(h.Try(key, out var track) && track.Duration > .3f, key);
                for (int index = 0; index < 16; index++)
                {
                    bool large = index >= 8;
                    float facing = (index % 8) * Mathf.PI * .25f;
                    _time += 2;
                    Draw(role, facing: facing);
                    Potion(large);
                    for (int f = 1; f <= 10; f++)
                    {
                        _time += .05f;
                        float x = 514 - f * 4 * Mathf.Sin(facing);
                        float y = 321 + f * 4 * Mathf.Cos(facing);
                        Draw(role, facing: facing, x: x, y: y);
                        Assert.AreEqual("Drink", Pose);
                        Assert.AreEqual(large ? "CampPotion" : "SmallPotion", Tool.name);
                        Assert.AreSame(h.right, Tool.parent);
                        Assert.AreEqual(facing, Prop<float>(Figure, "Heading"), .0001f);
                        Assert.Less(Vector3.Distance(ArenaView.WorldPoint(x, y), Root.position), .0002f);
                    }
                    var lips = h.joints.Single(j => j.name == "Head").TransformPoint(.015f, .075f, .105f);
                    var opening = Tool.TransformPoint(Vector3.up * (large ? .1035f : .075f));
                    largest = Mathf.Max(largest, Vector3.Distance(lips, opening));
                    drinks++;
                }
            }
            Assert.AreEqual(80, drinks);
            Assert.Less(largest, .04f, "Distance from bottle lip to the authored sip landmark");
        }

        [Test]
        public void KillingOrInterruptingADrinkCannotReintroduceTheBottle()
        {
            Draw();
            Potion(true);
            _time += .2f;
            Draw();
            Assert.IsTrue(Tool);
            Cue(InkMove.Sword, -1.42f, .2f);
            Draw(facing: .8f);
            Assert.IsFalse(Tool);
            StringAssert.StartsWith("Sword", Pose);
            Assert.AreEqual(-1.42f, Prop<float>(Figure, "Heading"), .0001f);
            Potion(false);
            _actors.ConfirmedCue(Id, FxKind.Cancel);
            _time += .1f;
            Draw();
            Assert.AreEqual("Idle", Pose);
            Potion(false);
            _time += .1f;
            Draw();
            Assert.IsTrue(Tool);
            Draw(status: ActorStatus.Dead);
            Assert.AreEqual("Fall", Pose);
            Assert.IsFalse(Tool);
            _time += .1f;
            Draw();
            Assert.IsFalse(Tool);
        }

        [Test]
        public void DisappearanceAndHandChangesClearHeldProps()
        {
            Draw(local: false);
            Potion(false);
            _time += .31f;
            Draw(local: false);
            var held = Tool;
            Assert.IsTrue(held.gameObject.activeSelf);
            Draw(effects: Indicators.Hidden, local: false);
            Assert.IsFalse(held.gameObject.activeInHierarchy);
            _time += .1f;
            Draw(local: false);
            Assert.IsFalse(Tool);
            Potion(true);
            _time += .2f;
            Draw(local: false);
            Assert.IsTrue(Tool);
            Draw(weapon: WeaponId.Axe, local: false);
            Assert.IsFalse(Tool);
            Assert.AreEqual("Idle", Pose);
        }

        [Test]
        public void AChannelRequiresItsBitAndACancelDuringChannelPlaysTheInterruption()
        {
            for (int role = 0; role < 5; role++)
            {
                _time += 2;
                Draw(role);
                Draw(role, effects: Indicators.Casting);
                _time += .35f;
                Draw(role, effects: Indicators.Casting);
                Assert.AreEqual("Channel", Pose);
                Assert.AreEqual("ChannelSpark", Tool.name);
                Assert.AreSame(Hero.left, Tool.parent);
                _time += 1.35f;
                Draw(role, effects: Indicators.Casting);
                Assert.AreEqual("Channel", Pose);
                _actors.ConfirmedCue(Id, FxKind.Cancel);
                _time += .05f;
                Draw(role);
                Assert.AreEqual("Interrupt", Pose);
                Assert.IsFalse(Tool);
                _time += .7f;
                Draw(role);
                Assert.AreEqual("Idle", Pose);
            }
        }

        [Test]
        public void AGuardUsesTheFittedShieldAndYieldsToTheCommittedStrike()
        {
            Draw();
            _time += .03f;
            Draw(weapon: WeaponId.Shield);
            _time += .24f;
            Draw(weapon: WeaponId.Shield);
            Assert.AreEqual("GuardEnter", Pose);
            var shield = Hero.equipment.Single(t => t && t.name == "Shield");
            Assert.IsTrue(shield.gameObject.activeSelf);
            Assert.Greater(Vector3.Dot(shield.forward, Hero.transform.forward), .85f);
            Cue(InkMove.Block);
            Draw(weapon: WeaponId.Shield);
            Assert.AreEqual("Block", Pose);
            _time += Hero.Find("Block").Duration + .06f;
            Draw(weapon: WeaponId.Shield);
            Assert.AreEqual("GuardExit", Pose);
            Cue(InkMove.Shield, -2, .35f);
            Draw(weapon: WeaponId.Shield);
            Assert.AreEqual("Shield", Pose);
            Assert.AreEqual(-2, Prop<float>(Figure, "Heading"));
        }

        [Test]
        public void ACarriedParcelUsesObservedStateAndDoesNotReplayAPickupAfterReturningToView()
        {
            Draw(3);
            Facts(parcel: true);
            Draw(3);
            Assert.AreEqual("PickCarry", Pose);
            Assert.IsFalse(Tool);
            _time += .68f;
            Draw(3);
            Assert.AreEqual("CarryParcel", Tool.name);
            Assert.AreSame(Hero.right, Tool.parent);
            Cue(InkMove.Sword, .9f);
            Draw(3);
            Assert.IsFalse(Tool);
            _time += .9f;
            Draw(3);
            Assert.AreEqual("CarryParcel", Tool.name);
            Draw(3, effects: Indicators.Hidden, local: false);
            Assert.IsFalse(Tool);
            Draw(3, local: false);
            Assert.AreEqual("CarryParcel", Tool.name);
            Facts();
            Draw(3, local: false);
            Assert.IsFalse(Tool);
        }

        [Test]
        public void OnlyObservedArenaTransitionsShowTravelPoses()
        {
            Facts();
            Draw(status: ActorStatus.Lobby);
            Draw();
            Assert.AreEqual("Arrival", Pose);
            _time += 1;
            Facts(due: .34f);
            Draw();
            Assert.AreEqual("TeleportOut", Pose);
            Facts();
            Draw();
            Assert.AreEqual("Idle", Pose);
            Facts(arena: true);
            Draw(x: 810);
            Assert.AreEqual("Idle", Pose);
            _time += .08f;
            Facts(arena: true, immune: true);
            Draw(x: 810);
            Assert.AreEqual("TeleportIn", Pose);
            _time += 1;
            Draw(x: 810);
            Assert.AreEqual("Idle", Pose);
            Draw(effects: Indicators.Hidden, local: false);
            Draw(x: 810, local: false);
            Assert.AreEqual("Idle", Pose);
        }
    }
}
