using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedBasinOracleTests
    {
        [Test]
        public void TheTwoRockShouldersBetweenTheSouthernFallsPullBackFromTheirGroundContact()
        {
            var bank = Resources.Load<TextAsset>("Relief/Relief");
            Assert.IsNotNull(bank);
            using var stream = new MemoryStream(bank.bytes, false);
            using var reader = new BinaryReader(stream);
            Assert.AreEqual("RHG1", Encoding.ASCII.GetString(reader.ReadBytes(4)));
            int records = reader.ReadInt32();
            for (int r = 0; r < records; r++)
            {
                int n = reader.ReadByte();
                reader.ReadByte();
                string name = Encoding.ASCII.GetString(reader.ReadBytes(n));
                Vector3 Point() => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                Vector3 low = Point(), step = (Point() - low) / 65535;
                int vertices = reader.ReadInt32(), indices = reader.ReadInt32();
                if (name != "Scorch/ThreeTiers")
                {
                    stream.Position += 14 * vertices + 2 * indices;
                    continue;
                }
                int[] baseCount = { 0, 0 }, faceCount = { 0, 0 };
                for (int j = 0; j < vertices; j++)
                {
                    Vector3 v = low + Vector3.Scale(step, new Vector3(reader.ReadUInt16(), reader.ReadUInt16(), reader.ReadUInt16()));
                    stream.Position += 8;
                    float x = Mathf.Abs(v.x);
                    if (x <= 1.8f || x >= 5.9f) continue;
                    int side = v.x < 0 ? 0 : 1;
                    if (v.y <= .12f && v.z >= 10.55f) baseCount[side]++;
                    if (v.y < .9f || v.y > 3f || v.z < 8.5f) continue;
                    faceCount[side]++;
                    Assert.Less(v.z, 10f, "The first elevated course needs a full tile of room for the broken apron.");
                }
                Assert.IsTrue(Array.TrueForAll(baseCount, c => c > 2));
                Assert.IsTrue(Array.TrueForAll(faceCount, c => c > 2));
                return;
            }
            Assert.Fail("The volcano needs a supporting mountain mesh.");
        }
    }
}
