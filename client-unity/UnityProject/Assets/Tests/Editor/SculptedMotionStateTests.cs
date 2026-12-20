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
    public sealed class SculptedMotionStateTests
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const uint Id = 51;
        const float X = 372.5f, Y = 942.25f;
        GameObject _root;
        SpriteActorPresenter _actors;
        Func<float> _old;
        float _time;
        object Active => ((IDictionary)Get(_actors, "_active"))[Id];
        object Figure => Get(Active, "Figure");
        Transform Root => (Transform)Get(Figure, "Root");
        string Pose => (string)Figure.GetType().GetProperty("Pose", Fields).GetValue(Figure);
        static object Get(object instance, string key) => instance.GetType().GetField(key, Fields).GetValue(instance);
        static object Call(object instance, string key, params object[] args) => instance.GetType().GetMethod(key, Fields).Invoke(instance, args);
        static readonly string[] Boss = { "Wyrmling", "AshDrake", "Executioner", "Gaoler", "RatOgre",
            "PoxBehemoth", "GlacialWarden", "AvalancheTroll", "BloodSaint", "Archon" };

        [SetUp] public void Begin()
        {
            _root = new GameObject("Observed state changes");
            _actors = new SpriteActorPresenter(_root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            _actors.EnableSculpture();
            _old = SpriteActorPresenter.FadeClock;
            _time = 200;
            SpriteActorPresenter.FadeClock = () => _time;
        }

        [TearDown] public void End()
        {
            _actors.DisposeSculpture();
            SpriteActorPresenter.FadeClock = _old;
            Object.DestroyImmediate(_root);
        }

        void Draw(MobTypeId mob, ActorStatus state = ActorStatus.Alive, float facing = .7f, float x = X)
        {
            _actors.Begin();
            _actors.Present(Id, x, Y, facing, 65, FactionId.Frost, state, WeaponId.Sword,
                ActorKind.RegionalMob, mob, 0, 0, false);
            _actors.End();
            _actors.StepFades();
        }

        void Cue(float angle, float windup) =>
            Call(_actors, "SculptureCue", Id, InkMove.Sword, angle, windup, false);

        [Test]
        public void TheTenCollapsesAndTwentyDissolvesAreBoundToTheObservedVictim()
        {
            var found = new HashSet<string>();
            foreach (MobTypeId mob in Enum.GetValues(typeof(MobTypeId)))
            {
                _time += 2;
                Draw(mob);
                _time += .4f;
                Draw(mob);
                bool boss = Boss.Contains(mob.ToString());
                string key = (boss ? "Boss_" : "Mob_") + mob;
                var residue = Get(Figure, "_residue");
                Assert.IsNotNull(residue);
                var original = (Transform)Get(residue, "_builtIn");
                Assert.AreEqual(0, original.childCount);
                var body = (Renderer)Get(Figure, "_body");
                Assert.IsTrue(body.enabled);
                Draw(mob, ActorStatus.Dead);
                Assert.AreEqual("Defeat", Pose);
                Assert.AreEqual(Vector3.zero, original.localScale);
                Assert.AreEqual(0, Root.GetComponentsInChildren<Renderer>().Count(r => r.name == key));
                _time += boss ? .86f : .23f;
                Draw(mob, ActorStatus.Dead);
                var displayed = Root.GetComponentsInChildren<Renderer>().Single(r => r.name == key);
                Assert.IsTrue(displayed.enabled && found.Add(key));
                Assert.AreEqual(boss, displayed is MeshRenderer);
                Assert.Less((Root.position - ArenaView.WorldPoint(X, Y)).magnitude, .0003f);
                var block = new MaterialPropertyBlock();
                displayed.GetPropertyBlock(block);
                Assert.Greater(block.GetFloat("_Coverage"), .5f);
                if (boss)
                {
                    Assert.Less(Vector2.Distance(Root.position, displayed.transform.position), .04f);
                    Assert.IsTrue(displayed.sortingOrder < body.sortingOrder);
                }
                else
                {
                    Assert.GreaterOrEqual(((SkinnedMeshRenderer)displayed).bones.Length, 13);
                    Assert.IsTrue(displayed.sortingOrder > body.sortingOrder);
                }
                _time += .19f;
                Draw(mob, ActorStatus.Dead);
                var bp = new MaterialPropertyBlock();
                body.GetPropertyBlock(bp);
                Assert.Greater(bp.GetVector("_Response").w, .7f);
                _time += 1.5f;
                Draw(mob, ActorStatus.Dead);
                Assert.IsFalse(displayed.gameObject.activeSelf);
                Assert.IsFalse(body.enabled);
                Draw(mob);
                Assert.IsTrue(body.enabled);
                Assert.IsFalse(displayed.gameObject.activeSelf);
            }
            Assert.AreEqual(30, found.Count);
        }

        [Test]
        public void CullAndReentryCannotReplayAnOldDeath()
        {
            var mob = MobTypeId.Archon;
            Draw(mob);
            _time += .3f;
            Draw(mob, ActorStatus.Dead);
            _time += .8f;
            Draw(mob, ActorStatus.Dead);
            var mark = Root.GetComponentsInChildren<Renderer>().Single(r => r.name == "Boss_Archon");
            Call(_actors, "SculptureViewport", true, new Vector3(100, 200), new Vector2(4, 4));
            Draw(mob, ActorStatus.Dead);
            Assert.IsFalse(mark.gameObject.activeInHierarchy);
            Call(_actors, "SculptureViewport", false, Vector3.zero, Vector2.zero);
            Draw(mob, ActorStatus.Dead);
            _time += .9f;
            Draw(mob, ActorStatus.Dead);
            Assert.IsFalse(mark.gameObject.activeInHierarchy);
            Draw(mob);
            Assert.IsFalse(mark.gameObject.activeInHierarchy);
        }

        [Test]
        public void ReducedMotionSuppressesTravellingShardsAndKeepsTheGroundSeal()
        {
            foreach (var mob in new[] { MobTypeId.Bailiff, MobTypeId.Gaoler })
            {
                Draw(mob);
                _time += .35f;
                Draw(mob, ActorStatus.Dead);
                _time += mob == MobTypeId.Bailiff ? .26f : .91f;
                Call(_actors, "PoseFigure", Active, .1f, 410, 1f, true, true);
                var marks = Root.GetComponentsInChildren<Renderer>();
                Assert.IsFalse(marks.Any(r => r.name.StartsWith("Mob_", StringComparison.Ordinal)));
                Assert.AreEqual(mob == MobTypeId.Gaoler, marks.Any(r => r.name == "Boss_Gaoler"));
                var block = new MaterialPropertyBlock();
                ((Renderer)Get(Figure, "_body")).GetPropertyBlock(block);
                Assert.AreEqual(0, block.GetVector("_Response").w);
            }
        }

        [Test]
        public void EveryObservedReleaseAdvancesOnePoseAndAllThreeKeepContact()
        {
            int grounded = 0, feet = 0;
            var turns = new[] { "AttackFirst", "AttackSecond", "AttackThird" };
            foreach (MobTypeId mob in Enum.GetValues(typeof(MobTypeId)))
            {
                _time += 2;
                Draw(mob);
                var rig = (FieldRig)Get(Figure, "_field");
                var joints = (Transform[])Get(Figure, "_joints");
                var facing = (Transform)Get(Figure, "_face");
                var basis = facing.worldToLocalMatrix;
                var before = new Vector3[joints.Length];
                if (rig.info.soles.Length != 0) grounded++;
                feet += rig.info.soles.Length;
                for (int j = 0; j < 4; j++)
                {
                    float aim = (j - 1) * 1.52f;
                    Cue(aim, .3f);
                    _time += .08f;
                    Draw(mob);
                    Assert.AreEqual(turns[j % turns.Length], Pose);
                    Cue(aim, 0);
                    Draw(mob);
                    Assert.AreEqual(turns[j % turns.Length], Pose);
                    Assert.AreEqual(rig.info.releaseFrame / 30f, (float)Get(Figure, "_release"), .0001f);
                    basis = facing.worldToLocalMatrix;
                    for (int k = 0; k < joints.Length; k++)
                    {
                        var point = basis.MultiplyPoint3x4(joints[k].TransformPoint(Vector3.forward));
                        if (j == 0) before[k] = point;
                        else Assert.Less(Vector3.Distance(point, before[k]), .0001f, mob + " " + joints[k].name);
                    }
                    _time += .8f;
                    Draw(mob);
                }
            }
            Assert.AreEqual(27, grounded);
            Assert.AreEqual(66, feet);
        }

        [Test]
        public void MidWindupCancellationStartsWhereTheActorWasAndKeepsItsOrdinal()
        {
            foreach (MobTypeId mob in Enum.GetValues(typeof(MobTypeId)))
            {
                _time += 1;
                Draw(mob);
                Cue(.9f, .55f);
                _time += .06f;
                Draw(mob, x: X + 3);
                var bones = (Transform[])Get(Figure, "_joints");
                var sample = bones.Select(b => b.localPosition).ToArray();
                var turns = bones.Select(b => b.localRotation).ToArray();
                _actors.ConfirmedCue(Id, FxKind.Cancel);
                Draw(mob, x: X + 3);
                Assert.AreEqual("Cancel", Pose);
                for (int k = 0; k < sample.Length; k++)
                {
                    Assert.Less(Vector3.Distance(bones[k].localPosition, sample[k]), .0001f);
                    Assert.Greater(Mathf.Abs(Quaternion.Dot(bones[k].localRotation, turns[k])), .9999f);
                }
                for (int k = 0; k < 4; k++)
                {
                    _time += .05f;
                    Draw(mob, x: X + 6 + 3 * k);
                }
                Assert.AreEqual("Move", Pose);
                Cue(-1, .27f);
                Draw(mob, x: X + 15);
                Assert.AreEqual("AttackFirst", Pose);
            }
        }

        [Test]
        public void TheStrideStaysOnTheGroundAcrossForwardBackAndSidewaysAttacks()
        {
            foreach (var mob in new[] { MobTypeId.Pardoner, MobTypeId.CinderHound, MobTypeId.AvalancheTroll,
                MobTypeId.AshDrake, MobTypeId.GlacialWarden, MobTypeId.PlagueRat })
            {
                for (int sector = 0; sector < 8; sector++)
                {
                    _time += 1;
                    Draw(mob);
                    var field = (FieldRig)Get(Figure, "_field");
                    var bones = (Transform[])Get(Figure, "_joints");
                    float angle = sector * Mathf.PI / 4;
                    Cue(angle, .38f);
                    for (int j = 1; j <= 8; j++)
                    {
                        _time += .045f;
                        Draw(mob, x: X + 3 * j);
                        var ground = ((Transform)Get(Figure, "_face")).worldToLocalMatrix;
                        foreach (var leg in field.info.soles)
                        foreach (var probe in leg.probes)
                        {
                            var local = ground * bones[probe.bone].localToWorldMatrix;
                            foreach (var v in probe.points) Assert.Greater(local.MultiplyPoint3x4(v).y, -.0002f);
                        }
                        Assert.Less(Vector3.Distance(Root.position, ArenaView.WorldPoint(X + 3 * j, Y)), .0003f);
                        Assert.AreEqual(angle, (float)Figure.GetType().GetProperty("Heading", Fields).GetValue(Figure), .0001f);
                    }
                }
            }
        }

        [Test]
        public void PublicCarrierIdentityIsRequiredAndAFlagDoesNotProveAParcel()
        {
            var flags = new List<CarrierFlagRow>();
            bool visible = true;
            Func<float,float,bool> see = (x, y) => visible;
            var method = typeof(ArenaView).GetMethod("CarriesParcel", BindingFlags.Static | BindingFlags.NonPublic);
            bool Check(string def, bool board, bool seen = true, QuestRowState state = QuestRowState.Open, double expiry = 4500)
            {
                var row = new WireQuestRow { Def = def, State = state, ExpiresAt = expiry, CarrierActor = seen ? Id : (uint?)null };
                var packet = new QuestsState { Available = true, View = new WireQuestView { Rows = new[] { row } } };
                var view = (QuestView)Activator.CreateInstance(typeof(QuestView), Fields, null, new object[] { packet }, null);
                QuestCarrierFlag.Rows(view, 1000, flags);
                return (bool)method.Invoke(null, new object[] { view, Id, board, flags, see });
            }
            Assert.IsTrue(Check("smugglers_run", true));
            Assert.IsFalse(Check("smugglers_run", true, false));
            Assert.IsFalse(Check("smugglers_run", true, true, QuestRowState.Done));
            foreach (string key in new[] { "the_burning_crown", "meditation", "bounty", "fort", "", "future" })
                Assert.IsFalse(Check(key, true), key);
            Assert.IsTrue(Check("long-haul", false));
            Assert.IsFalse(Check("long-haul", false, expiry: 1000));
            visible = false;
            Assert.IsFalse(Check("long-haul", false));
            Assert.IsTrue(Check("smugglers_run", true));
        }

        [Test]
        public void FoldedFlagsRespectExistingVisibilityAndKeepTheirFootAnchor()
        {
            var f = new QuestCarrierFlags(_root.transform);
            typeof(QuestCarrierFlags).GetField("Meshes", Fields).SetValue(f, Get(_actors, "_sculpture"));
            bool visible = false;
            bool Actor(uint id, out float x, out float y) { x = X; y = Y; return visible && id == Id; }
            var rows = new[] { new CarrierFlagRow { Actor = Id }, new CarrierFlagRow { Actor = Id + 1 } };
            void Show(bool giver, bool old) => f.Update(rows, Actor, (x, y) => giver, old);
            Show(true, true);
            Assert.AreEqual(0, f.Shown);
            visible = true;
            Show(false, true);
            Assert.AreEqual(0, f.Shown);
            Show(false, false);
            Assert.AreEqual(1, f.Shown);
            var cloth = _root.GetComponentsInChildren<MeshRenderer>().Single(r => r.name == "QuestCarrierFlag");
            Assert.IsTrue(cloth.enabled);
            Assert.Less((cloth.transform.position - ArenaView.WorldPoint(X, Y) - Vector3.up * 1.75f).magnitude, .001f);
            Assert.Less(Vector2.Distance(cloth.bounds.size, new Vector2(14f/32, 12f/32)), .0001f);
            for (int i = 0; i < 15; i++) Show(true, false);
            Assert.AreEqual(1, _root.GetComponentsInChildren<MeshRenderer>().Count(r => r.name == cloth.name));
            visible = false;
            Show(true, false);
            Assert.IsFalse(cloth.enabled);
        }
    }
}
