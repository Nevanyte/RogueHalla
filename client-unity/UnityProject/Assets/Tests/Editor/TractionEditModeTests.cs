using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class TractionEditModeTests
    {
        [Test]
        public void TravelDoesNotDragTheSupportingSole()
        {
            var bank = Resources.Load<TextAsset>("Sculpture/Penitent");
            Assert.NotNull(bank);
            var rig = new FieldRig(bank.bytes);
            var root = new GameObject("Traction travel");
            try
            {
                var type = typeof(FieldRig).Assembly.GetType("Roguehalla.Client.SculptedActor", true);
                var actor = System.Activator.CreateInstance(type, new object[] { root.transform, "Penitent", null, rig, null, null });
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                var joints = (Transform[])type.GetField("_joints", flags).GetValue(actor);
                var face = (Transform)type.GetField("_face", flags).GetValue(actor);
                var present = type.GetMethod("Present");
                var drift = new System.Collections.Generic.List<float>();
                Transform support = null;
                Vector3 point = default, previous = default;
                for (int frame = 0; frame < 90; frame++)
                {
                    root.transform.position = Vector3.right * (frame * 2.86f / 60);
                    present.Invoke(actor, new object[] { frame / 60f, 0f, null, false, false, false,
                        0, 1f, 1f, Color.white, 0f, 0f, System.Activator.CreateInstance(present.GetParameters()[12].ParameterType) });
                    if (support)
                    {
                        var delta = support.TransformPoint(point) - previous;
                        drift.Add(Vector3.ProjectOnPlane(delta, face.up).magnitude);
                    }
                    float lowest = float.PositiveInfinity;
                    support = null;
                    foreach (var leg in rig.info.soles)
                        foreach (var probe in leg.probes)
                            foreach (var p in probe.points)
                            {
                                var joint = joints[probe.bone];
                                var world = joint.TransformPoint(p);
                                float h = face.InverseTransformPoint(world).y;
                                if (h >= lowest) continue;
                                lowest = h; support = joint; point = p; previous = world;
                            }
                }
                Assert.That(drift.Count, Is.GreaterThan(50));
                drift.Sort();
                float median = drift[drift.Count / 2];
                Assert.That(median, Is.LessThan(.018f), "Supporting sole drift per rendered frame " + median);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(rig.mesh);
            }
        }

        [Test]
        public void ReversingAtTheSameGaitPhaseDoesNotTeleportThePaws()
        {
            var bank = Resources.Load<TextAsset>("Sculpture/AshDrake");
            Assert.NotNull(bank);
            var rig = new FieldRig(bank.bytes);
            var root = new GameObject("Traction test");
            try
            {
                var type = typeof(FieldRig).Assembly.GetType("Roguehalla.Client.SculptedActor", true);
                var actor = System.Activator.CreateInstance(type, new object[] { root.transform, "AshDrake", null, rig, null, null });
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                var velocity = type.GetField("_velocity", flags);
                var phase = type.GetField("_phase", flags);
                var joints = (Transform[])type.GetField("_joints", flags).GetValue(actor);
                var feet = type.GetMethod("Feet", flags);
                var idle = rig.Find("Idle");
                Assert.NotNull(idle);
                phase.SetValue(actor, .13f);
                velocity.SetValue(actor, Vector3.right * 3);
                rig.Sample(idle, 0, joints);
                feet.Invoke(actor, new object[] { 0f, false, false, false });
                var probes = new Transform[rig.info.soles.Length];
                for (int i = 0; i < probes.Length; i++)
                    probes[i] = joints[rig.info.soles[i].joints[rig.info.soles[i].joints.Length - 1]];
                var before = new Vector3[probes.Length];
                for (int i = 0; i < probes.Length; i++) before[i] = probes[i].position;
                velocity.SetValue(actor, Vector3.left * 3);
                rig.Sample(idle, 0, joints);
                feet.Invoke(actor, new object[] { 1f / 60, false, false, false });
                float largest = 0;
                for (int i = 0; i < probes.Length; i++)
                    largest = Mathf.Max(largest, Vector3.Distance(before[i], probes[i].position));
                Assert.That(largest, Is.LessThan(.25f), "A reversal must turn the limbs across frames.");
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(rig.mesh);
            }
        }
    }
}
