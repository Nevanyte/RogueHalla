using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedUnderfootTests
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
                var press = Batch.GetMethod("PressMoving", Hidden);
                var style = Enum.Parse(press.GetParameters()[3].ParameterType, surface.ToString());
                var args = new List<object>
                {
                    new Vector2(20, 20), Vector2.right, 1f, style, surface, 1f, 2f, 1f, false
                };
                args.Add(travel);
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

        [TestCase(SurfaceKind.Sand)]
        [TestCase(SurfaceKind.Mud)]
        public void MotionOpposesTravelAtEachCompassPoint(SurfaceKind surface)
        {
            for (int i = 0; i < 16; i++)
            {
                float angle = i * Mathf.PI / 8f;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var quiet = Particles(dir, true, surface);
                Assert.IsEmpty(quiet);
                var grains = Particles(dir * 4.5f, false, surface);
                Assert.AreEqual(surface == SurfaceKind.Sand ? 14 : 12, grains.Count);
                foreach (var m in grains)
                {
                    if (m.z == 0) { Assert.AreEqual(0, m.x * m.x + m.y * m.y); continue; }
                    Assert.Less(Vector2.Dot(new Vector2(m.x, m.y), dir), -.04f);
                    Assert.Less(m.z, .18f);
                    float span = m.w - (surface == SurfaceKind.Sand ? 2f : 1f);
                    Assert.That(span, Is.InRange(.03f, .40f));
                }
            }
        }

        [Test]
        public void DryGrainsTravelFartherAtSpeed()
        {
            var slow = Particles(Vector2.up * .5f, false, SurfaceKind.Sand);
            var fast = Particles(Vector2.up * 4.5f, false, SurfaceKind.Sand);
            Assert.AreEqual(14, fast.Count);
            Assert.AreEqual(slow.Count, fast.Count);
            for (int i = 0; i < fast.Count; i++)
            {
                Assert.Less(fast[i].y, slow[i].y);
                Assert.Greater(fast[i].z, slow[i].z);
                float flight = fast[i].w - 2f;
                Assert.AreEqual(fast[i].z, 9.81f * flight * flight / 8f, .0001f);
            }
        }

        [Test]
        public void MissingTravelCannotProduceInvalidDisplacements()
        {
            var neutral = Particles(Vector2.zero, false, SurfaceKind.Mud);
            var missing = Particles(new Vector2(float.NaN, 0), false, SurfaceKind.Mud);
            CollectionAssert.AreEqual(neutral, missing);
        }
    }
}
