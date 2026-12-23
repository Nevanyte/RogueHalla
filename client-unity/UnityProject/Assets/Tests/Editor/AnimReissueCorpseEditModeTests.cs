using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>A corpse within half a tile of a lookalike: each keeps its own art across renewed ids (P-ANIM-REISSUE-1).</summary>
    public sealed class AnimReissueCorpseEditModeTests
    {
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const float Living = 640, Corpse = 650; // sim units; the successor radius is 16
        GameObject _root;
        ArenaView _arena;
        SpriteActorPresenter _actors;
        Func<float> _clock;
        float _now;
        uint _serial, _living, _corpse;

        [SetUp]
        public void SetUp()
        {
            _clock = SpriteActorPresenter.FadeClock;
            _now = 50; _serial = 1000;
            SpriteActorPresenter.FadeClock = () => _now;
            SpriteActorPresenter.ContinuityEnabled = true;
            ShowcaseSprites.Initialize();
            _root = new GameObject("Corpse beside a lookalike");
            _arena = _root.AddComponent<ArenaView>();
            if (Read(_arena, "_propsRoot") == null) typeof(ArenaView).GetMethod("Awake", Members).Invoke(_arena, null);
            _arena.EnableSculpture();
            _actors = (SpriteActorPresenter)Read(_arena, "_actors");
            _actors.ExitFadesAllowed = true;
        }

        [TearDown]
        public void TearDown()
        {
            SpriteActorPresenter.FadeClock = _clock;
            _arena.ReleasePresentation();
            Object.DestroyImmediate(_root);
        }

        static object Read(object host, string name) => host.GetType().GetField(name, Members).GetValue(host);

        static InterpActor Hound(uint id, float x, ActorStatus status) => new InterpActor {
            Id = id, X = x, Y = 640, Status = status, HpPct = 100, Kind = ActorKind.RegionalMob, Faction = FactionId.Fire,
            MobType = MobTypeId.CinderHound, Weapon = WeaponId.Fists
        };

        // One snapshot with new ids, rendered for three frames. The corpse row comes first.
        void Tick(ActorStatus living)
        {
            _corpse = ++_serial; _living = ++_serial;
            for (int frame = 0; frame < 3; frame++)
            {
                _now += 1f / 60;
                _arena.RetainObservedActors(new List<InterpActor> {
                    Hound(_corpse, Corpse, ActorStatus.Dead), Hound(_living, Living, living) }, null);
            }
        }

        // The old body leaves in the same snapshot.
        void TickWithoutTheCorpse(ActorStatus living)
        {
            _living = ++_serial; _now += 1f / 60;
            _arena.RetainObservedActors(new List<InterpActor> { Hound(_living, Living, living) }, null);
        }

        object Art(uint id) => ((IDictionary)Read(_actors, "_active"))[id];
        string Pose(uint id)
        {
            var figure = Read(Art(id), "Figure");
            return (string)figure.GetType().GetProperty("Pose", Members).GetValue(figure);
        }
        Quaternion[] Joints(uint id) =>
            ((Transform[])Read(Read(Art(id), "Figure"), "_joints")).Select(j => j.localRotation).ToArray();

        static float Worst(Quaternion[] a, Quaternion[] b) => a.Select((q, i) => Quaternion.Angle(q, b[i])).Max();

        string Windup()
        {
            for (int i = 0; i < 8; i++) Tick(ActorStatus.Alive);
            var fx = new ServerMsg.Fx();
            fx.List.Add(new WireFx { Kind = FxKind.Windup, Weapon = (byte)WeaponId.Fists, Ms = 600, By = _living });
            _arena.ConfirmedFx(fx, 0, double.NaN);
            Tick(ActorStatus.Alive);
            Assert.AreNotEqual("Idle", Pose(_living), "the delivered warning starts an attack pose");
            return Pose(_living);
        }

        [Test]
        public void ACorpseBesideAWindingUpLookalikeKeepsBoth()
        {
            string windup = Windup();
            object living = Art(_living), corpse = Art(_corpse);
            var lying = Joints(_corpse);
            for (int i = 0; i < 6; i++)
            {
                Tick(ActorStatus.Alive);
                Assert.AreSame(living, Art(_living), "living art, tick " + i);
                Assert.AreSame(corpse, Art(_corpse), "corpse art, tick " + i);
                Assert.AreEqual(windup, Pose(_living), "wind-up, tick " + i);
                Assert.Less(Worst(lying, Joints(_corpse)), 1f, "the corpse stays lying, tick " + i);
            }
        }

        [Test]
        public void ALookalikeDyingAsTheCorpseLeavesKeepsItsOwnFall()
        {
            Windup();
            object living = Art(_living);
            TickWithoutTheCorpse(ActorStatus.Dead);
            Assert.AreSame(living, Art(_living), "the new body is not the old corpse's");
        }

        [Test]
        public void ALookalikeDyingBesideACorpseCarriesOntoItsOwnBody()
        {
            Windup();
            object living = Art(_living), corpse = Art(_corpse);
            var lying = Joints(_corpse);
            for (int i = 0; i < 4; i++)
            {
                Tick(ActorStatus.Dead);
                Assert.AreSame(living, Art(_living), "the dying creature's art, tick " + i);
                Assert.AreSame(corpse, Art(_corpse), "the older corpse's art, tick " + i);
                Assert.Less(Worst(lying, Joints(_corpse)), 1f, "the older corpse stays lying, tick " + i);
            }
        }
    }
}
