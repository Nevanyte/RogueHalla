using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Exercise the actual rig and public pose clocks without deriving any gameplay result.</summary>
    public sealed class SculptedWandworkOracleTests
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static object Read(object target, string name) => target.GetType().GetField(name, Flags).GetValue(target);
        static object Do(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Flags).Invoke(target, args);

        GameObject _scene;
        Transform _parent;
        object _cache, _actor;
        BrushFighter Hero => (BrushFighter)Read(_actor, "_hero");
        T Property<T>(string key) => (T)_actor.GetType().GetProperty(key, Flags).GetValue(_actor);

        [SetUp] public void Begin()
        {
            _scene = new GameObject("A free hand on a moving champion");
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
            _actor = Do(_cache, "Take", _parent, id, true);
            Assert.NotNull(Hero, id);
            Draw(0);
        }

        void Draw(float time, float facing = 0, float step = 0, bool reduced = false, bool hidden = false, bool dead = false)
        {
            _parent.localPosition += new Vector3(0, step * ArenaView.GroundSquash);
            Do(_actor, "Present", time, facing, (WeaponId?)WeaponId.Wand, dead, false, reduced, 120, 1f, hidden ? 0f : 1f,
                Color.white, 0f, -1f, null);
            Assert.Less(Vector3.Distance(_parent.position, ((Transform)Read(_actor, "Root")).position), .00001f);
        }

        void Cue(float now, InkMove kind, float wait, float aim = 0) => Do(_actor, "Cue", kind, aim, wait, now, false);

        static object Library() => Activator.CreateInstance(
            typeof(FieldRig).Assembly.GetType("Roguehalla.Client.InkTraces"), true);

        object Sample(object library, bool preparing)
        {
            object[] values = { library, InkMove.Wand, preparing, .57f, null };
            bool found = (bool)Do(_actor, "BrushPose", values);
            return found ? values[4] : null;
        }

        [TestCase("Eldra")]
        [TestCase("Varr")]
        [TestCase("Moss")]
        [TestCase("Torven")]
        [TestCase("Solvi")]
        public void ThePreparedWashFollowsThePosedHandAndEndsAtRelease(string name)
        {
            Take(name);
            var library = Library();
            Assert.IsNull(Sample(library, true));
            Cue(.1f, InkMove.Wand, .4f, -1.09f);
            Draw(.31f, 2.6f, .09f);
            var pose = Sample(library, true);
            Assert.IsNotNull(pose);
            var trace = Read(pose, "OtherPalm");
            Assert.IsNotNull(trace, "A posed wand windup needs the free palm in the current body frame");
            var hand = (Vector3)trace;
            var face = (Transform)Read(_actor, "_face");
            var local = face.InverseTransformPoint(Hero.left.position);
            Assert.Less(Vector3.Distance(hand, new Vector3(local.z, -local.x, local.y)), .00001f);
            Cue(.5f, InkMove.Wand, 0, .32f);
            Draw(.5f, -1.8f, -.15f);
            Assert.AreEqual(.32f, Property<float>("Heading"), .00001f);
            Assert.IsNull(Sample(library, true));
            Assert.IsNull(Read(Sample(library, false), "OtherPalm"));
        }
    }
}
