using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class PlantLifecycleTractionEditModeTests
    {
        [Test]
        public void ReducedMotionAndPooledReuseClearTheStride()
        {
            var bank = Resources.Load<TextAsset>("Sculpture/Penitent");
            Assert.NotNull(bank);
            var rig = new FieldRig(bank.bytes);
            var root = new GameObject("Plant lifecycle");
            try
            {
                var type = typeof(FieldRig).Assembly.GetType("Roguehalla.Client.SculptedActor", true);
                var actor = System.Activator.CreateInstance(type, new object[] { root.transform, "Penitent", null, rig, null, null });
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                var joints = (Transform[])type.GetField("_joints", flags).GetValue(actor);
                var present = type.GetMethod("Present");
                var hands = System.Activator.CreateInstance(present.GetParameters()[12].ParameterType);
                void Show(float t, bool reduced, float opacity)
                {
                    present.Invoke(actor, new object[] { t, 0f, null, false, false, reduced,
                        0, 1f, opacity, Color.white, 0f, 0f, hands });
                }
                root.transform.position = Vector3.zero;
                Show(0, false, 1);
                root.transform.position = Vector3.right * .048f;
                Show(.016f, false, 1);
                root.transform.position = Vector3.right * .148f;
                Show(.051f, false, 1);
                root.transform.position = Vector3.right * .24f;
                Show(.083f, false, 1);
                Show(.10f, false, 0);
                root.transform.position = Vector3.right * 20;
                Show(.12f, true, 1);
                var pose = new Quaternion[joints.Length];
                var points = new Vector3[joints.Length];
                for (int i = 0; i < joints.Length; i++)
                {
                    pose[i] = joints[i].localRotation;
                    points[i] = joints[i].localPosition;
                }
                rig.Sample(rig.Find("Idle"), 0, joints);
                for (int i = 0; i < joints.Length; i++)
                {
                    Assert.That(Quaternion.Angle(pose[i], joints[i].localRotation), Is.LessThan(.05f));
                    Assert.That(Vector3.Distance(points[i], joints[i].localPosition), Is.LessThan(.0001f));
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(rig.mesh);
            }
        }
    }
}
