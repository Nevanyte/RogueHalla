using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedLandmarkOracleTests
    {
        // Read the actual position stream even when the headless device cannot create materials.
        // Only pier, base and shrine stone counts. Neither the dome nor light is a barrier.
        [Test]
        public void NorthShrineWallHasStoneAtBodyHeightAcrossItsFiveMiddleCells()
        {
            var bytes = Resources.Load<TextAsset>("Relief/Relief").bytes;
            var count = new int[5];
            using var file = new MemoryStream(bytes);
            using var r = new BinaryReader(file);
            Assert.AreEqual(0x31474852u, r.ReadUInt32());
            int records = r.ReadInt32();
            for (int k = 0; k < records; ++k)
            {
                int length = r.ReadByte();
                r.ReadByte();
                var name = Encoding.ASCII.GetString(r.ReadBytes(length));
                Vector3 Point() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                var lo = Point();
                var scale = (Point() - lo) / 65535f;
                int vertices = r.ReadInt32(), indices = r.ReadInt32();
                long next = file.Position + 14L * vertices + 2L * indices;
                if (name.StartsWith("Sanctum/Pier_") || name.StartsWith("Sanctum/Bases") ||
                    name.StartsWith("Sanctum/Shrine"))
                {
                    for (int i = 0; i < vertices; ++i)
                    {
                        float x = lo.x + scale.x * r.ReadUInt16();
                        float y = lo.y + scale.y * r.ReadUInt16();
                        float z = lo.z + scale.z * r.ReadUInt16();
                        file.Position += 8;
                        // A 37 by 37 site, centred at zero. Row 1, columns 16 to 20.
                        if (y < .35f || y > 1.75f || Mathf.Abs(z + 17f) >= .5f) continue;
                        int slot = Mathf.FloorToInt(x + 2.5f);
                        if (slot >= 0 && slot < count.Length) count[slot]++;
                    }
                }
                file.Position = next;
            }
            Assert.AreEqual(bytes.Length, file.Position);
            for (int n = 0; n < count.Length; n++)
                Assert.GreaterOrEqual(count[n], 3, $"No visible barrier at [{16 + n}, 1]");
        }
    }
}
