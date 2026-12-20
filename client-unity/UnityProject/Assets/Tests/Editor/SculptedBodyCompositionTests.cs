using System;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    // Run only after P79 then P80 are staged. This is a rig invariant probe,
    // not a replacement for testing the actual actor visibility and cue gates.
    public sealed class SculptedBodyCompositionTests
    {
        static Transform Joint(BrushFighter hero, string name) =>
            Array.Find(hero.joints, j => j.name == name);

        [Test]
        public void CarryThenBodyKeepsGripAndFeetRegistered()
        {
            var type = typeof(BrushFighter).Assembly.GetType("Roguehalla.Client.ChampionRig", true);
            var create = type.GetMethod("Create");
            var release = type.GetMethod("Release");
            var shader = Resources.Load<Shader>("Sculpture/Figure");
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);
            try
            {
                foreach (var name in new[] { "Eldra", "Varr", "Moss", "Torven", "Solvi" })
                {
                    var asset = Resources.Load<TextAsset>("Sculpture/" + name);
                    Assert.That(asset, Is.Not.Null, name);
                    var bytes = asset.bytes;
                    Resources.UnloadAsset(asset);
                    object rig = Activator.CreateInstance(type, new object[] { bytes });
                    var root = new GameObject("Body composition probe " + name);
                    try
                    {
                        var hero = (BrushFighter)create.Invoke(rig, new object[] { root.transform, material });
                        var chest = Joint(hero, "Chest");
                        var head = Joint(hero, "Head");
                        var rf = Joint(hero, "Foot.R");
                        var lf = Joint(hero, "Foot.L");
                        Assert.That(chest && head && rf && lf && chest.parent, Is.True);
                        var spine = chest.parent;
                        Assert.That(hero.right.IsChildOf(spine) && hero.left.IsChildOf(spine), Is.True);
                        Assert.That(rf.IsChildOf(spine) || lf.IsChildOf(spine), Is.False);
                        foreach (var tool in new[] { WeaponId.Sword, WeaponId.Bow, WeaponId.Wand,
                            WeaponId.Shield, WeaponId.Axe, WeaponId.Fists })
                        {
                            hero.Show(hero.Find(tool.ToString()), 0);
                            var grip = hero.right.InverseTransformPoint(hero.left.position);
                            var gripRot = Quaternion.Inverse(hero.right.rotation) * hero.left.rotation;
                            var rfoot = rf.position;
                            var lfoot = lf.position;
                            var carry = HeroCarryArt.Sample(hero.identity, tool, .31f, 4, null, -1);
                            Rotate(chest, head, carry, .85f);
                            var motion = new HeroBodyMotion();
                            motion.Step(hero.identity, Vector3.zero, -Mathf.PI / 2, 1f / 60, false);
                            var body = motion.Step(hero.identity, Vector3.forward * 4, -Mathf.PI / 2, 1f / 60, false);
                            Rotate(spine, head, body, .86f);
                            Assert.That(Vector3.Distance(grip, hero.right.InverseTransformPoint(hero.left.position)),
                                Is.LessThan(.0001f), name + "/" + tool);
                            Assert.That(Quaternion.Angle(gripRot, Quaternion.Inverse(hero.right.rotation) * hero.left.rotation),
                                Is.LessThan(.12f), name + "/" + tool);
                            Assert.That(Vector3.Distance(rfoot, rf.position), Is.LessThan(.00001f));
                            Assert.That(Vector3.Distance(lfoot, lf.position), Is.LessThan(.00001f));
                        }
                    }
                    finally { Object.DestroyImmediate(root); release.Invoke(rig, null); }
                }
            }
            finally { Object.DestroyImmediate(material); }
        }

        static void Rotate(Transform joint, Transform head, Vector3 angles, float weight)
        {
            var look = head.rotation;
            var turn = Quaternion.AngleAxis(angles.x, Vector3.up) *
                Quaternion.AngleAxis(angles.y, Vector3.right) * Quaternion.AngleAxis(angles.z, Vector3.forward);
            joint.rotation = turn * joint.rotation;
            head.rotation = Quaternion.Slerp(head.rotation, look, weight);
        }
    }
}
