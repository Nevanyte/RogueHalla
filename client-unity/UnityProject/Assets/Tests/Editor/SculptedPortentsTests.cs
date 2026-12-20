using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Exercise the actual rig and public pose clocks without deriving any gameplay result.</summary>
    public sealed class SculptedPortentsTests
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
            _scene = new GameObject("Projected preparation samples");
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

        static readonly string[] Names = { "Wyrmling", "AshDrake", "Executioner", "Gaoler", "RatOgre",
            "PoxBehemoth", "GlacialWarden", "AvalancheTroll", "BloodSaint", "Archon" };
        static readonly InkMove[] Tools = { InkMove.Axe, InkMove.Wand, InkMove.Sword, InkMove.Shield,
            InkMove.Bow, InkMove.Axe, InkMove.Shield, InkMove.Axe, InkMove.Wand, InkMove.Sword };

        Vector4 Colour()
        {
            var body = (Renderer)Read(_actor, "_body");
            var block = new MaterialPropertyBlock();
            body.GetPropertyBlock(block);
            return block.GetVector("_Preparation");
        }

        [Test]
        public void TenSignedPreparationsRespectCurrentHeadingAndNeverReachReleaseEarly()
        {
            for (int k = 0; k < Names.Length; k++)
            {
                Take(Names[k]);
                Assert.IsTrue(((Renderer)Read(_actor, "_body")).sharedMaterial.HasProperty("_Preparation"));
                Assert.AreEqual(4, Rig.mesh.GetVertexAttributeDimension(UnityEngine.Rendering.VertexAttribute.TexCoord0));
                float mark = Rig.info.releaseFrame;
                for (int ordinal = 0; ordinal < 3; ordinal++)
                {
                    float begin = ordinal + .1f;
                    float heading = k * .61f - 3.10f;
                    Cue(begin, Tools[k], .25f, heading);
                    float previous = -1;
                    for (int phase = 0; phase <= 30; phase++)
                    {
                        Draw(begin + phase / 120f, -heading, phase < 15 ? .01f : -.01f);
                        Assert.AreEqual(heading, Property<float>("Heading"), .00001f);
                        Assert.AreEqual(ordinal, Ordinal);
                        Assert.Less(Key, mark);
                        Assert.GreaterOrEqual(Key + .0001f, previous);
                        previous = Key;
                        if (phase >= 22) Assert.Greater(Colour().w, .99f, Names[k]);
                    }
                    Cue(begin + .25f, Tools[k], 0, heading + .41f);
                    Draw(begin + .25f, -heading, -.05f);
                    Assert.AreEqual(mark, Key, .0001f);
                    Assert.AreEqual(heading + .41f, Property<float>("Heading"), .00001f);
                    Assert.AreEqual(Vector4.zero, Colour());
                    Assert.AreEqual((ordinal + 1) % 3, (int)Read(_actor, "_next"));
                }
            }
        }

        [Test]
        public void WashClearsOnCancellationInvalidationReducedMotionAndPooling()
        {
            for (int k = 0; k < Names.Length; k++)
            {
                Take(Names[k]);
                Cue(.1f, Tools[k], .3f);
                Draw(.31f);
                Assert.Greater(Colour().w, .5f);
                Draw(.32f, reduced: true);
                Assert.AreEqual(Vector4.zero, Colour());
                Draw(.33f);
                Assert.Greater(Colour().w, .5f);
                Do(_actor, "Cancel");
                Assert.AreEqual(Vector4.zero, Colour());
                Assert.AreEqual(0, (int)Read(_actor, "_next"));
                Cue(.5f, Tools[k], .3f);
                Draw(.69f);
                Assert.Greater(Colour().w, .5f);
                Draw(.71f, dead: true);
                Assert.AreEqual(Vector4.zero, Colour());
                Take(Names[k]);
                Assert.AreEqual(Vector4.zero, Colour());
                Cue(.1f, Tools[k], .3f);
                Draw(.31f);
                Assert.Greater(Colour().w, .5f);
                Draw(.6f);
                Assert.AreEqual(Vector4.zero, Colour());
                Assert.AreEqual(0, (int)Read(_actor, "_next"));
            }
        }

        [Test]
        public void RegularFieldRigsKeepTheirOriginalVertexStreamAndClock()
        {
            foreach (var id in Enum.GetNames(typeof(MobTypeId)))
            {
                if (Array.IndexOf(Names, id) >= 0) continue;
                Take(id);
                Assert.AreEqual(3, Rig.mesh.GetVertexAttributeDimension(UnityEngine.Rendering.VertexAttribute.TexCoord0));
                Cue(.1f, InkMove.Wand, .25f);
                Draw(.225f);
                float mark = Rig.info.releaseFrame > 0 ? Rig.info.releaseFrame : 14;
                Assert.AreEqual((mark - 1) / 2, Key, .0001f, id);
                Assert.AreEqual(Vector4.zero, Colour(), id);
            }
        }

        [TestCase("AshDrake", InkMove.Wand)]
        [TestCase("GlacialWarden", InkMove.Shield)]
        [TestCase("Archon", InkMove.Sword)]
        public void RepaintingTheSameCueCannotAccumulateJointRotationOrScale(string id, InkMove tool)
        {
            Take(id);
            Cue(.1f, tool, .4f);
            Draw(.3f, 1.4f);
            var joints = Bones;
            var before = Array.ConvertAll(joints, t => (t.localRotation, t.localScale));
            for (int i = 0; i < 15; i++) Draw(.3f, 1.4f);
            for (int i = 0; i < joints.Length; i++)
            {
                Assert.Greater(Mathf.Abs(Quaternion.Dot(before[i].localRotation, joints[i].localRotation)), .99999f, id);
                Assert.Less(Vector3.Distance(before[i].localScale, joints[i].localScale), .00001f, id);
            }
        }
    }
}
