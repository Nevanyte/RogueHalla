using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    // Uses the installed CH01 geometry. This checks the common-ancestor assumption,
    // not gameplay, the visibility gate, or native camera composition.
    public sealed class SculptedCarryRigTests
    {
        static readonly string[] Heroes = { "Eldra", "Varr", "Moss", "Torven", "Solvi" };
        static readonly WeaponId[] Tools =
        {
            WeaponId.Sword, WeaponId.Bow, WeaponId.Wand, WeaponId.Shield, WeaponId.Axe, WeaponId.Fists
        };

        static Transform Joint(BrushFighter hero, string name) =>
            Array.Find(hero.joints, j => j.name == name);

        [Test]
        public void CarryKeepsBothHandSocketsAndFeetRegistered()
        {
            var rigType = typeof(BrushFighter).Assembly.GetType("Roguehalla.Client.ChampionRig", true);
            var create = rigType.GetMethod("Create");
            var release = rigType.GetMethod("Release");
            var shader = Resources.Load<Shader>("Sculpture/Figure");
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);
            try
            {
                foreach (string name in Heroes)
                {
                    var asset = Resources.Load<TextAsset>("Sculpture/" + name);
                    Assert.That(asset, Is.Not.Null, name);
                    var bytes = asset.bytes;
                    Resources.UnloadAsset(asset);
                    object rig = Activator.CreateInstance(rigType, new object[] { bytes });
                    var root = new GameObject("Carry probe " + name);
                    try
                    {
                        var hero = (BrushFighter)create.Invoke(rig, new object[] { root.transform, material });
                        var chest = Joint(hero, "Chest");
                        var head = Joint(hero, "Head");
                        var rightFoot = Joint(hero, "Foot.R");
                        var leftFoot = Joint(hero, "Foot.L");
                        Assert.That(chest && head && rightFoot && leftFoot, Is.True);
                        Assert.That(hero.right.IsChildOf(chest) && hero.left.IsChildOf(chest), Is.True);
                        Assert.That(rightFoot.IsChildOf(chest) || leftFoot.IsChildOf(chest), Is.False);
                        foreach (WeaponId tool in Tools)
                        {
                            hero.Show(hero.Find(tool.ToString()), 0);
                            var relative = hero.right.InverseTransformPoint(hero.left.position);
                            var relativeTurn = Quaternion.Inverse(hero.right.rotation) * hero.left.rotation;
                            var rf = rightFoot.position;
                            var lf = leftFoot.position;
                            var v = HeroCarryArt.Sample(hero.identity, tool, .31f, 4, null, -1);
                            var look = head.rotation;
                            var turn = Quaternion.AngleAxis(v.x, Vector3.up) *
                                Quaternion.AngleAxis(v.y, Vector3.right) * Quaternion.AngleAxis(v.z, Vector3.forward);
                            chest.rotation = turn * chest.rotation;
                            head.rotation = Quaternion.Slerp(head.rotation, look, .85f);
                            Assert.That(Vector3.Distance(relative, hero.right.InverseTransformPoint(hero.left.position)),
                                Is.LessThan(.0001f), name + "/" + tool);
                            Assert.That(Quaternion.Angle(relativeTurn, Quaternion.Inverse(hero.right.rotation) * hero.left.rotation),
                                Is.LessThan(.12f), name + "/" + tool);
                            Assert.That(Vector3.Distance(rf, rightFoot.position), Is.LessThan(.00001f));
                            Assert.That(Vector3.Distance(lf, leftFoot.position), Is.LessThan(.00001f));
                        }
                    }
                    finally
                    {
                        Object.DestroyImmediate(root);
                        release.Invoke(rig, null);
                    }
                }
            }
            finally { Object.DestroyImmediate(material); }
        }
    }
}
