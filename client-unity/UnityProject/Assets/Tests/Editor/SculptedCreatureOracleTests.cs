using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Exercise the actual rig and public pose clocks without deriving any gameplay result.</summary>
    public sealed class SculptedCreatureOracleTests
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

        [TestCase("RimeStalker", InkMove.Shield, 9)]
        [TestCase("ChainWarden", InkMove.Sword, 11)]
        [TestCase("Bloatfly", InkMove.Bow, 11)]
        [TestCase("Penitent", InkMove.Wand, 3)]
        public void AVisiblePreparationAddsOneSilhouetteAccentWithoutMovingTheStrike(string id, InkMove kind, int bone)
        {
            Take(id);
            Cue(.1f, kind, .2f, -.63f);
            Draw(.2f, 1.47f, .07f);
            Assert.Less(Key, Rig.info.releaseFrame);
            Assert.AreEqual(-.63f, Property<float>("Heading"), .0001f);
            var crest = Bones[bone].localRotation;
            var motion = Rig.Find(Pose);
            Rig.Sample(motion, Key / 30, Bones);
            Assert.That(Quaternion.Angle(crest, Bones[bone].localRotation), Is.GreaterThan(3));
            Cue(.3f, kind, 0, 1.16f);
            Draw(.3f, -.23f, -.11f);
            Assert.That(Key, Is.EqualTo(Rig.info.releaseFrame).Within(.001f));
            Assert.AreEqual(1, (int)Read(_actor, "_next"));
            var contact = Bones[bone].localRotation;
            Rig.Sample(Rig.Find(Pose), Key / 30, Bones);
            Assert.Less(Quaternion.Angle(contact, Bones[bone].localRotation), .08f);
        }

        [Test]
        public void TheGlacialBowHasAHighChromaEdgeAboveTheOldSnowWash()
        {
            Take("FrostbowSentry");
            Assert.AreEqual("Ice recurve grip", Rig.info.nodes[5]);
            var bytes = Resources.Load<TextAsset>("Sculpture/FrostbowSentry").bytes;
            int n = Rig.info.vertices;
            int bone = 8 + BitConverter.ToInt32(bytes, 4) + n * 15;
            int paint = bone + n;
            int lit = 0;
            for (int i = 0; i < n; i++)
            {
                int p = paint + 3 * i;
                if (bytes[bone + i] == 5 && bytes[p] < 194 &&
                    (bytes[p + 1] > 230 || bytes[p + 2] > 230)) lit++;
            }
            Assert.That(lit, Is.GreaterThan(125));
        }
    }
}
