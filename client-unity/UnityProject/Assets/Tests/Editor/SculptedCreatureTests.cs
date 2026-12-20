using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Exercise the actual rig and public pose clocks without deriving any gameplay result.</summary>
    public sealed class SculptedCreatureTests
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static object Read(object target, string name) => target.GetType().GetField(name, Flags).GetValue(target);
        static object Do(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Flags).Invoke(target, args);

        GameObject _scene;
        Transform _parent;
        object _cache, _actor;
        FieldRig Rig => (FieldRig)Read(_actor, "_field");
        Transform[] Bones => (Transform[])Read(_actor, "_joints");
        T Property<T>(string key) => (T)_actor.GetType().GetProperty(key, Flags).GetValue(_actor);
        string Pose => Property<string>("Pose");
        int Ordinal => Property<int>("Ordinal");
        float Key => (float)Read(_actor, "_paintFrame");

        [SetUp] public void Begin()
        {
            _scene = new GameObject("Compare regional pose accents on confirmed times");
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
            Assert.AreEqual(id, Rig.info.id);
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

        Transform[] _reference;
        void Model(string name)
        {
            Take(name);
            _reference = new Transform[Bones.Length];
            for (int i = 0; i < Bones.Length; i++)
            {
                var t = new GameObject("Unmodified joint").transform;
                t.SetParent(_scene.transform, false);
                _reference[i] = t;
            }
        }

        void CheckLocalPose(float now, int a = -1, int b = -1, bool reduced = false)
        {
            // Capture the live silhouette first. Replay just the cue pass for
            // a joint-by-joint comparison before foot planting and the
            // usual suppression of the baked defeat mark.
            var liveRotation = a >= 0 ? Bones[a].localRotation : Quaternion.identity;
            var liveScale = a >= 0 ? Bones[a].localScale : Vector3.one;
            Assert.IsTrue((bool)Do(_actor, "ShowCue", now, .5f, reduced, -1f));
            if (a >= 0)
            {
                Assert.Less(Quaternion.Angle(liveRotation, Bones[a].localRotation), .1f);
                Assert.Less(Vector3.Distance(liveScale, Bones[a].localScale), .0001f);
            }
            Rig.Sample(Rig.Find(Pose), Key / 30f, _reference);
            var live = Bones;
            for (int i = 0; i < live.Length; i++)
            {
                var l = live[i];
                var r = _reference[i];
                float displacement = Vector3.Distance(l.localPosition, r.localPosition);
                float bend = Quaternion.Angle(l.localRotation, r.localRotation);
                float scale = Vector3.Distance(l.localScale, r.localScale);
                if (displacement > .00001f)
                    Assert.Fail("Joint origin moved on " + Rig.info.id + " at " + i);
                if (i == a || i == b)
                {
                    if (bend < 2 && scale < .008f)
                        Assert.Fail("Missing crest on " + Rig.info.id + " at " + i);
                }
                else if (bend > .1f || scale > .0001f)
                    Assert.Fail("Unexpected change on " + Rig.info.id + " at " + i);
            }
        }

        // Only terminal details may turn. All limbs that carry another
        // attachment, all pivots and the entire released pose are protected.
        [TestCase("EmberImp", InkMove.Axe, 8, -1)]
        [TestCase("CinderHound", InkMove.Axe, 10, -1)]
        [TestCase("MagmaBrute", InkMove.Axe, 3, 4)]
        [TestCase("FlameCaller", InkMove.Wand, 7, -1)]
        [TestCase("Bailiff", InkMove.Sword, 11, -1)]
        [TestCase("ChainWarden", InkMove.Sword, 11, 12)]
        [TestCase("Inquisitor", InkMove.Sword, 11, 12)]
        [TestCase("Pardoner", InkMove.Bow, 11, 12)]
        [TestCase("PlagueRat", InkMove.Bow, 17, -1)]
        [TestCase("Bloatfly", InkMove.Bow, 11, 12)]
        [TestCase("RotMonk", InkMove.Bow, 11, -1)]
        [TestCase("MiasmaWitch", InkMove.Wand, 11, 12)]
        [TestCase("FrostWisp", InkMove.Shield, 4, -1)]
        [TestCase("IceGolem", InkMove.Shield, 5, 6)]
        [TestCase("RimeStalker", InkMove.Shield, 9, -1)]
        [TestCase("FrostbowSentry", InkMove.Bow, 6, 7)]
        [TestCase("Acolyte", InkMove.Wand, 7, -1)]
        [TestCase("SeraphShard", InkMove.Wand, 4, 5)]
        [TestCase("Penitent", InkMove.Wand, 3, -1)]
        [TestCase("Zealot", InkMove.Sword, 6, -1)]
        [TestCase("BloodSaint", InkMove.Wand, 8, -1)]
        public void AccentFollowsTheDeliveredWindupOnly(string name, InkMove move, int first, int second)
        {
            Model(name);
            float hold = move == InkMove.Bow ? .6f : move == InkMove.Wand ? .4f : move == InkMove.Axe ? .25f : .1f;
            float mark = Rig.info.releaseFrame > 0 ? Rig.info.releaseFrame : 14;
            for (int heading = 0; heading < 8; heading++)
            for (int hit = 0; hit < 3; hit++)
            {
                float time = (heading * 3 + hit) * 1.125f + .1f;
                float aim = (heading - 4) * Mathf.PI / 4;
                float step = (heading % 2 == 0 ? 1 : -1) * .065f;
                Cue(time, move, hold, aim);
                Draw(time + .5f * hold, aim - 1, step);
                Assert.Less(Key, mark);
                CheckLocalPose(time + .5f * hold, first, second);
                Draw(time + .5f * hold, aim + 2);
                CheckLocalPose(time + .5f * hold, first, second);
                Assert.AreEqual(aim, Property<float>("Heading"), .0001f);
                Assert.AreEqual(hit, Ordinal);
                Draw(time + .69f * hold, aim, -step, reduced: true);
                CheckLocalPose(time + .69f * hold, reduced: true);
                Cue(time + hold, move, 0, aim + .27f);
                Draw(time + hold, -aim, -step);
                Assert.AreEqual(mark, Key, .001f);
                Assert.AreEqual(aim + .27f, Property<float>("Heading"), .0001f);
                Assert.AreEqual(hit, Ordinal);
                CheckLocalPose(time + hold);
            }
        }

        [Test]
        public void WiderPrayerOpensAroundALargerPearlAndAlwaysReleasesAtTheSameKey()
        {
            Model("BloodSaint");
            var sizes = new[] { .17f, .28f, .62f };
            for (int ordinal = 0; ordinal < 3; ordinal++)
            {
                float now = ordinal + .1f;
                Cue(now, InkMove.Wand, .4f, .81f);
                Draw(now + .21f, .46f);
                var pearl = Bones[8];
                Assert.AreEqual(sizes[ordinal], pearl.localScale.x, .0005f);
                Assert.AreEqual(pearl.localScale.x, pearl.localScale.y, .0001f);
                Assert.AreEqual(pearl.localScale.x, pearl.localScale.z, .0001f);
                CheckLocalPose(now + .21f, 8);
                Cue(now + .4f, InkMove.Wand, 0, .94f);
                Draw(now + .4f);
                Assert.AreEqual(14f, Key, .0001f);
                Assert.AreEqual(1, pearl.localScale.x, .001f);
                CheckLocalPose(now + .4f);
            }
        }

        [TestCase("PlagueRat", InkMove.Bow)]
        [TestCase("RotMonk", InkMove.Bow)]
        [TestCase("FlameCaller", InkMove.Wand)]
        [TestCase("MagmaBrute", InkMove.Axe)]
        [TestCase("BloodSaint", InkMove.Wand)]
        public void CancellationDoesNotSpendAnAttackOrAlterTheNextRelease(string name, InkMove move)
        {
            Model(name);
            Cue(.1f, move, .3f);
            Draw(.24f);
            Do(_actor, "Cancel");
            Draw(.31f);
            Assert.AreEqual(0, (int)Read(_actor, "_next"));
            Cue(.5f, move, 0, -.92f);
            Draw(.5f, 1.75f, -.11f);
            Assert.AreEqual(0, Ordinal);
            CheckLocalPose(.5f);
        }
    }
}
