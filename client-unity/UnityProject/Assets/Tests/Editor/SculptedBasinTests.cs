using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedBasinTests
    {
        // The first part is the approved field bank. Check only the new fractured
        // stones, which are folded into this existing draw rather than scattered.
        const int OriginalBasalt = 24528;
        const int OriginalTriangles = 8232;

        [Test]
        public void AddedBasaltLeavesThreeOpenMouthsAndOnlyFlatChipsOnThePath()
        {
            var bank = Resources.Load<TextAsset>("Relief/Relief");
            using var stream = new MemoryStream(bank.bytes, false);
            using var reader = new BinaryReader(stream);
            stream.Position = 4;
            int count = reader.ReadInt32();
            for (int r = 0; r < count; r++)
            {
                int len = reader.ReadByte();
                reader.ReadByte();
                string name = Encoding.ASCII.GetString(reader.ReadBytes(len));
                Vector3 Point() => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                Vector3 low = Point(), step = (Point() - low) / 65535;
                int vertices = reader.ReadInt32(), indices = reader.ReadInt32();
                if (name != "Scorch/Basalt")
                {
                    stream.Position += 14 * vertices + 2 * indices;
                    continue;
                }
                int added = vertices - OriginalBasalt;
                Assert.That(added, Is.InRange(300, 5999));
                Assert.AreEqual(added, indices - OriginalTriangles * 3);
                Assert.Less(vertices, 65535);
                stream.Position += 14 * OriginalBasalt;
                var regions = new int[4];
                int chips = 0;
                for (int j = 0; j < added; j++)
                {
                    Vector3 v = low + Vector3.Scale(step, new Vector3(reader.ReadUInt16(), reader.ReadUInt16(), reader.ReadUInt16()));
                    stream.Position += 7;
                    Assert.Zero(reader.ReadByte(), "No molten material on the collar");
                    var d = Mathf.Abs(v.x);
                    Assert.True(d > 1 && d < 6 || d > 8 && d < 11.05f);
                    regions[(v.x < 0 ? 0 : 2) + (d > 8 ? 1 : 0)]++;
                    float boundary = d < 9 ? 11 : d < 10 ? 10 : d < 11 ? 9 : 8;
                    if (v.z > boundary)
                    {
                        chips++;
                        Assert.Less(v.y, .1f);
                    }
                }
                Assert.IsTrue(Array.TrueForAll(regions, n => n > 100));
                Assert.Greater(chips, 15);
                return;
            }
            Assert.Fail("Missing basalt");
        }
    }
}
