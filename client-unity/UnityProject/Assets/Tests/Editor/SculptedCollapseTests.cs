using System;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Sample the shipping pose reader, including interpolation and the reduced-motion hold.</summary>
    public sealed class SculptedCollapseTests
    {
        [TestCase("Wyrmling", "Mass pivot", 45, 55)]
        [TestCase("AshDrake", "Head joint", 20, 29)]
        [TestCase("GlacialWarden", "Armoured core", 85, 98)]
        [TestCase("AvalancheTroll", "Hunched troll mass", 64, 77)]
        [TestCase("BloodSaint", "Slender saint", 63, 71)]
        [TestCase("Archon", "Swordsman mass", 53, 65)]
        [TestCase("RatOgre", "Hunched mass", 56, 69)]
        [TestCase("PoxBehemoth", "Low marsh mass", 51, 61)]
        [TestCase("Gaoler", "Iron torso", 85, 100)]
        [TestCase("Executioner", "Torso pivot", 69, 84)]
        public void TheFallTurnsAboutTheIntendedJointWithoutMovingTheOrigin(string key, string focus, int low, int high)
        {
            var rig = new FieldRig(Resources.Load<TextAsset>("Sculpture/" + key).bytes);
            var root = new GameObject("Boss fall");
            try
            {
                var clip = rig.Find("Defeat");
                Assert.That(clip.frames, Is.EqualTo(31));
                Assert.That(clip.duration, Is.EqualTo(1f).Within(.0001));
                var centre = Array.IndexOf(rig.info.nodes, focus);
                Assert.That(centre, Is.GreaterThan(0));
                var joints = new Transform[rig.info.nodes.Length];
                for (int i = 0; i < joints.Length; i++)
                {
                    int parent = rig.info.parents[i];
                    joints[i] = new GameObject(rig.info.nodes[i]).transform;
                    joints[i].SetParent(parent < 0 ? root.transform : joints[parent], false);
                }
                rig.Sample(clip, 0, joints);
                var origin = joints[0].localPosition;
                var pose = joints[centre].localRotation;
                var last = pose;
                for (int frame = 0; frame <= 120; frame++)
                {
                    rig.Sample(clip, frame / 120f, joints);
                    Assert.That(Vector3.Distance(origin, joints[0].localPosition), Is.LessThan(.0001f));
                    var angle = joints[centre].localRotation;
                    Assert.That(Quaternion.Angle(last, angle), Is.LessThan(5f), "Adjacent samples");
                    if (frame == 80)
                    {
                        Assert.That(Quaternion.Angle(pose, angle), Is.InRange((float)low, (float)high));
                        if (key == "Archon")
                        {
                            var node = joints[centre];
                            var y = node.localPosition.y;
                            rig.Sample(clip, 0, joints);
                            Assert.That(y - node.localPosition.y, Is.InRange(-.245f, -.218f));
                        }
                    }
                    last = angle;
                }
                var finalPoint = joints[centre].position;
                rig.Sample(clip, 30, joints);
                Assert.That(Quaternion.Angle(last, joints[centre].localRotation), Is.LessThan(.1f));
                Assert.That(Vector3.Distance(finalPoint, joints[centre].position), Is.LessThan(.0001f));
                rig.Sample(clip, 0, joints);
                Assert.That(Quaternion.Angle(pose, joints[centre].localRotation), Is.LessThan(.1f));
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(rig.mesh);
            }
        }
    }
}
