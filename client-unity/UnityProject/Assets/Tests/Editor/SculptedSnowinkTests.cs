using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedSnowinkTests
    {
        static byte[] Coat() => Resources.Load<TextAsset>("Sculpture/RimeStalker").bytes;

        [Test]
        public void TheWhiteCrestIsFramedByABroadWashAndADarkTailTip()
        {
            var bytes = Coat();
            var rig = new FieldRig(bytes);
            try
            {
                using var data = new MemoryStream(bytes, false);
                using var reader = new BinaryReader(data);
                data.Position = 4;
                int start = 8 + reader.ReadInt32(), count = rig.info.vertices;
                data.Position = start;
                var points = new Vector3[count];
                for (int i = 0; i < count; i++)
                    points[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                data.Position += count * 3;
                var joints = reader.ReadBytes(count);
                int white = 0, left = 0, right = 0, tip = 0;
                for (int i = 0; i < count; i++)
                {
                    int r = reader.ReadByte(), g = reader.ReadByte(), b = reader.ReadByte();
                    var p = points[i];
                    string part = rig.info.nodes[joints[i]];
                    bool blue = r < 112 && b > 70 && b > r;
                    if (part == "Long plume tail" && p.z < -.50f && blue) tip++;
                    if (part != "Long feline body") continue;
                    if (p.y >= .14f && Mathf.Abs(p.x) < .08f && r > 180 && g > 180 && b > 180) white++;
                    if (p.y <= 0 || !blue) continue;
                    if (p.x < -.11f) left++;
                    if (p.x > .11f) right++;
                }
                Assert.That(tip, Is.GreaterThan(165));
                Assert.That(white, Is.GreaterThan(90));
                Assert.That(Mathf.Min(left, right), Is.GreaterThan(165));
            }
            finally { Object.DestroyImmediate(rig.mesh); }
        }

        [TestCase("AttackFirst")]
        [TestCase("AttackSecond")]
        [TestCase("AttackThird")]
        public void ThePaintedCatKeepsAllFourFeetAndItsAttackContact(string key)
        {
            var rig = new FieldRig(Coat());
            try
            {
                Assert.That(rig.info.soles, Has.Length.EqualTo(4));
                Assert.That(rig.info.releaseFrame, Is.EqualTo(14));
                Assert.That(rig.Find(key).frames, Is.GreaterThan(rig.info.releaseFrame));
                Assert.That(rig.Find("Idle"), Is.Not.Null);
                Assert.That(rig.Find("Move"), Is.Not.Null);
                Assert.That(rig.Find("Hit"), Is.Not.Null);
                Assert.That(rig.Find("Defeat"), Is.Not.Null);
            }
            finally { Object.DestroyImmediate(rig.mesh); }
        }
    }
}
