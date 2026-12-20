using System;
using System.Reflection;
using Roguehalla.Net;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedSwashTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly Type Batch = typeof(SurfaceFx).Assembly.GetType("Roguehalla.Client.SurfaceStrokeBatch", true);

        [TestCase(SurfaceKind.ShallowWater, false)]
        [TestCase(SurfaceKind.Bog, true)]
        public void LiftTravelsOnlyOnTheWetSideAtEightApproachAngles(SurfaceKind surface, bool bog)
        {
            var root = new GameObject("One cell shore");
            SurfaceFx fx = null;
            object batch = null;
            try
            {
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, false);
                // Only one cell can accept the crest. All neighbours are dry.
                Func<float, float, SurfaceKind> floor = (x, y) =>
                    (int)(x / 32) == 12 && (int)(y / 32) == 12 ? surface : SurfaceKind.Sand;
                fx = new SurfaceFx(root.transform, floor);
                batch = Activator.CreateInstance(Batch, Hidden, null,
                    new object[] { root.transform, null, 32, 0, floor, fx.Fluids }, null);
                var pool = Batch.GetMethod("Pool", Hidden);
                var data = (Array)Batch.GetField("scratch", Hidden).GetValue(batch);
                var local = (ushort[])Batch.GetField("local", Hidden).GetValue(batch);
                var shape = data.GetType().GetElementType().GetField("Shape");
                var motion = data.GetType().GetElementType().GetField("Motion");
                var spec = new WaterSpec { Life = bog ? .9f : .5f };
                for (int i = 0; i < 16; i++)
                {
                    var d = new Vector2(Mathf.Cos(i * Mathf.PI / 4), Mathf.Sin(i * Mathf.PI / 4));
                    float cx = i < 8 ? .33f : .67f;
                    var p = new Vector2(12 + cx, -12.5f * .78f);
                    Assert.True((bool)pool.Invoke(batch, new object[]
                        { p, d, i < 8, surface, bog ? 1.4f : .9f, (float)i, spec }));
                    int nv = (int)Batch.GetField("nv", Hidden).GetValue(batch);
                    int ni = (int)Batch.GetField("ni", Hidden).GetValue(batch);
                    Assert.That(nv, Is.InRange(3, 72));
                    Assert.That(ni, Is.InRange(3, 252));
                    int moving = 0;
                    for (int j = 0; j < ni; j++)
                    {
                        int k = local[j];
                        Assert.Less(k, nv);
                        var q = (Vector3)shape.GetValue(data.GetValue(k));
                        var v = (Vector4)motion.GetValue(data.GetValue(k));
                        if (v.w >= -5) continue;
                        Assert.That(-5 - v.w, bog ? Is.InRange(1f, 1.4f) : Is.InRange(.5f, .9f));
                        if (v.x * v.x + v.y * v.y > .001f) moving++;
                        // Displacement is monotonic. Both endpoints and the
                        // entire path between them stay on the accepted bank.
                        for (int step = 0; step <= 1; step++)
                        {
                            Assert.That(q.x + cx + step * v.x, Is.InRange(-.0001f, 1.0001f));
                            Assert.That(q.y + .5f + step * v.y, Is.InRange(-.0001f, 1.0001f));
                        }
                    }
                    Assert.Greater(moving, 0);
                }
                Assert.AreEqual(16, fx.Fluids.Added);
            }
            finally
            {
                if (batch != null) Batch.GetMethod("Dispose", Hidden).Invoke(batch, null);
                fx?.Dispose();
                UnityEngine.Object.DestroyImmediate(root);
                AtmosphereQuality.RefreshFromSettings();
            }
        }
    }
}
