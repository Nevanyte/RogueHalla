using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Exercise the actual rig and public pose clocks without deriving any gameplay result.</summary>
    public sealed class SculptedFootworkTests
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        static object Read(object target, string name) => target.GetType().GetField(name, Flags).GetValue(target);
        static object Do(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Flags).Invoke(target, args);
        static readonly string[] All = Enum.GetNames(typeof(MobTypeId)).Concat(new[] { "Zombie" }).ToArray();

        GameObject _scene;
        Transform _parent;
        object _cache, _actor;
        FieldRig Rig => (FieldRig)Read(_actor, "_field");
        Transform[] Bones => (Transform[])Read(_actor, "_joints");
        object Travel => Read(_actor, "_travel");
        T Property<T>(string key) => (T)_actor.GetType().GetProperty(key, Flags).GetValue(_actor);
        string Pose => Property<string>("Pose");
        int Ordinal => Property<int>("Ordinal");
        float Key => (float)Read(_actor, "_paintFrame");

        [SetUp] public void Begin()
        {
            _scene = new GameObject("Footwork and interrupted windups");
            _parent = new GameObject("Observed position").transform;
            _parent.SetParent(_scene.transform, false);
            var type = typeof(FieldRig).Assembly.GetType("Roguehalla.Client.SculptureCache");
            _cache = Activator.CreateInstance(type, new object[] { _scene.transform });
        }

        [TearDown] public void End()
        {
            ((IDisposable)_cache).Dispose();
            Object.DestroyImmediate(_scene);
        }

        void Take(string id)
        {
            if (_actor != null) Do(_cache, "Rest", _actor);
            _parent.localPosition = Vector3.zero;
            _actor = Do(_cache, "Take", _parent, id, false);
            Assert.NotNull(Travel, id);
            Draw(0);
        }

        void Draw(float time, float facing = 0, float step = 0, bool reduced = false, bool hidden = false, bool dead = false)
        {
            _parent.localPosition += new Vector3(0, step * ArenaView.GroundSquash);
            Do(_actor, "Present", time, facing, null, dead, false, reduced, 120, 1f, hidden ? 0f : 1f,
                Color.white, 0f, -1f, null);
            Assert.Less(Vector3.Distance(_parent.position, ((Transform)Read(_actor, "Root")).position), .00001f);
        }

        void Cue(float now, InkMove kind, float wait, float aim = 0) => Do(_actor, "Cue", kind, aim, wait, now, false);

        [Test]
        public void EveryGroundedRigCanStrafeOrBackUpAndFliersKeepFreeJoints()
        {
            int chains = 0;
            foreach (var id in All)
            {
                Take(id);
                var index = Read(Travel, "_index");
                var legs = (FieldRig.Leg[])Read(index, "legs");
                bool flying = id == "Bloatfly" || id == "FrostWisp" || id == "SeraphShard";
                Assert.AreEqual(flying, legs.Length == 0, id);
                chains += legs.Length;
                var joints = Bones;
                var rig = Rig;
                foreach (Vector3 dir in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left,
                    new Vector3(-.00000001f, 0, 1), new Vector3(.00000001f, 0, 1) })
                {
                    rig.Sample(rig.Find("Idle"), 0, joints);
                    Do(Travel, "Apply", joints, dir, .143f, 1f, false);
                    for (int n = 0; n < legs.Length; n++)
                    {
                        float y = (float)Do(Travel, "Height", n, dir, .143f);
                        Assert.That(y, Is.InRange(-.0005f, 2f), id);
                    }
                    Assert.IsTrue(joints.All(j => !float.IsNaN(j.localRotation.w + j.localPosition.sqrMagnitude)));
                }
            }
            Assert.AreEqual(31, All.Length);
            Assert.AreEqual(68, chains);
        }

        [Test]
        public void CancellingEveryCreatureStartsAtTheVisiblePoseAndCannotSpendTheNextRelease()
        {
            foreach (var id in All)
            {
                Take(id);
                InkMove move = id == "Zombie" ? InkMove.Fists : InkMove.Sword;
                Draw(.02f, 0, .04f);
                Cue(.02f, move, .2f);
                Draw(.09f, 0, .17f);
                var joints = Bones;
                var sample = joints.Select(b => (b.localPosition, b.localRotation, b.localScale)).ToArray();
                Do(_actor, "Interrupt", .09f);
                Draw(.09f);
                Assert.AreEqual("Cancel", Pose, id);
                for (int i = 0; i < joints.Length; i++)
                {
                    Assert.Less(Vector3.Distance(joints[i].localPosition, sample[i].localPosition), .00001f, id);
                    Assert.Greater(Mathf.Abs(Quaternion.Dot(joints[i].localRotation, sample[i].localRotation)), .99999f, id);
                    Assert.Less(Vector3.Distance(joints[i].localScale, sample[i].localScale), .00001f, id);
                }
                for (int j = 1; j <= 4; j++) Draw(.09f + j * .05f, .34f, -.1f);
                Assert.That(Pose, Is.EqualTo("Walk").Or.EqualTo("Move"), id);
                Cue(.30f, move, 0, .49f);
                Draw(.30f, 1.8f);
                Assert.AreEqual(0, Ordinal, id);
                Assert.AreEqual(.49f, Property<float>("Heading"), .00001f);
                Do(_actor, "Interrupt", .30f);
                Draw(.32f, step: .04f);
                Assert.AreNotEqual("Cancel", Pose, id);
            }
        }

        [Test]
        public void MeleeApproachesStayMonotoneBelowContactUntilTheActualAimArrives()
        {
            int count = 0;
            foreach (var id in All)
            {
                Take(id);
                int mark = (int)Read(Read(Travel, "_index"), "mark");
                if (mark == 0) continue;
                float start = .05f;
                for (int ord = 0; ord < 3; ord++)
                {
                    float prior = -1;
                    Cue(start, InkMove.Sword, .1f, .21f);
                    for (int j = 0; j <= 13; j++)
                    {
                        Draw(start + j / 120f, 2.4f, -.018f);
                        Assert.AreEqual(.21f, Property<float>("Heading"), .00001f);
                        Assert.AreEqual(ord, Ordinal);
                        Assert.Less(Key, mark);
                        Assert.GreaterOrEqual(Key + .00001f, prior);
                        prior = Key;
                    }
                    Assert.AreEqual(mark - .1875f, Key, .001f, id);
                    Cue(start + .11f, InkMove.Sword, 0, -1.83f);
                    Draw(start + .11f, .28f, .01f);
                    Assert.AreEqual(-1.83f, Property<float>("Heading"), .00001f);
                    Assert.AreEqual(mark, Key, .00001f);
                    start += .2f;
                    count++;
                }
            }
            Assert.AreEqual(51, count);
        }

        [TestCase("RatOgre", InkMove.Bow)]
        [TestCase("Pardoner", InkMove.Bow)]
        [TestCase("RotMonk", InkMove.Bow)]
        [TestCase("AshDrake", InkMove.Wand)]
        [TestCase("BloodSaint", InkMove.Wand)]
        public void NoEarlyShotDuringAHeldRangedPreparation(string id, InkMove move)
        {
            Take(id);
            Cue(0, move, .6f);
            for (int i = 1; i <= 13; i++) Draw(i * .05f, 2.1f, .11f);
            Assert.AreEqual(Rig.info.releaseFrame - 1, Key, .0001f);
            Do(_actor, "Interrupt", .65f);
            Draw(.65f);
            Assert.AreEqual("Cancel", Pose);
            Assert.AreEqual(0, (int)Read(_actor, "_next"));
        }

        [Test]
        public void ZombieAlternatesHandsOnlyAfterReleaseAndRecoversFromTheThird()
        {
            Take("Zombie");
            int right = Array.IndexOf(Rig.info.nodes, "Shoulder 1");
            int left = Array.IndexOf(Rig.info.nodes, "Shoulder -1");
            Quaternion lead = Quaternion.identity;
            for (int i = 0; i < 3; i++)
            {
                float at = i + .03f;
                Draw(at);
                Cue(at, InkMove.Fists, .2f);
                Draw(at + .06f, 1.4f, -.11f);
                Assert.AreEqual("Windup", Pose);
                Do(_actor, "Interrupt", at + .06f);
                Draw(at + .08f, -.6f, -.04f);
                Assert.AreEqual("Cancel", Pose);
                Cue(at + .1f, InkMove.Fists, .2f);
                Draw(at + .2f);
                Draw(at + .28f, step: .14f);
                Assert.AreEqual("Attack", Pose);
                Assert.AreEqual(i, Ordinal);
                Cue(at + .3f, InkMove.Fists, 0, .3f);
                Draw(at + .3f);
                var a = Bones[right].localRotation;
                var b = Bones[left].localRotation;
                var mirrored = new Quaternion(b.x, -b.y, -b.z, b.w);
                if (i == 0) lead = a;
                if (i == 1) Assert.Less(Quaternion.Angle(lead, mirrored), .1f);
                if (i == 2)
                {
                    Assert.Less(Quaternion.Angle(a, mirrored), .1f);
                    Assert.Greater(Quaternion.Angle(lead, a), 5f);
                }
                Draw(at + .38f, step: -.1f);
                Draw(at + .46f, step: -.1f);
                Assert.AreEqual("Recover", Pose);
            }
            Assert.AreEqual(0, (int)Read(_actor, "_next"));
        }

        [Test]
        public void LostSightReducedMotionDeathAndPositionCutsDiscardReturns()
        {
            Take("AvalancheTroll");
            for (int k = 0; k < 4; k++)
            {
                Draw(k);
                Cue(k, InkMove.Axe, .25f);
                Draw(k + .08f, step: .16f);
                Do(_actor, "Interrupt", k + .08f);
                Draw(k + .09f);
                Assert.AreEqual("Cancel", Pose);
                Draw(k + .10f, step: k == 3 ? 7 : .071f, hidden: k == 0, reduced: k == 1, dead: k == 2);
                if (k == 2) Assert.AreEqual("Defeat", Pose);
                Draw(k + .12f);
                Assert.AreNotEqual("Cancel", Pose);
                Assert.AreEqual("Idle", Pose);
            }
        }

        [Test]
        public void RejectsBadPoseDataAndCanStillPresentTheOriginalWalk()
        {
            Take("Wyrmling");
            var travel = Travel;
            var index = Read(travel, "_index");
            var load = travel.GetType().GetMethod("Load", Static);
            var invalid = new FieldRig.Index { id = "Wyrmling", nodes = new[] { "Wrong rig" } };
            Assert.IsNull(load.Invoke(null, new object[] { invalid }));
            Assert.AreSame(travel, load.Invoke(null, new object[] { Rig.info }));
            // The cached data is read-only. Mutate only a fresh copy.
            var clone = JsonUtility.FromJson(JsonUtility.ToJson(index), index.GetType());
            ((float[])Read(clone, "approach"))[8] = float.NaN;
            var valid = travel.GetType().GetMethod("ValidApproach", Static);
            Assert.IsFalse((bool)valid.Invoke(null, new[] { clone }));
            Assert.IsTrue((bool)valid.Invoke(null, new[] { index }));
            var data = (float[])((float[])Read(travel, "_keys")).Clone();
            var verify = travel.GetType().GetMethod("Valid", Static);
            data[2] = float.PositiveInfinity;
            Assert.IsFalse((bool)verify.Invoke(null, new object[] { index, data, Rig.info.nodes.Length }));
            var field = _actor.GetType().GetField("_travel", Flags);
            try
            {
                field.SetValue(_actor, null);
                Draw(.04f, step: .11f);
                Assert.AreEqual("Move", Pose);
                Cue(.04f, InkMove.Axe, .25f);
                Draw(.09f, step: -.12f);
                Do(_actor, "Interrupt", .09f);
                Draw(.11f);
                Assert.AreEqual("Cancel", Pose);
                Draw(.2f);
                Draw(.29f);
                Assert.AreEqual("Idle", Pose);
            }
            finally { field.SetValue(_actor, travel); }
        }
    }
}
