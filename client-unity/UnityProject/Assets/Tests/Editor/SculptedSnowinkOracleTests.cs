using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedSnowinkOracleTests
    {
        [Test]
        public void TheStalkersCoatHasDeepCobaltSeparatelyFromItsIceFeet()
        {
            var bytes = Resources.Load<TextAsset>("Sculpture/RimeStalker").bytes;
            using var stream = new MemoryStream(bytes, false);
            using var reader = new BinaryReader(stream);
            Assert.That(reader.ReadUInt32(), Is.EqualTo(0x31304852u));
            string json = Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadInt32()));
            var rig = JsonUtility.FromJson<FieldRig.Index>(json);
            Assert.That(rig.id, Is.EqualTo("RimeStalker"));
            stream.Position += 15L * rig.vertices;
            var weights = reader.ReadBytes(rig.vertices);
            int flank = 0, ears = 0, tail = 0, snow = 0;
            for (int i = 0; i < rig.vertices; i++)
            {
                int red = reader.ReadByte(), green = reader.ReadByte(), blue = reader.ReadByte();
                if (red >= 190 && green >= 190 && blue >= 190) snow++;
                if (red > 65 || blue - red < 85 || blue - green < 44) continue;
                switch (rig.nodes[weights[i]])
                {
                    case "Long feline body": flank++; break;
                    case "Feline neck": ears++; break;
                    case "Long plume tail": tail++; break;
                }
            }
            Assert.That(snow, Is.GreaterThan(3000), "Keep the pale snow leopard coat.");
            Assert.That(flank, Is.GreaterThanOrEqualTo(480), "Broken rosettes on the flank.");
            Assert.That(ears, Is.GreaterThanOrEqualTo(160), "Both outer ears.");
            Assert.That(tail, Is.GreaterThanOrEqualTo(245), "Ribbon along the tail.");
        }
    }
}
