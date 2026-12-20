using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedDewOracleTests
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void TransferredWaterHasAStaticEdgeThatFadesWithWetness()
        {
            var type = typeof(SurfaceFx).Assembly.GetType("Roguehalla.Client.SurfaceStrokeBatch", true);
            var root = new GameObject("Wet edge oracle");
            SurfaceFxMesh ledger = null;
            object batch = null;
            try
            {
                ledger = new SurfaceFxMesh(root.transform, "oracle", 2, null, 0);
                Func<float, float, SurfaceKind> sample = (x, y) => SurfaceKind.Sand;
                batch = Activator.CreateInstance(type, Flags, null,
                    new object[] { root.transform, null, 2, 0, sample, ledger }, null);

                int EdgeAlpha(byte wetness)
                {
                    type.GetMethod("Clear", Flags).Invoke(batch, null);
                    ledger.Clear();
                    bool ok = (bool)type.GetMethod("Print", Flags).Invoke(batch, new object[] {
                        new Vector2(10.5f, -10.5f * .78f), Vector2.right, .9f, .66f,
                        PrintStyle.Wet, SurfaceKind.Sand, new Color32(8, 12, 16, wetness),
                        1f, 3.2f, 1.6f, false, Vector2.right });
                    Assert.IsTrue(ok);
                    var vertices = (Array)type.GetField("scratch", Flags).GetValue(batch);
                    int count = (int)type.GetField("nv", Flags).GetValue(batch);
                    int peak = 0;
                    for (int i = 0; i < count; i++)
                    {
                        object v = vertices.GetValue(i);
                        var vt = v.GetType();
                        var c = (Color32)vt.GetField("Color", Flags).GetValue(v);
                        if (c.r < 65 || c.g < 70 || c.b < 80) continue;
                        var m = (Vector4)vt.GetField("Motion", Flags).GetValue(v);
                        Assert.AreEqual(Vector4.zero, m, "A transferred sheen must stay on its print.");
                        peak = Math.Max(peak, c.a);
                    }
                    return peak;
                }

                int strong = EdgeAlpha(180), weak = EdgeAlpha(45);
                Assert.Greater(strong, 35, "A damp sole needs a small reflected edge.");
                Assert.Greater(weak, 0);
                Assert.That(strong, Is.InRange(3 * weak, 5 * weak), "The edge must fade with carried water.");
            }
            finally
            {
                if (batch != null) type.GetMethod("Dispose", Flags).Invoke(batch, null);
                if (ledger != null) ledger.Destroy();
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
