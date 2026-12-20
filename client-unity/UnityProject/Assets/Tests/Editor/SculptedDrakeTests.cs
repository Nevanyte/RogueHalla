using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedDrakeTests
    {
        [TestCase("AshDrake", "Claw", 4)]
        public void TheMatchedBodyReceivesFourClaws(string id, string kind, int count)
        {
            var source = typeof(BrushFighter).Assembly.GetType("Roguehalla.Client.PawProfiles");
            Assert.IsNotNull(source, "The public creature has no fitted sole profile.");
            var method = source.GetMethod("Get", BindingFlags.Static | BindingFlags.NonPublic);
            var profile = method.Invoke(null, new object[] { id });
            Assert.IsNotNull(profile);
            var t = profile.GetType();
            const BindingFlags members = BindingFlags.NonPublic | BindingFlags.Instance;
            Assert.AreEqual(kind, t.GetField("shape", members).GetValue(profile).ToString());
            Assert.AreEqual(count, ((Array)t.GetField("limbs", members).GetValue(profile)).Length);
        }

        [TestCase("Idle")]
        [TestCase("Move")]
        [TestCase("Hit")]
        [TestCase("AttackFirst")]
        [TestCase("AttackSecond")]
        [TestCase("AttackThird")]
        public void EachPoseCanBeClearedWithoutShiftingTheBody(string key)
        {
            var rig = new FieldRig(Resources.Load<TextAsset>("Sculpture/AshDrake").bytes);
            var root = new GameObject("Test plane");
            try
            {
                var joints = new Transform[rig.info.nodes.Length];
                for (int i = 0; i < joints.Length; i++)
                {
                    joints[i] = new GameObject(rig.info.nodes[i]).transform;
                    int parent = rig.info.parents[i];
                    joints[i].SetParent(parent < 0 ? root.transform : joints[parent], false);
                }
                var clip = rig.Find(key);
                Assert.AreEqual(4, rig.info.soles.Length);
                var nearest = new float[4];
                for (int i = 0; i < 4; i++) nearest[i] = float.PositiveInfinity;
                for (int f = 0; f < clip.frames; f++)
                {
                    rig.Sample(clip, f / 30f, joints);
                    for (int leg = 0; leg < 4; leg++)
                    {
                        var sole = rig.info.soles[leg];
                        Assert.AreEqual(1, sole.joints.Length);
                        Assert.Greater(sole.probes.Length, 0);
                        float low = float.PositiveInfinity;
                        foreach (var probe in sole.probes)
                        {
                            Assert.AreEqual(sole.joints[0], probe.bone);
                            foreach (var q in probe.points)
                                low = Mathf.Min(low, joints[probe.bone].TransformPoint(q).y);
                        }
                        Assert.That(low, Is.InRange(-.1185f, .8f));
                        nearest[leg] = Mathf.Min(nearest[leg], low);
                    }
                }
                if (key == "Move")
                    foreach (var y in nearest) Assert.LessOrEqual(y, .015f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(rig.mesh);
            }
        }
    }
}
