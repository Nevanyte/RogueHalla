using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Read the actual vertices under each effect. The hidden underside is never a contact point.</summary>
    public sealed class SculptedTerrainTests
    {
        static Vector3 Origin(string key)
        {
            const BindingFlags inside = BindingFlags.NonPublic;
            var f = typeof(RegionRelief).GetMethod("AmbienceSpecs", inside | BindingFlags.Static);
            foreach (object s in (IEnumerable)f.Invoke(null, null))
            {
                object Read(string name) => s.GetType().GetField(name, inside | BindingFlags.Instance).GetValue(s);
                if (key == (string)Read("Parent")) return (Vector3)Read("Origin");
            }
            throw new InvalidDataException(key);
        }

        static float Surface(Vector3 v, Vector3[] points, int[] indices)
        {
            float roof = float.NegativeInfinity;
            for (int i = 0; i < indices.Length; i += 3)
            {
                var a = points[indices[i]];
                var b = points[indices[i + 1]] - a;
                var c = points[indices[i + 2]] - a;
                float det = b.x * c.z - b.z * c.x;
                if (Mathf.Abs(det) < .000001f) continue;
                var d = v - a;
                float u = (d.x * c.z - d.z * c.x) / det;
                float w = (d.z * b.x - d.x * b.z) / det;
                if (u >= 0 && w >= 0 && u + w <= 1)
                    roof = Mathf.Max(roof, a.y + b.y * u + c.y * w);
            }
            return roof;
        }

        [TestCase("Prop/frost.drift", .09f)]
        [TestCase("Prop/fire.vent", .04f)]
        public void TheSkimBeginsJustOverTheVisibleRidge(string key, float limit)
        {
            var at = Origin(key);
            using var r = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Relief/Relief").bytes));
            Assert.AreEqual(0x31474852u, r.ReadUInt32());
            int count = r.ReadInt32();
            Vector3 Position() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int j = 0; j < count; j++)
            {
                int size = r.ReadByte();
                r.ReadByte();
                string name = Encoding.ASCII.GetString(r.ReadBytes(size));
                Vector3 origin = Position(), step = (Position() - origin) / 65535f;
                int n = r.ReadInt32(), m = r.ReadInt32();
                if (key != name)
                {
                    r.BaseStream.Seek(n * 14L + m * 2L, SeekOrigin.Current);
                    continue;
                }
                var p = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    var local = new Vector3(r.ReadUInt16(), r.ReadUInt16(), r.ReadUInt16());
                    p[i] = origin + Vector3.Scale(local, step);
                    r.BaseStream.Position += 8;
                }
                var indices = new int[m];
                for (int i = 0; i < m; i++) indices[i] = r.ReadUInt16();
                Assert.That(at.y - Surface(at, p, indices), Is.InRange(.005f, limit), key);
                return;
            }
            Assert.Fail("Missing " + key);
        }
    }
}
