using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedTidemarkTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase(SurfaceKind.ShallowWater, "Wet", -5)]
        [TestCase(SurfaceKind.Bog, "Wet", -5)]
        [TestCase(SurfaceKind.Grass, "Grass", -3)]
        [TestCase(SurfaceKind.Sand, "Sand", 2)]
        [TestCase(SurfaceKind.Mud, "Mud", 1)]
        [TestCase(SurfaceKind.Snow, "Snow", 0)]
        public void AllSoleTypesStayInsideTheBatch(SurfaceKind kind, string style, int band)
        {
            var root = new GameObject("Ground response");
            var batch = typeof(SurfaceFx).Assembly.GetType("Roguehalla.Client.SurfaceStrokeBatch", true);
            object stroke = null;
            SurfaceFx fx = null;
            try
            {
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, false);
                Func<float, float, SurfaceKind> floor = (x, y) => kind;
                fx = new SurfaceFx(root.transform, floor);
                stroke = Activator.CreateInstance(batch, Hidden, null,
                    new object[] { root.transform, null, 32, 0, floor, fx.Tracks }, null);
                var paw = batch.GetMethod("Paw", Hidden);
                var parameters = paw.GetParameters();
                var data = (Array)batch.GetField("scratch", Hidden).GetValue(stroke);
                var motion = data.GetType().GetElementType().GetField("Motion");
                foreach (var reduced in new[] { false, true })
                {
                    AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, reduced);
                    foreach (string shape in new[] { "Paw", "Claw", "Plate", "Sandal", "Pad" })
                    {
                        var args = new object[] { new Vector2(20, 20), Vector2.up, .50f, .35f,
                            Enum.Parse(parameters[4].ParameterType, shape),
                            Enum.Parse(parameters[5].ParameterType, style), kind,
                            new Color32(19, 34, 52, 215), 1f, .6f, .4f, true, Vector2.right * 3 };
                        Assert.True((bool)paw.Invoke(stroke, args));
                        int n = (int)batch.GetField("nv", Hidden).GetValue(stroke);
                        int indices = (int)batch.GetField("ni", Hidden).GetValue(stroke);
                        Assert.That(n, Is.InRange(3, 72));
                        Assert.That(indices, Is.InRange(3, 252));
                        int moving = 0;
                        for (int k = 0; k < n; k++)
                        {
                            var m = (Vector4)motion.GetValue(data.GetValue(k));
                            if (m == Vector4.zero) continue;
                            Assert.AreEqual(band, (int)m.w);
                            Assert.IsFalse(float.IsNaN(m.sqrMagnitude) || float.IsInfinity(m.sqrMagnitude));
                            moving++;
                        }
                        Assert.IsTrue(reduced || band == 0 ? moving == 0 : moving >= 8);
                    }
                }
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
