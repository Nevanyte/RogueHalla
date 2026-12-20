using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedTidemarkOracleTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase(SurfaceKind.ShallowWater)]
        [TestCase(SurfaceKind.Bog)]
        public void FittedWetPawReleasesCrestsWithinItsOwnSlot(SurfaceKind kind)
        {
            var root = new GameObject("Water at the toe");
            var batch = typeof(SurfaceFx).Assembly.GetType("Roguehalla.Client.SurfaceStrokeBatch", true);
            object stroke = null;
            SurfaceFx fx = null;
            try
            {
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, false);
                Func<float, float, SurfaceKind> floor = (x, y) => kind;
                fx = new SurfaceFx(root.transform, floor);
                stroke = Activator.CreateInstance(batch, Hidden, null,
                    new object[] { root.transform, null, 4, 0, floor, fx.Fluids }, null);
                var paw = batch.GetMethod("Paw", Hidden);
                var parameters = paw.GetParameters();
                var args = new List<object> { new Vector2(20, 20), Vector2.up, .50f, .35f,
                    Enum.Parse(parameters[4].ParameterType, "Paw"),
                    Enum.Parse(parameters[5].ParameterType, "Wet"), kind,
                    new Color32(19, 34, 52, 215), 1f, .6f, .4f, true };
                if (parameters.Length > args.Count) args.Add(Vector2.right * 4);
                Assert.True((bool)paw.Invoke(stroke, args.ToArray()));
                Assert.AreEqual(1, fx.Fluids.Live(1.1f));
                var data = (Array)batch.GetField("scratch", Hidden).GetValue(stroke);
                int count = (int)batch.GetField("nv", Hidden).GetValue(stroke);
                Assert.LessOrEqual(count, 72);
                int crests = 0;
                var motion = data.GetType().GetElementType().GetField("Motion");
                for (int i = 0; i < count; i++)
                {
                    var m = (Vector4)motion.GetValue(data.GetValue(i));
                    if (m.w < -5 && m.z > 0 && m.x < 0) crests++;
                }
                Assert.GreaterOrEqual(crests, 4, "No travelling crests at the planted paw.");
            }
            finally
            {
                if (stroke != null) batch.GetMethod("Dispose", Hidden).Invoke(stroke, null);
                fx?.Dispose();
                UnityEngine.Object.DestroyImmediate(root);
                AtmosphereQuality.RefreshFromSettings();
            }
        }
    }
}
