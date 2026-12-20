using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedBraceTests
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const uint Id = 11;
        const float North = -.5f * Mathf.PI;
        GameObject _root;
        SpriteActorPresenter _actors;
        Func<float> _old;
        float _now;
        static object Field(object obj, string key) => obj.GetType().GetField(key, F).GetValue(obj);
        object Figure => Field(((IDictionary)Field(_actors, "_active"))[Id], "Figure");
        BrushFighter Hero => (BrushFighter)Field(Figure, "_hero");
        T Property<T>(string key) => (T)Figure.GetType().GetProperty(key, F).GetValue(Figure);

        [SetUp]
        public void Begin()
        {
            _now = 10;
            _root = new GameObject("Shield motion");
            _old = SpriteActorPresenter.FadeClock;
            SpriteActorPresenter.FadeClock = () => _now;
            _actors = new SpriteActorPresenter(_root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            _actors.EnableSculpture();
        }

        [TearDown]
        public void End()
        {
            _actors.DisposeSculpture();
            SpriteActorPresenter.FadeClock = _old;
            Object.DestroyImmediate(_root);
        }

        void Cue(float angle, float prep = 0)
        {
            _actors.GetType().GetMethod("SculptureCue", F).Invoke(_actors,
                new object[] { Id, InkMove.Shield, angle, prep, false });
        }

        void Show(int role, float x, float y, float facing, WeaponId weapon = WeaponId.Shield)
        {
            _actors.Begin();
            _actors.Present(Id, x, y, facing, 74, (FactionId)role, ActorStatus.Alive, weapon,
                ActorKind.Player, null, 0, 0, true);
            _actors.End();
        }

        [Test]
        public void ConfirmedStrikesKeepTheirClocksAndFootingWithSidewaysTravel()
        {
            int altered = 0;
            for (int role = 0; role < 5; role++)
            {
                _now += 2;
                Show(role, 412, 448, 1);
                var h = Hero;
                for (int i = 0; i < 3; ++i)
                {
                    string name = i == 0 ? "Shield" : i == 1 ? "ShieldSecond" : "ShieldThird";
                    var clip = h.Find(name);
                    Assert.AreEqual(8, clip.mark);
                    float x = 412 + 9 * i, y = 448 - 2 * i;
                    _now += .7f;
                    Cue(North, .25f);
                    _now += .23f;
                    Show(role, x + 5, y, 2.2f);
                    Assert.AreEqual(name, Property<string>("Pose"));
                    Assert.Less((float)Field(Figure, "_paintFrame"), 8);
                    _now += .02f;
                    Cue(North);
                    Show(role, x + 8, y - 1, .7f);
                    Assert.AreEqual(name, Property<string>("Pose"));
                    Assert.AreEqual(8, (float)Field(Figure, "_paintFrame"), .0001f);
                    Assert.AreEqual(North, Property<float>("Heading"), .0001f);
                    var origin = (Transform)Field(Figure, "Root");
                    Assert.Less(Vector3.Distance(origin.position, ArenaView.WorldPoint(x + 8, y - 1)), .001f);
                    // The independent gait rotates the pelvis. Compare in the shoulder's parent frame.
                    var baseJoint = Array.Find(h.joints, t => t.name == "Arm.L").parent;
                    var hand = baseJoint.InverseTransformPoint(h.left.position);
                    h.Show(clip, clip.Release);
                    float separation = Vector3.Distance(baseJoint.InverseTransformPoint(h.left.position), hand);
                    if (role == 4 && i == 2) Assert.Less(separation, .0001f);
                    else
                    {
                        Assert.Greater(separation, .05f, name + " role " + role);
                        ++altered;
                    }
                }
            }
            Assert.AreEqual(14, altered);
        }

        [Test]
        public void WrappedNorthAndConeEdgeBlendOnlyTheThreeLeftArmJoints()
        {
            Show(0, 329, 160, 0);
            var h = Hero;
            var clip = h.Find("Shield");
            h.Show(clip, clip.Release);
            var turns = Array.ConvertAll(h.joints, t => t.localRotation);
            var positions = Array.ConvertAll(h.joints, t => t.localPosition);
            var forearm = Array.FindIndex(h.joints, t => t.name == "Forearm.L");
            var initial = turns[forearm];
            Cue(North);
            Show(0, 329, 160, 1.12f);
            var brace = Field(Figure, "_brace");
            var select = brace.GetType().GetMethod("Select", F);
            var apply = brace.GetType().GetMethod("Apply", F);
            Quaternion Sample(float degrees)
            {
                h.Show(clip, clip.Release);
                select.Invoke(brace, new object[] { clip, 0, North + degrees * Mathf.Deg2Rad });
                apply.Invoke(brace, new object[] { 8f });
                for (int j = 0; j < h.joints.Length; ++j)
                {
                    var t = h.joints[j];
                    Assert.Less(Vector3.Distance(positions[j], t.localPosition), .00001f);
                    if (t.name != "Arm.L" && t.name != "Forearm.L" && t.name != "Hand.L")
                        Assert.Less(Quaternion.Angle(turns[j], t.localRotation), .08f);
                }
                return h.joints[forearm].localRotation;
            }
            var north = Sample(0);
            Assert.Less(Quaternion.Angle(north, Sample(360)), .08f);
            Assert.Less(Quaternion.Angle(north, Sample(-360)), .08f);
            var half = Quaternion.Slerp(initial, north, .5f);
            Assert.Less(Quaternion.Angle(half, Sample(15)), .08f);
            Assert.Less(Quaternion.Angle(half, Sample(-15)), .08f);
            Assert.Less(Quaternion.Angle(Sample(29.99f), Sample(30.01f)), .08f);
            foreach (float edge in new[] { 30f, 45f, 90f, 180f, -30f, -90f })
                Assert.Less(Quaternion.Angle(initial, Sample(edge)), .08f);
        }

        [Test]
        public void NorthTrailFollowsTheLeftGripThroughPreparationAndRecovery()
        {
            Show(3, 133, 290, 0);
            _now += .65f;
            Cue(North);
            Show(3, 133, 290, 0);
            var traceType = _actors.GetType().GetField("_traces", F).FieldType;
            var traces = Activator.CreateInstance(traceType, true);
            var path = traces.GetType().GetMethod("Find", F)
                .Invoke(traces, new object[] { "Torven", "Shield" });
            var brace = Field(Figure, "_brace");
            var history = (Vector3[])brace.GetType().GetMethod("History", F)
                .Invoke(brace, new[] { path });
            Assert.IsNotNull(history);
            Assert.AreEqual(19, history.Length);
            var h = Hero;
            var clip = h.Find("Shield");
            var socket = path.GetType().GetMethod("Socket", F);
            var apply = brace.GetType().GetMethod("Apply", F);
            for (int i = 0; i < history.Length; ++i)
            {
                h.Show(clip, i / 30f);
                apply.Invoke(brace, new object[] { (float)i });
                var actual = (Vector3)socket.Invoke(path, new object[] { h.transform, h.left });
                Assert.Less(Vector3.Distance(history[i], actual), .0001f, "key " + i);
            }
        }

        [Test]
        public void CancellationClearsTheStrikeAndAnEquipmentSwapDoesNotInheritTheBrace()
        {
            Show(0, 311, 472, 0);
            _now += 1;
            Cue(North, .33f);
            _now += .21f;
            Show(0, 315, 472, 2.1f);
            Assert.AreEqual("Shield", Property<string>("Pose"));
            _actors.ConfirmedCue(Id, FxKind.Cancel);
            _now += .05f;
            Show(0, 319, 472, .37f, WeaponId.Sword);
            Assert.AreNotEqual("Shield", Property<string>("Pose"));
            Assert.AreEqual(.37f, Property<float>("Heading"), .0001f);
            Assert.IsNull(Field(Figure, "_arm"));
        }
    }
}
