using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedUnderwashOracleTests
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        // The dark part of this bank measures about (98, 75, 52) in display RGB.
        // Against that wash a tiny sole needs a visible difference even before
        // its water highlights, which can be narrower than a display pixel.
        [TestCase(PrintStyle.Wet, SurfaceKind.Mud, .021f, 146)]
        [TestCase(PrintStyle.Mud, SurfaceKind.Mud, .028f, 209)]
        [TestCase(PrintStyle.Grass, SurfaceKind.Grass, .025f, 197)]
        public void SoleHasAReadableDarkBody(PrintStyle style, SurfaceKind floor, float ceiling, int opacity)
        {
            var type = typeof(SurfaceFx).Assembly.GetType("Roguehalla.Client.SurfaceStrokeBatch", true);
            var root = new GameObject("Sole contrast");
            SurfaceFxMesh ledger = null;
            object batch = null;
            try
            {
                ledger = new SurfaceFxMesh(root.transform, "oracle", 2, null, 0);
                Func<float, float, SurfaceKind> sample = (x, y) => floor;
                batch = Activator.CreateInstance(type, Flags, null,
                    new object[] { root.transform, null, 2, 0, sample, ledger }, null);
                var print = type.GetMethod("Print", Flags);
                foreach (bool right in new[] { false, true })
                {
                    type.GetMethod("Clear", Flags).Invoke(batch, null);
                    ledger.Clear();
                    Assert.IsTrue((bool)print.Invoke(batch, new object[] {
                        new Vector2(10.5f, -10.5f * .78f), Vector2.right,
                        style == PrintStyle.Grass ? 1.7f : .9f, .66f, style, floor,
                        new Color32(10, 15, 20, 191), 1f, 3.2f, 1.6f, right, Vector2.up }));
                    var verts = (Array)type.GetField("scratch", Flags).GetValue(batch);
                    int count = (int)type.GetField("nv", Flags).GetValue(batch);
                    int heel = 0, toe = 0;
                    for (int i = 0; i < count; i++)
                    {
                        object v = verts.GetValue(i);
                        var vt = v.GetType();
                        var m = (Vector4)vt.GetField("Motion", Flags).GetValue(v);
                        if (m != Vector4.zero) continue;
                        var c = (Color32)vt.GetField("Color", Flags).GetValue(v);
                        float lum = (c.r * .2126f + c.g * .7152f + c.b * .0722f) / 255f;
                        if (lum > ceiling) continue;
                        var s = (Vector3)vt.GetField("Shape", Flags).GetValue(v);
                        if (s.x < -.1f) heel = Math.Max(heel, c.a);
                        if (s.x > .04f) toe = Math.Max(toe, c.a);
                    }
                    Assert.GreaterOrEqual(heel, opacity, "Missing heel underpaint");
                    Assert.GreaterOrEqual(toe, opacity, "Missing toe underpaint");
                }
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
