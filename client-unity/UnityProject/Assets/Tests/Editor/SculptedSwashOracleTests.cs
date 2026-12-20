using System;
using System.Collections.Generic;
using System.Reflection;
using Roguehalla.Net;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedSwashOracleTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly Type Batch = typeof(SurfaceFx).Assembly.GetType("Roguehalla.Client.SurfaceStrokeBatch", true);

        [TestCase(SurfaceKind.ShallowWater)]
        [TestCase(SurfaceKind.Bog)]
        public void ToeAndHeelReleaseWaterBeyondAStillSole(SurfaceKind surface)
        {
            var root = new GameObject("Water release");
            SurfaceFx fx = null;
            object batch = null;
            try
            {
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, false);
                Func<float, float, SurfaceKind> floor = (x, y) => surface;
                fx = new SurfaceFx(root.transform, floor);
                batch = Activator.CreateInstance(Batch, Hidden, null,
                    new object[] { root.transform, null, 4, 0, floor, fx.Fluids }, null);
                bool bog = surface == SurfaceKind.Bog;
                var spec = new WaterSpec { Life = bog ? .9f : .5f };
                Assert.True((bool)Batch.GetMethod("Pool", Hidden).Invoke(batch, new object[]
                {
                    new Vector2(20, -15), Vector2.right, true, surface, bog ? 1.4f : .9f, 1f, spec
                }));
                var data = (Array)Batch.GetField("scratch", Hidden).GetValue(batch);
                var shape = data.GetType().GetElementType().GetField("Shape");
                var motion = data.GetType().GetElementType().GetField("Motion");
                var life = data.GetType().GetElementType().GetField("Life");
                int count = (int)Batch.GetField("nv", Hidden).GetValue(batch);
                int toe = 0, heel = 0, planted = 0;
                for (int i = 0; i < count; i++)
                {
                    var p = (Vector3)shape.GetValue(data.GetValue(i));
                    var v = (Vector4)motion.GetValue(data.GetValue(i));
                    var clock = (Vector4)life.GetValue(data.GetValue(i));
                    if (v == Vector4.zero && clock.y >= (bog ? 1.26f : .87f)) planted++;
                    if (v.w >= 0 || v.z <= 0) continue;
                    if (v.x > .025f && p.x > 0) toe++;
                    if (v.x < -.025f && p.x < 0) heel++;
                }
                Assert.GreaterOrEqual(toe, 3, "The leading rim must separate from the toe.");
                Assert.GreaterOrEqual(heel, 3, "Release the heel with a second, shorter wave.");
                Assert.GreaterOrEqual(planted, 18, "Keep the wash after the foot clears it.");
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
