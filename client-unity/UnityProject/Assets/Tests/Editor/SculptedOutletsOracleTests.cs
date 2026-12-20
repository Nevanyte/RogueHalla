using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedOutletsOracleTests
    {
        [TestCase("Scorch/Caldera", 10.8f)]
        [TestCase("Scorch/Light", 11.05f)]
        public void EachHotOutletReachesTheReceivingFloor(string target, float finish)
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
                if (name != target)
                {
                    stream.Position += 14 * vertices + 2 * indices;
                    continue;
                }
                int[] tips = { 0, 0, 0 };
                for (int i = 0; i < vertices; i++)
                {
                    Vector3 v = low + Vector3.Scale(step, new Vector3(reader.ReadUInt16(), reader.ReadUInt16(), reader.ReadUInt16()));
                    stream.Position += 7;
                    byte material = reader.ReadByte();
                    if (material <= 248 || v.z < finish) continue;
                    int side = v.x < -3 ? 0 : v.x > 3 ? 2 : 1;
                    tips[side]++;
                    Assert.That(v.y, Is.InRange(-.002f, .031f),
                        "The glow and the rock lip need to come down to the same floor.");
                    if (side == 1) Assert.LessOrEqual(Mathf.Abs(v.x), .91f);
                    else Assert.That(Mathf.Abs(v.x), Is.InRange(7f, 8f),
                        "The side spills turn toward their first river tile.");
                }
                Assert.IsTrue(Array.TrueForAll(tips, c => c >= 3));
                return;
            }
            Assert.Fail("Missing " + target);
        }
    }
}
