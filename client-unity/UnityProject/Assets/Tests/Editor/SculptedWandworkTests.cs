using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Exercise the actual rig and public pose clocks without deriving any gameplay result.</summary>
    public sealed class SculptedWandworkTests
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

        static readonly string[] Roster = { "Eldra", "Varr", "Moss", "Torven", "Solvi" };

        [Test]
        public void EveryTakeKeepsThePaintAtTheMovingWristAcrossEightHeadings()
        {
            var library = Library();
            foreach (string name in Roster)
            {
                for (int direction = 0; direction < 8; direction++)
                {
                    Take(name);
                    float aim = direction * Mathf.PI / 4;
                    for (int n = 0; n < 3; n++)
                    {
                        float start = n + .05f;
                        Cue(start, InkMove.Wand, .25f, aim);
                        for (int i = 1; i <= 8; i++)
                        {
                            Draw(start + .025f * i, aim + Mathf.PI, .037f * (i > 4 ? -1 : 1));
                            var pose = Sample(library, true);
                            Assert.IsNotNull(pose, name);
                            var palm = (Vector3)Read(pose, "OtherPalm");
                            float c = Mathf.Cos(aim), s = Mathf.Sin(aim);
                            var origin = ((Transform)Read(_actor, "Root")).position;
                            var projected = new Vector2(c * palm.x + s * palm.y,
                                ArenaView.GroundSquash * (c * palm.y - s * palm.x) + .626f * palm.z);
                            Assert.Less(Vector2.Distance(projected, Hero.left.position - origin), .001f, name);
                            Assert.AreEqual(n, (int)Read(pose, "Index"));
                            Assert.AreEqual(aim, Property<float>("Heading"), .00001f);
                        }
                        Cue(start + .25f, InkMove.Wand, 0, aim - .64f);
                        Draw(start + .25f, aim, -.09f);
                        Assert.IsNull(Read(Sample(library, false), "OtherPalm"));
                        Assert.AreEqual(aim - .64f, Property<float>("Heading"), .00001f);
                    }
                }
            }
        }

        [Test]
        public void CancellationDeathAndHiddenSamplesCannotLeaveAnExtraPalm()
        {
            var library = Library();
            foreach (var name in Roster)
            {
                Take(name);
                Cue(.1f, InkMove.Wand, .35f);
                Draw(.21f);
                Assert.NotNull(Read(Sample(library, true), "OtherPalm"));
                Do(_actor, "Cancel");
                Assert.IsNull(Sample(library, true));
                Assert.AreEqual(0, (int)Read(_actor, "_next"));
                Cue(.3f, InkMove.Wand, .35f);
                Draw(.36f, hidden: true);
                Assert.IsNull(Sample(library, true));
                Draw(.4f, dead: true);
                Assert.IsNull(Sample(library, true));
            }
        }

        [Test]
        public void NoExtraInkUntilTheFirstActualPose()
        {
            var library = Library();
            foreach (var name in Roster)
            {
                Take(name);
                Cue(.1f, InkMove.Wand, .37f);
                Assert.IsNull(Read(Sample(library, true), "OtherPalm"));
                Draw(.19f);
                Assert.IsNotNull(Read(Sample(library, true), "OtherPalm"));
            }
        }
    }
}
