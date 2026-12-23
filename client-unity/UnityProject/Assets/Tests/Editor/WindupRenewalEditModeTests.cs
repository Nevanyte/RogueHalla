using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>
    /// P-UI-NOTICE-1: a mob's wind-up mark on the ground lasts as long as the wind-up, although the server gives every mob a new id
    /// on each tick. Driven as MatchClient drives the arena: the fx of a tick arrive before its snapshot, then the snapshot's actors
    /// are retained and presented.
    /// </summary>
    public sealed class WindupRenewalEditModeTests
    {
        GameObject _go;
        ArenaView _arena;

        [SetUp]
        public void SetUp()
        {
            WeaponShapes.Set(new List<WeaponShape> { new WeaponShape { Weapon = 0, Kind = 1, Reach = 112, HalfArc = .785f } });
            _go = new GameObject("arena");
            _arena = _go.AddComponent<ArenaView>();
            typeof(ArenaView).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_arena, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            WeaponShapes.Clear();
        }

        static InterpActor Mob(uint id, float x, ActorStatus status = ActorStatus.Alive) => new InterpActor
        {
            Id = id, Kind = ActorKind.RegionalMob, MobType = MobTypeId.EmberImp, Faction = FactionId.Fire, Weapon = WeaponId.Sword,
            Status = status, HpPct = (byte)(status == ActorStatus.Alive ? 100 : 0), X = x, Y = 300
        };

        void Snapshot(params InterpActor[] actors)
        {
            _arena.RetainObservedActors(actors.ToList(), null, true);
            _arena.Present(actors.ToList(), null, null, 0f);
        }

        void Fx(params WireFx[] items)
        {
            var fx = new ServerMsg.Fx { Tick = 1 };
            fx.List.AddRange(items);
            _arena.ConfirmedFx(fx);
        }

        static WireFx Windup(uint by) => new WireFx { Kind = FxKind.Windup, By = by, Weapon = 0, A = 0f, Ms = 60000 };

        /// <summary>Where each mark on the ground starts, left to right.</summary>
        float[] Marks() => _go.transform.Find("Melee hit zones").Cast<Transform>().Where(t => t.gameObject.activeSelf)
            .Select(t => t.GetComponent<MeshFilter>().sharedMesh.vertices[0].x).OrderBy(x => x).ToArray();

        static void AssertMarks(float[] marks, string when, params float[] mobsAt)
        {
            Assert.AreEqual(mobsAt.Length, marks.Length, "marks on the ground " + when);
            for (int i = 0; i < mobsAt.Length; i++)
                Assert.AreEqual(ArenaView.WorldPoint(mobsAt[i], 300).x, marks[i], .05f, "the mark is under its own mob " + when);
        }

        [Test]
        public void AMobsWindupMarkStaysAndFollowsItUntilItDies()
        {
            Snapshot(Mob(100, 300));
            Fx(Windup(101));
            Snapshot(Mob(101, 300));
            AssertMarks(Marks(), "when the wind-up starts", 300);
            Snapshot(Mob(102, 306));
            AssertMarks(Marks(), "one snapshot later", 306);
            Snapshot(Mob(103, 310));
            AssertMarks(Marks(), "two snapshots later", 310);
            Snapshot(Mob(104, 310, ActorStatus.Dead));
            AssertMarks(Marks(), "after the mob died mid wind-up");
        }

        [Test]
        public void ACancelOrStaggerNamingTheNextIdRemovesThatMobsMarkOnly()
        {
            Snapshot(Mob(100, 300), Mob(200, 900));
            Fx(Windup(101), Windup(201));
            Snapshot(Mob(101, 300), Mob(201, 900));
            Snapshot(Mob(102, 300), Mob(202, 900));
            AssertMarks(Marks(), "with both mobs still winding up", 300, 900);

            Fx(new WireFx { Kind = FxKind.Cancel, Id = 103 });   // tick 103's cancel, ahead of tick 103's snapshot
            Snapshot(Mob(103, 300), Mob(203, 900));
            AssertMarks(Marks(), "after the first mob's cancel", 900);

            Fx(new WireFx { Kind = FxKind.Stagger, Id = 204 });
            Snapshot(Mob(104, 300), Mob(204, 900));
            AssertMarks(Marks(), "after the second mob's stagger");
        }
    }
}
