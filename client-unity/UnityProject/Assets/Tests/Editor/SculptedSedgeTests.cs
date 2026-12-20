using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedSedgeTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly Type Batch = typeof(SurfaceFx).Assembly.GetType("Roguehalla.Client.SurfaceStrokeBatch", true);

        static List<Vector4> ReadBlades(Vector2 direction, bool reduced, SurfaceKind surface)
        {
            var root = new GameObject("Grass response");
            SurfaceFx fx = null;
            object batch = null;
            try
            {
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, reduced);
                Func<float, float, SurfaceKind> floor = (x, y) => surface;
                fx = new SurfaceFx(root.transform, floor);
                batch = Activator.CreateInstance(Batch, Hidden, null,
                    new object[] { root.transform, null, 4, 0, floor, fx.Tracks }, null);
                var press = Batch.GetMethod("Press", Hidden);
                var style = Enum.Parse(press.GetParameters()[3].ParameterType, surface.ToString());
                Assert.True((bool)press.Invoke(batch, new object[]
                {
                    new Vector2(20, 20), direction, 1f, style, surface, 1f, 2f, 1f, false
                }));
                var data = (Array)Batch.GetField("scratch", Hidden).GetValue(batch);
                int vertices = (int)Batch.GetField("nv", Hidden).GetValue(batch);
                var motion = data.GetType().GetElementType().GetField("Motion");
                int indices = (int)Batch.GetField("ni", Hidden).GetValue(batch);
                Assert.That(vertices, Is.InRange(3, 72));
                Assert.That(indices, Is.InRange(3, 252));
                var blades = new List<Vector4>();
                for (int i = 0; i < vertices; i++)
                {
                    var m = (Vector4)motion.GetValue(data.GetValue(i));
                    if (reduced) Assert.AreEqual(Vector4.zero, m);
                    if (m.w < -3) blades.Add(m);
                }
                return blades;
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
        public void SevenSpringsStayPlantedAndReverseWithTravel()
        {
            var forward = ReadBlades(Vector2.right, false, SurfaceKind.Grass);
            var backward = ReadBlades(Vector2.left, false, SurfaceKind.Grass);
            Assert.AreEqual(28, forward.Count);
            Assert.AreEqual(forward.Count, backward.Count);
            for (int i = 0; i < forward.Count; i++)
            {
                var v = forward[i]; var w = backward[i];
                Assert.That(-3f - v.w, Is.InRange(.61f, 1.35f));
                Assert.AreEqual(forward[i - i % 4].w, v.w);
                Assert.AreEqual(v.w, w.w);
                Assert.AreEqual(v.z, w.z);
                Assert.AreEqual(v.x, -w.x, .00001f);
                Assert.AreEqual(v.y, -w.y, .00001f);
                if (i % 4 == 0)
                    Assert.Zero(v.x * v.x + v.y * v.y + v.z * v.z);
                else
                {
                    Assert.Less(v.x, 0);
                    Assert.Greater(v.z, 0);
                    Assert.Less(v.z, .21f);
                }
            }
        }

        [TestCase(SurfaceKind.Grass, true)]
        [TestCase(SurfaceKind.Mud, false)]
        [TestCase(SurfaceKind.Sand, false)]
        [TestCase(SurfaceKind.Sand, true)]
        [TestCase(SurfaceKind.Mud, true)]
        public void BladesAreSpecificToMovingGrass(SurfaceKind surface, bool reduced)
        {
            Assert.IsEmpty(ReadBlades(Vector2.up, reduced, surface));
        }
    }
}
