using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedSedgeOracleTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly Type Batch = typeof(SurfaceFx).Assembly.GetType("Roguehalla.Client.SurfaceStrokeBatch", true);

        [Test]
        public void PressedGrassHasRootedBladesWithMoreThanOneReturnTime()
        {
            var root = new GameObject("Grass response");
            SurfaceFx fx = null;
            object batch = null;
            try
            {
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, false);
                Func<float, float, SurfaceKind> floor = (x, y) => SurfaceKind.Grass;
                fx = new SurfaceFx(root.transform, floor);
                batch = Activator.CreateInstance(Batch, Hidden, null,
                    new object[] { root.transform, null, 4, 0, floor, fx.Tracks }, null);
                var press = Batch.GetMethod("Press", Hidden);
                var grass = Enum.Parse(press.GetParameters()[3].ParameterType, "Grass");
                Assert.True((bool)press.Invoke(batch, new object[]
                {
                    new Vector2(20, 20), Vector2.right, 1f, grass, SurfaceKind.Grass, 1f, 2f, 1f, false
                }));
                var data = (Array)Batch.GetField("scratch", Hidden).GetValue(batch);
                int vertices = (int)Batch.GetField("nv", Hidden).GetValue(batch);
                var motion = data.GetType().GetElementType().GetField("Motion");
                int rooted = 0, moving = 0;
                var lengths = new HashSet<float>();
                for (int i = 0; i < vertices; i++)
                {
                    var v = (Vector4)motion.GetValue(data.GetValue(i));
                    if (v.w >= -3) continue;
                    lengths.Add(v.w);
                    if (v.x == 0 && v.y == 0 && v.z == 0) rooted++;
                    if (v.z > .04f && v.x * v.x + v.y * v.y > .0001f) moving++;
                }
                Assert.GreaterOrEqual(rooted, 4, "Use separate planted roots for the leaning blades.");
                Assert.GreaterOrEqual(moving, 4);
                Assert.GreaterOrEqual(lengths.Count, 3, "Vary the recovery across the pressed tuft.");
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
