using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedEnvironsOracleTests
    {
        [Test]
        public void FracturedCrownsFitOnePublicCellForEveryExposureAndJoint()
        {
            var bytes = Resources.Load<TextAsset>("Relief/Relief").bytes;
            var seen = new HashSet<string>();
            using var file = new MemoryStream(bytes);
            using var r = new BinaryReader(file);
            Assert.AreEqual(0x31474852u, r.ReadUInt32());
            int records = r.ReadInt32();
            for (int k = 0; k < records; ++k)
            {
                int length = r.ReadByte();
                r.ReadByte();
                string name = Encoding.ASCII.GetString(r.ReadBytes(length));
                Vector3 Point() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                var lo = Point();
                var hi = Point();
                int vertices = r.ReadInt32(), indices = r.ReadInt32();
                if (name.StartsWith("Natural/") && name.Contains("/Cap_"))
                {
                    Assert.That(seen.Add(name), name);
                    Assert.That(lo.x, Is.EqualTo(0).Within(.001f), name);
                    Assert.That(lo.z, Is.EqualTo(0).Within(.001f), name);
                    Assert.That(hi.x, Is.EqualTo(1).Within(.001f), name);
                    Assert.That(hi.z, Is.EqualTo(1).Within(.001f), name);
                    Assert.That(hi.y, Is.InRange(1f, 1.08f), name);
                    Assert.Greater(vertices, 12, name);
                    Assert.Greater(indices, 24, name);
                }
                file.Position += 14L * vertices + 2L * indices;
            }
            Assert.AreEqual(bytes.Length, file.Position);
            foreach (var style in new[] { "Basalt", "Glacier", "Ruin", "Sandstone" })
            for (int exposed = 0; exposed < 16; exposed++)
            for (int joints = 0; joints < 16; joints++)
            {
                if ((exposed & joints) != 0) continue;
                for (int variant = 0; variant < 3; variant++)
                {
                    string key = $"Natural/{style}/Cap_{exposed:X}_{joints:X}_{variant}";
                    Assert.That(seen.Contains(key), "No fitted crown for " + key);
                }
            }
        }
    }
}
