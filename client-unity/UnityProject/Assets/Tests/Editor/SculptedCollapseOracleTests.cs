using System;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedCollapseOracleTests
    {
        [Test]
        public void TheAshDrakeFoldsItsNeckBeforeTheEmblemHidesTheBody()
        {
            var bank = Resources.Load<TextAsset>("Sculpture/AshDrake");
            var rig = new FieldRig(bank.bytes);
            var root = new GameObject("Neck fall");
            try
            {
                var clip = rig.Find("Defeat");
                var head = Array.IndexOf(rig.info.nodes, "Head joint");
                Assert.GreaterOrEqual(head, 0);
                var joints = new Transform[rig.info.nodes.Length];
                for (int i = 0; i < joints.Length; i++)
                {
                    joints[i] = new GameObject(rig.info.nodes[i]).transform;
                    joints[i].SetParent(root.transform, false);
                }
                rig.Sample(clip, 0, joints);
                var ready = joints[head].localRotation;
                rig.Sample(clip, .5f, joints);
                Assert.That(Quaternion.Angle(ready, joints[head].localRotation), Is.InRange(12f, 21f),
                    "A separate neck fold should already read halfway through the fall.");
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(rig.mesh);
            }
        }
    }
}
