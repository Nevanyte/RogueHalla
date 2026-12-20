using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Exercise the actual rig and public pose clocks without deriving any gameplay result.</summary>
    public sealed class SculptedPortentsOracleTests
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
        object Travel => Read(_actor, "_travel");
        T Property<T>(string key) => (T)_actor.GetType().GetProperty(key, Flags).GetValue(_actor);
        string Pose => Property<string>("Pose");
        int Ordinal => Property<int>("Ordinal");
        float Key => (float)Read(_actor, "_paintFrame");

        [SetUp] public void Begin()
        {
            _scene = new GameObject("Compare the delivered anticipation and release clocks");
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

        [TestCase("Wyrmling", InkMove.Axe, false)]
        [TestCase("AshDrake", InkMove.Wand, true)]
        [TestCase("Executioner", InkMove.Sword, true)]
        [TestCase("Gaoler", InkMove.Shield, true)]
        [TestCase("RatOgre", InkMove.Bow, true)]
        [TestCase("PoxBehemoth", InkMove.Axe, false)]
        [TestCase("GlacialWarden", InkMove.Shield, true)]
        [TestCase("AvalancheTroll", InkMove.Axe, false)]
        [TestCase("BloodSaint", InkMove.Wand, true)]
        [TestCase("Archon", InkMove.Sword, false)]
        public void AVisibleEliteHasItsOwnBuildUpAndExactlyOneConfirmedRelease(string name, InkMove move, bool early)
        {
            Take(name);
            Cue(.1f, move, .25f, -.7f);
            Draw(.225f, .65f, .12f);
            float mark = Rig.info.releaseFrame;
            float standard = (mark - 1) / 60f;
            if (move != InkMove.Bow && move != InkMove.Wand)
                standard = (float)Do(Travel, "Approach", standard, 0);
            float difference = (Key - standard * 30f) * (early ? 1 : -1);
            Assert.Greater(difference, .002f, name + " should have its own timing within the anticipation");
            Assert.Less(Key, mark);
            Assert.AreEqual(-.7f, Property<float>("Heading"), .00001f);
            Assert.AreEqual(0, (int)Read(_actor, "_next"));
            Cue(.35f, move, 0, 1.21f);
            Draw(.35f, -1.97f, -.11f);
            Assert.AreEqual(mark, Key, .00001f);
            Assert.AreEqual(1.21f, Property<float>("Heading"), .00001f);
            Assert.AreEqual(1, (int)Read(_actor, "_next"));
        }
    }
}
