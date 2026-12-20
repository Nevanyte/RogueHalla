using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedFittingsOracleTests
    {
        static Dictionary<string, Bounds> Read()
        {
            var bytes = Resources.Load<TextAsset>("Relief/Relief").bytes;
            var result = new Dictionary<string, Bounds>();
            using var file = new MemoryStream(bytes);
            using var reader = new BinaryReader(file);
            Assert.AreEqual(0x31474852u, reader.ReadUInt32());
            int count = reader.ReadInt32();
            Vector3 Point() => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            for (int i = 0; i < count; ++i)
            {
                int len = reader.ReadByte();
                reader.ReadByte();
                var key = Encoding.ASCII.GetString(reader.ReadBytes(len));
                var bounds = new Bounds();
                bounds.SetMinMax(Point(), Point());
                int vertices = reader.ReadInt32(), indices = reader.ReadInt32();
                if (key.StartsWith("Gap/") || key.StartsWith("Prop/"))
                {
                    Assert.That(vertices, Is.GreaterThanOrEqualTo(3), key);
                    Assert.That(indices, Is.GreaterThanOrEqualTo(3), key);
                    result.Add(key, bounds);
                }
                file.Position += 14L * vertices + 2L * indices;
            }
            Assert.AreEqual(bytes.Length, file.Position);
            return result;
        }

        [TestCase("HolyAcacia", "holy.palm")]
        [TestCase("FireCopperRock", "fire.basalt.ledge")]
        [TestCase("SentencedCandelabrum", "sent.lantern")]
        public void ExistingPropEnvelopeContainsRegionalAlternative(string name, string parent)
        {
            var art = Read();
            Assert.That(art.TryGetValue("Gap/" + name, out var child), name);
            var original = art["Prop/" + parent];
            original.Expand(.0002f);
            Assert.That(original.Contains(child.min) && original.Contains(child.max), name);
        }

        [TestCase("ColiseumFightScars")]
        [TestCase("ColiseumRakeMarks")]
        public void SandPigmentStaysCloseToTheGroundAndInsideTheSameCell(string name)
        {
            Assert.That(Read().TryGetValue("Gap/" + name, out var paint), name);
            Assert.That(paint.min.y, Is.GreaterThanOrEqualTo(0));
            Assert.That(paint.max.y, Is.LessThan(.025f));
            Assert.That(paint.min.x, Is.GreaterThan(-.48f));
            Assert.That(paint.min.z, Is.GreaterThan(-.48f));
            Assert.That(paint.max.x, Is.LessThan(.48f));
            Assert.That(paint.max.z, Is.LessThan(.48f));
        }
    }
}
