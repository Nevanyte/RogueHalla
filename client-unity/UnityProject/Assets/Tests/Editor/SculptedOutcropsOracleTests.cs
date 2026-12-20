using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Check the local profile in the bank so the evidence holds even on a null render device.</summary>
    public sealed class SculptedOutcropsOracleTests
    {
        static Dictionary<string, Vector3[]> Profiles(string rock)
        {
            var selected = new Dictionary<string, Vector3[]>();
            using var reader = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Relief/Relief").bytes));
            Assert.AreEqual(0x31474852u, reader.ReadUInt32());
            int count = reader.ReadInt32();
            Vector3 BoundsPoint() => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            string prefix = "Natural/" + rock + "/";
            for (int i = 0; i < count; i++)
            {
                int length = reader.ReadByte();
                reader.ReadByte();
                var id = Encoding.ASCII.GetString(reader.ReadBytes(length));
                Vector3 lo = BoundsPoint(), step = (BoundsPoint() - lo) / 65535f;
                int n = reader.ReadInt32(), indices = reader.ReadInt32();
                long end = reader.BaseStream.Position + n * 14L + indices * 2L;
                if (id.StartsWith(prefix + "Cap_F_0_") || id.StartsWith(prefix + "Face"))
                {
                    var p = new Vector3[n];
                    for (int j = 0; j < n; j++)
                    {
                        var value = new Vector3(reader.ReadUInt16(), reader.ReadUInt16(), reader.ReadUInt16());
                        p[j] = lo + Vector3.Scale(value, step);
                        reader.BaseStream.Position += 8;
                    }
                    selected.Add(id.Substring(prefix.Length), p);
                }
                reader.BaseStream.Position = end;
            }
            return selected;
        }

        [TestCase("Ruin")]
        [TestCase("Glacier")]
        public void ExposedCrestsHaveRoomToBreakAwayFromTheStraightOuterEdge(string style)
        {
            var parts = Profiles(style);
            for (int i = 0; i < 3; i++)
            {
                var lip = parts["Cap_F_0_" + i].Where(p => p.y > .62f && p.x > .17f && p.x < .82f && p.z < .2f);
                Assert.IsTrue(lip.Any(), "The exposed lip must still be present");
                Assert.Greater(lip.Min(p => p.z), .06f, "Set the high lip back at least six percent of the tile");
            }
        }

        [TestCase("Ruin")]
        [TestCase("Glacier")]
        public void FacesBowInwardsBetweenTheToeAndTheTopJoinAtBothWallHeights(string style)
        {
            var parts = Profiles(style);
            foreach (string id in new[] { "FaceHigh", "FaceLow" })
            {
                var middle = parts[id].Where(p => Mathf.Abs(p.x - .5f) < .01f).OrderBy(p => p.y).ToArray();
                Assert.GreaterOrEqual(middle.Length, 3);
                Vector3 toe = middle.First(), top = middle.Last();
                Assert.AreEqual(0, toe.y, .0001f);
                Assert.AreEqual(1, top.z, .0001f);
                var flank = middle.Where(p => p.y > .1f * top.y && p.y < .9f * top.y).ToArray();
                Assert.IsNotEmpty(flank);
                foreach (var p in flank)
                    Assert.Less(p.z, Mathf.Lerp(toe.z, top.z, p.y / top.y) - .005f, id);
            }
        }
    }
}
