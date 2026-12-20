using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class ShadowPrefixOracleTests
    {
        // Bind once outside the measured loop so the missing overload is a
        // targeted failure on the base version, not an assembly import error.
        static Action<Mesh, Color[], int> Prefix()
        {
            var method = typeof(SrgbMeshColors).GetMethod("UploadLinear",
                BindingFlags.Public | BindingFlags.Static, null,
                new[] { typeof(Mesh), typeof(Color[]), typeof(int) }, null);
            Assert.IsNotNull(method, "The shared linear uploader needs the live shadow vertex count.");
            return (Action<Mesh, Color[], int>)Delegate.CreateDelegate(typeof(Action<Mesh, Color[], int>), method);
        }

        [Test]
        public void ShrinkingShadowPagePreservesEveryChannelAndExcludesSpareCapacity()
        {
            var upload = Prefix();
            var values = new Color[12];
            var vertices = new Vector3[12];
            for (int i = 0; i < values.Length; i++)
                values[i] = new Color(.0143f + i * .001f, .06987f, .1031f, i / 37f);
            values[11] = Color.magenta;
            var original = (Color[])values.Clone();
            var mesh = new Mesh();
            try
            {
                foreach (int count in new[] { 12, 8, 4, 8 })
                {
                    mesh.Clear();
                    mesh.SetVertices(vertices, 0, count);
                    upload(mesh, values, count);
                    var actual = mesh.colors;
                    Assert.AreEqual(count, mesh.vertexCount);
                    Assert.AreEqual(count, actual.Length);
                    for (int i = 0; i < count; i++)
                        for (int c = 0; c < 4; c++)
                            Assert.AreEqual(original[i][c], actual[i][c], "linear RGBA must survive unchanged");
                }
                CollectionAssert.AreEqual(original, values);
            }
            finally { UnityEngine.Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void RepeatedPartialUploadsDoNotAllocateManagedScratch()
        {
            var upload = Prefix();
            var values = new Color[256];
            var mesh = new Mesh();
            try
            {
                mesh.vertices = new Vector3[4];
                upload(mesh, values, 4);
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 64; i++) upload(mesh, values, 4);
                long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                Assert.AreEqual(0L, bytes, "prefix should go straight to the mesh");
            }
            finally { UnityEngine.Object.DestroyImmediate(mesh); }
        }
    }
}
