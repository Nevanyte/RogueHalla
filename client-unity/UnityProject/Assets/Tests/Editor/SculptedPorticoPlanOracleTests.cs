using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedPorticoPlanOracleTests
    {
        [Test]
        public void ARevealedPierLeavesNoStepOverTheNearestPlayerCentre()
        {
            using var stream = new MemoryStream(Resources.Load<TextAsset>("Relief/Relief").bytes);
            using var reader = new BinaryReader(stream);
            stream.Position = 4;
            int records = reader.ReadInt32();
            for (int r = 0; r < records; r++)
            {
                int length = reader.ReadByte();
                reader.ReadByte();
                string id = Encoding.ASCII.GetString(reader.ReadBytes(length));
                Vector3 Point() => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                var low = Point();
                var step = (Point() - low) / 65535f;
                int vertices = reader.ReadInt32(), indices = reader.ReadInt32();
                if (id != "Sanctum/Bases")
                {
                    stream.Position += 14L * vertices + 2L * indices;
                    continue;
                }
                float limit = 0;
                for (int i = 0; i < vertices; i++)
                {
                    float x = low.x + step.x * reader.ReadUInt16();
                    float y = low.y + step.y * reader.ReadUInt16();
                    float z = low.z + step.z * reader.ReadUInt16();
                    stream.Position += 8;
                    // Test the four outer approaches at the actual ground pitch.
                    limit = Mathf.Max(limit, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) + .80228f * y - 18.5f);
                }
                Assert.That(limit, Is.LessThan(12f / 32), "A floor contact behind the raised course still reads as solid.");
                Assert.That(limit, Is.GreaterThan(.29f), "Keep a visible stone step.");
                return;
            }
            Assert.Fail("Lost the ground course of the sanctuary.");
        }
    }
}
