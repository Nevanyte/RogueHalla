using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedOutletsTests
    {
        [Test]
        public void EverySourceStillHasALeftAndRightBankAboveItsContact()
        {
            using var stream = new MemoryStream(Resources.Load<TextAsset>("Relief/Relief").bytes, false);
            using var data = new BinaryReader(stream);
            Assert.AreEqual("RHG1", Encoding.ASCII.GetString(data.ReadBytes(4)));
            int n = data.ReadInt32(), found = 0;
            for (int r = 0; r < n; r++)
            {
                int chars = data.ReadByte();
                data.ReadByte();
                string id = Encoding.ASCII.GetString(data.ReadBytes(chars));
                Vector3 Point() => new Vector3(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
                Vector3 low = Point(), step = (Point() - low) / 65535f;
                int nv = data.ReadInt32(), ni = data.ReadInt32();
                if (id != "Scorch/Caldera" && id != "Scorch/Light")
                {
                    stream.Position += nv * 14 + ni * 2;
                    continue;
                }
                found++;
                var extents = new Bounds[3];
                var counts = new int[3];
                var falls = new int[3];
                for (int i = 0; i < nv; i++)
                {
                    var q = new Vector3(data.ReadUInt16(), data.ReadUInt16(), data.ReadUInt16());
                    var p = low + Vector3.Scale(step, q);
                    stream.Position += 7;
                    if (data.ReadByte() < 249) continue;
                    int branch = p.x < -3 ? 0 : p.x > 3 ? 2 : 1;
                    if (p.z > 7.25f && p.z < 10.5f && p.y >= .35f) falls[branch]++;
                    if (p.z < 10.8f || p.y > .032f) continue;
                    if (counts[branch]++ == 0) extents[branch] = new Bounds(p, Vector3.zero);
                    else extents[branch].Encapsulate(p);
                }
                stream.Position += 2 * ni;
                for (int i = 0; i < 3; i++)
                {
                    string label = id + " " + i;
                    Assert.GreaterOrEqual(counts[i], 3, label);
                    Assert.Greater(falls[i], 4, label);
                    Assert.That(extents[i].size.x, Is.InRange(.24f, 1.9f), label);
                    Assert.Greater(extents[i].size.z, .005f, label);
                }
            }
            Assert.AreEqual(2, found);
            Assert.AreEqual(stream.Length, stream.Position);
        }
    }
}
