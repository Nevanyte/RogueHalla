using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedSkimOracleTests
    {
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [TestCase(SurfaceKind.Bog)]
        [TestCase(SurfaceKind.ShallowWater)]
        public void LowWaterLipsFollowTravelAndRespectReducedMotion(SurfaceKind floor)
        {
            var type = typeof(SurfaceFx).Assembly.GetType("Roguehalla.Client.SurfaceStrokeBatch", true);
            var quality = typeof(AtmosphereQuality).GetField("_ovQuality", Static);
            var reduced = typeof(AtmosphereQuality).GetProperty("ReducedMotion", Static);
            object oldQuality = quality.GetValue(null);
            object oldReduced = reduced.GetValue(null);
            var root = new GameObject("Skim oracle");
            SurfaceFxMesh ledger = null;
            object batch = null;
            try
            {
                ledger = new SurfaceFxMesh(root.transform, "oracle", 2, null, 0);
                Func<float, float, SurfaceKind> sample = (x, y) => floor;
                batch = Activator.CreateInstance(type, Instance, null,
                    new object[] { root.transform, null, 2, 0, sample, ledger }, null);
                var print = type.GetMethod("StillPrint", Instance);

                float Front(Vector2 travel)
                {
                    type.GetMethod("Clear", Instance).Invoke(batch, null);
                    ledger.Clear();
                    object[] args = print.GetParameters().Length == 6
                        ? new object[] { new Vector2(10.5f, -10.5f * .78f), Vector2.right, 1f,
                            floor, 1f, false }
                        : new object[] { new Vector2(10.5f, -10.5f * .78f), Vector2.right, 1f,
                            floor, 1f, false, travel };
                    Assert.IsTrue((bool)print.Invoke(batch, args));
                    var vertices = (Array)type.GetField("scratch", Instance).GetValue(batch);
                    int count = (int)type.GetField("nv", Instance).GetValue(batch);
                    float front = 0;
                    Assert.AreEqual(51, count, "Reuse the existing nine sole and eight lip rows.");
                    for (int i = 0; i < count; i++)
                    {
                        object v = vertices.GetValue(i);
                        var vt = v.GetType();
                        var q = (Vector3)vt.GetField("Shape", Instance).GetValue(v);
                        var m = (Vector4)vt.GetField("Motion", Instance).GetValue(v);
                        if (i < 27 || travel.sqrMagnitude < .04f || AtmosphereQuality.ReducedMotion ||
                            AtmosphereQuality.EffectiveQuality() != ShowcaseQuality.Low)
                            Assert.That(m, Is.EqualTo(Vector4.zero), "The sole, idle and calm marks cannot travel.");
                        Assert.LessOrEqual(new Vector2(m.x, m.y).magnitude, floor == SurfaceKind.Bog ? .145f : .221f);
                        var heading = travel.normalized;
                        if (m.w < -5 && Vector2.Dot(new Vector2(q.x, q.y), heading) > .10f)
                            front = Mathf.Max(front, Vector2.Dot(new Vector2(m.x, m.y), heading));
                    }
                    return front;
                }

                quality.SetValue(null, ShowcaseQuality.Low);
                reduced.SetValue(null, false);
                Assert.Greater(Front(Vector2.left * 3), floor == SurfaceKind.Bog ? .09f : .15f, "Backsteps must push a front along travel.");
                Assert.Greater(Front(Vector2.up * 3), floor == SurfaceKind.Bog ? .09f : .15f, "Strafes must push a front along travel.");
                Assert.AreEqual(0, Front(Vector2.zero));
                Assert.AreEqual(0, Front(Vector2.left * .01f));
                reduced.SetValue(null, true);
                Assert.AreEqual(0, Front(Vector2.left * 3), "Reduced motion keeps the still print.");
                reduced.SetValue(null, false);
                quality.SetValue(null, ShowcaseQuality.High);
                Assert.AreEqual(0, Front(Vector2.left * 3), "Explicitly disabled high-quality ripples stay still.");
            }
            finally
            {
                if (batch != null) type.GetMethod("Dispose", Instance).Invoke(batch, null);
                if (ledger != null) ledger.Destroy();
                UnityEngine.Object.DestroyImmediate(root);
                quality.SetValue(null, oldQuality);
                reduced.SetValue(null, oldReduced);
            }
        }
    }
}
