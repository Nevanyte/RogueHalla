using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedPinionsOracleTests
    {
        static MethodInfo Method(string name)
        {
            var type = typeof(FieldRig).Assembly.GetType("Roguehalla.Client.SculptedPinions");
            Assert.IsNotNull(type, "P-SCULPTED-PINIONS-1 helper is absent.");
            var method = type.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method);
            return method;
        }

        [Test]
        public void FollowThroughRequiresConfirmationAndReturnsToOriginalPose()
        {
            var angle = Method("AngleAt");
            float At(float age, bool confirmed, bool reduced) =>
                (float)angle.Invoke(null, new object[] { 14f / 30f + age, 14f / 30f, confirmed, reduced });
            Assert.AreEqual(0f, At(0, true, false));
            Assert.AreEqual(0f, At(.07f, false, false));
            Assert.AreEqual(0f, At(.07f, true, true));
            Assert.That(At(.07f, true, false), Is.EqualTo(-42f).Within(.001f));
            Assert.AreEqual(0f, At(.25f, true, false));
            Assert.AreEqual(0f, At(-.01f, true, false));
        }

        [Test]
        public void PosedWingWitnessesAdvanceWithoutMovingHinges()
        {
            var apply = Method("Apply");
            var angle = Method("AngleAt");
            var asset = Resources.Load<TextAsset>("Sculpture/Archon");
            Assert.IsNotNull(asset);
            var rig = new FieldRig(asset.bytes);
            Assert.AreEqual(13, rig.info.nodes.Length);
            var vertices = new Vector3[rig.info.vertices];
            var weights = new byte[vertices.Length];
            using (var reader = new BinaryReader(new MemoryStream(asset.bytes, false)))
            {
                reader.ReadUInt32();
                int header = reader.ReadInt32();
                reader.ReadBytes(header);
                for (int i = 0; i < vertices.Length; i++)
                    vertices[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                reader.BaseStream.Seek(vertices.Length * 3L, SeekOrigin.Current); // packed normals
                reader.Read(weights, 0, weights.Length);
            }

            var root = new GameObject("Pinion witness");
            try
            {
                var face = root.transform;
                rig.Create(face, null, out var joints);
                foreach (string key in new[] { "AttackFirst", "AttackSecond", "AttackThird" })
                foreach (float yaw in new[] { 0f, 90f, 225f })
                {
                    face.rotation = Quaternion.Euler(0, yaw, 0);
                    var clip = rig.Find(key);
                    Assert.IsNotNull(clip);
                    float release = rig.info.releaseFrame / 30f;
                    float time = release + .07f;
                    rig.Sample(clip, time, joints);
                    var pivot = new Vector3[6];
                    var mean = new Vector3[6];
                    var count = new int[6];
                    for (int w = 0; w < 6; w++) pivot[w] = joints[w + 7].position;
                    // Sample real bone-weighted source vertices in the same bind space as FieldRig.
                    for (int v = 0; v < vertices.Length; v += 31)
                    {
                        int w = weights[v] - 7;
                        if ((uint)w >= 6) continue;
                        mean[w] -= joints[w + 7].TransformPoint(vertices[v]);
                        count[w]++;
                    }
                    float turn = (float)angle.Invoke(null, new object[] { time, release, true, false });
                    apply.Invoke(null, new object[] { rig, joints, face, turn });
                    for (int v = 0; v < vertices.Length; v += 31)
                    {
                        int w = weights[v] - 7;
                        if ((uint)w >= 6) continue;
                        mean[w] += joints[w + 7].TransformPoint(vertices[v]);
                    }
                    for (int w = 0; w < 6; w++)
                    {
                        Assert.Greater(count[w], 0);
                        Assert.Less(Vector3.Distance(pivot[w], joints[w + 7].position), .0001f);
                        float forward = Vector3.Dot(mean[w] / count[w], face.forward);
                        TestContext.WriteLine($"{key} yaw={yaw} wing={w} pivot={pivot[w]} meanForward={forward:F4}m");
                        Assert.Greater(forward, .015f, "Wing should sweep toward the cut.");
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
