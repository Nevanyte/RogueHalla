using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Measure the same supporting point through a direction change at a 400 pixel camera height.</summary>
    public sealed class SoleTurnOracleTests
    {
        const BindingFlags Inside = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const float ReferencePixels = 400f / 18;

        [TestCase("PoxBehemoth", WeaponId.Axe)]
        [TestCase("Archon", WeaponId.Sword)]
        public void TheReleaseKeyKeepsItsBraceAfterATurn(string name, WeaponId weapon)
        {
            var rig = new FieldRig(Resources.Load<TextAsset>("Sculpture/" + name).bytes);
            var type = typeof(FieldRig).Assembly.GetType("Roguehalla.Client.SculptedActor", true);
            Vector3[] Strike(bool turn)
            {
                var root = new GameObject("Released strike");
                try
                {
                    var actor = Activator.CreateInstance(type, new object[] { root.transform, name, null, rig, null, null });
                    var joints = (Transform[])type.GetField("_joints", Inside).GetValue(actor);
                    var present = type.GetMethod("Present");
                    var hands = Activator.CreateInstance(present.GetParameters()[12].ParameterType);
                    for (int frame = 0; frame <= 25; frame++)
                    {
                        float time = 20 + frame / 30f;
                        root.transform.position = Vector3.right * (frame * 3.2f / 30);
                        if (frame == 25)
                            type.GetMethod("Cue").Invoke(actor, new object[] {
                                MoveBook.Weapon((byte)weapon), .28f, 0f, time, false });
                        float look = turn && frame == 24 ? 1.38f : .28f;
                        present.Invoke(actor, new object[] { time, look, weapon, false, false, false,
                            0, 1f, 1f, Color.white, 0f, -1f, hands });
                    }
                    Assert.AreEqual("AttackFirst", type.GetProperty("Pose", Inside).GetValue(actor));
                    return Array.ConvertAll(joints, joint => joint.position);
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }
            var straight = Strike(false);
            var turned = Strike(true);
            for (int i = 0; i < straight.Length; i++)
                Assert.Less(Vector3.Distance(straight[i], turned[i]), .0001f, name + " joint " + i);
        }

        [TestCase("PoxBehemoth", 30, 6.5f)]
        [TestCase("PoxBehemoth", 60, 6.5f)]
        [TestCase("Archon", 30, 4.3f)]
        public void ATurnLeavesTheSupportingSoleCloseToItsLastPrint(string name, int rate, float limit)
        {
            var rig = new FieldRig(Resources.Load<TextAsset>("Sculpture/" + name).bytes);
            var root = new GameObject("Turning on a planted foot");
            try
            {
                var type = typeof(FieldRig).Assembly.GetType("Roguehalla.Client.SculptedActor", true);
                var actor = Activator.CreateInstance(type, new object[] { root.transform, name, null, rig, null, null });
                var joints = (Transform[])type.GetField("_joints", Inside).GetValue(actor);
                var face = (Transform)type.GetField("_face", Inside).GetValue(actor);
                var present = type.GetMethod("Present");
                var cue = type.GetMethod("Cue");
                var hands = Activator.CreateInstance(present.GetParameters()[12].ParameterType);
                bool attack = name == "PoxBehemoth";
                var weapon = attack ? WeaponId.Axe : WeaponId.Sword;
                const float aim = .28f;
                var lateral = new Vector2(-Mathf.Sin(aim), Mathf.Cos(aim)) * 4.25f;
                Vector2 position = Vector2.zero;
                Transform pad = null;
                Vector3 point = default, before = default;
                float peak = 0;
                int measurements = 0;
                for (int tick = attack ? -34 : 0; tick <= (attack ? 42 : 88); tick += 60 / rate)
                {
                    float time = 10 + tick / 60f;
                    float look = .24f;
                    if (attack)
                    {
                        position += (tick <= 4 ? lateral : -lateral) / rate;
                        if (tick == -16 || tick == 0)
                            cue.Invoke(actor, new object[] { InkMove.Axe, aim, tick == 0 ? 0 : 8f / 30, time, false });
                        look = aim + (tick < 0 ? 0 : .84f * Mathf.Sin((tick * .5f + 1) * .215f));
                    }
                    else if (tick >= 16)
                    {
                        position += (tick < 54 ? new Vector2(2.3f, 0) : new Vector2(0, -4.25f)) / rate;
                    }
                    var centre = new Vector3(position.x, -position.y * ArenaView.GroundSquash, 0);
                    root.transform.position = centre;
                    present.Invoke(actor, new object[] { time, look, weapon, false, false, false,
                        0, 1f, 1f, Color.white, 0f, -1f, hands });
                    Assert.That(root.transform.position, Is.EqualTo(centre));
                    if (attack && tick == 0)
                    {
                        Assert.AreEqual("AttackFirst", type.GetProperty("Pose", Inside).GetValue(actor));
                        Assert.AreEqual(aim, (float)type.GetProperty("Heading", Inside).GetValue(actor), .0001f);
                    }
                    if (pad != null && (attack || tick >= 18))
                    {
                        var tangent = Vector3.ProjectOnPlane(pad.TransformPoint(point) - before, face.up);
                        peak = Mathf.Max(peak, new Vector2(tangent.x, tangent.y).magnitude * ReferencePixels);
                        measurements++;
                    }
                    // Track the lowest sampled material point, even when a different pad takes the load.
                    float low = float.PositiveInfinity;
                    foreach (var leg in rig.info.soles)
                        foreach (var probe in leg.probes)
                            foreach (var p in probe.points)
                            {
                                var world = joints[probe.bone].TransformPoint(p);
                                float height = face.InverseTransformPoint(world).y;
                                if (height >= low) continue;
                                low = height;
                                before = world;
                                point = p;
                                pad = joints[probe.bone];
                            }
                    Assert.That(low, Is.InRange(-.001f, .17f));
                }
                Assert.Greater(measurements, 30);
                Assert.That(peak, Is.GreaterThan(.5f).And.LessThan(limit));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
