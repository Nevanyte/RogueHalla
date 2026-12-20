using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedUnderfootOracleTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly Type Batch = typeof(SurfaceFx).Assembly.GetType("Roguehalla.Client.SurfaceStrokeBatch", true);

        static List<Vector4> Particles(Vector2 travel, bool reduced, SurfaceKind surface)
        {
            var root = new GameObject("Loose ground");
            SurfaceFx fx = null;
            object batch = null;
            try
            {
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, reduced);
                Func<float, float, SurfaceKind> floor = (x, y) => surface;
                fx = new SurfaceFx(root.transform, floor);
                batch = Activator.CreateInstance(Batch, Hidden, null,
                    new object[] { root.transform, null, 4, 0, floor, fx.Tracks }, null);
                var press = Batch.GetMethod("PressMoving", Hidden) ?? Batch.GetMethod("Press", Hidden);
                var style = Enum.Parse(press.GetParameters()[3].ParameterType, surface.ToString());
                var args = new List<object>
                {
                    new Vector2(20, 20), Vector2.right, 1f, style, surface, 1f, 2f, 1f, false
                };
                if (press.GetParameters().Length == 10) args.Add(travel);
                Assert.True((bool)press.Invoke(batch, args.ToArray()));
                var data = (Array)Batch.GetField("scratch", Hidden).GetValue(batch);
                int vertices = (int)Batch.GetField("nv", Hidden).GetValue(batch);
                var motion = data.GetType().GetElementType().GetField("Motion");
                int indices = (int)Batch.GetField("ni", Hidden).GetValue(batch);
                Assert.That(vertices, Is.InRange(3, 72));
                Assert.That(indices, Is.InRange(3, 252));
                var grains = new List<Vector4>();
                for (int i = 0; i < vertices; i++)
                {
                    var m = (Vector4)motion.GetValue(data.GetValue(i));
                    if (reduced) Assert.AreEqual(Vector4.zero, m);
                    if (m.w > 0) grains.Add(m);
                }
                return grains;
            }
            finally
            {
                if (batch != null) Batch.GetMethod("Dispose", Hidden).Invoke(batch, null);
                fx?.Dispose();
                UnityEngine.Object.DestroyImmediate(root);
                AtmosphereQuality.RefreshFromSettings();
            }
        }

        [Test]
        public void ClayAdheresBeforeItBreaksLoose()
        {
            var clay = Particles(new Vector2(0, -3), false, SurfaceKind.Mud);
            Assert.GreaterOrEqual(clay.Count, 8);
            Assert.True(clay.TrueForAll(x => x.w > 1f),
                "Mud needs a brief adhesion interval before the clods fly.");
            Assert.AreEqual(2, clay.FindAll(x => x.z == 0).Count, "The torn filament keeps two anchors.");
        }

        [Test]
        public void BackpedallingReversesSandWithTheSwordStillFacingForward()
        {
            var a = Particles(new Vector2(3, 0), false, SurfaceKind.Sand);
            var b = Particles(new Vector2(-3, 0), false, SurfaceKind.Sand);
            Assert.GreaterOrEqual(a.Count, 8);
            Assert.AreEqual(a.Count, b.Count);
            Assert.True(a.TrueForAll(x => x.x < 0) && b.TrueForAll(x => x.x > 0),
                "The heel throws sand against travel while the toe holds its heading.");
        }
    }
}
