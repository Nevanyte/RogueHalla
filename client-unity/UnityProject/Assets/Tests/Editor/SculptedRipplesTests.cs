using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Wave fronts preserve locality and direction at the original upload budget.</summary>
    public sealed class SculptedRipplesTests
    {
        const BindingFlags Inside = BindingFlags.NonPublic | BindingFlags.Instance;
        readonly Type waves = typeof(SurfaceFx).Assembly.GetType("Roguehalla.Client.SurfaceWaves", true);
        object patch;
        Vector4 priorRect;
        Texture priorSheet;
        static SurfaceKind Pool(float x, float y) => x < 352 || x >= 384 ? SurfaceKind.ShallowWater : SurfaceKind.Mud;
        void Create(Func<float, float, SurfaceKind> kind)
        {
            patch = Activator.CreateInstance(waves, Inside, null, new object[] { kind }, null);
        }

        object Get(string key) => waves.GetField(key, Inside).GetValue(patch);
        int Count(string key) => (int)waves.GetProperty(key, Inside).GetValue(patch);
        float[] Heights => (float[])Get("_height");
        void Push(float x, float y, float pressure = 1)
        {
            waves.GetMethod("Push", Inside).Invoke(patch, new object[] { x, y, 1f, 0f, 1f, pressure });
        }
        void Tick(float dt = 1f / 24, float x = 10.5f, float y = 10.5f)
        {
            waves.GetMethod("Tick", Inside).Invoke(patch, new object[] { dt, x, y });
        }

        [SetUp]
        public void Begin()
        {
            priorRect = Shader.GetGlobalVector("_RhWakeRect");
            priorSheet = Shader.GetGlobalTexture("_RhWakeSheet");
        }

        [TearDown]
        public void End()
        {
            (patch as IDisposable)?.Dispose();
            patch = null;
            Shader.SetGlobalVector("_RhWakeRect", priorRect);
            Shader.SetGlobalTexture("_RhWakeSheet", priorSheet);
        }

        void Move(float dx, float dy)
        {
            waves.GetMethod("Push", Inside).Invoke(patch, new object[] { 10.5f, 10.5f, dx, dy, 1f, 1f });
        }

        Color32[] Pixels => (Color32[])Get("_pixels");

        [TestCase(SurfaceKind.ShallowWater, 1, 0)]
        [TestCase(SurfaceKind.ShallowWater, 0, 1)]
        [TestCase(SurfaceKind.Bog, 1, 0)]
        [TestCase(SurfaceKind.Bog, 0, 1)]
        public void BowAndTroughReverseWithTravel(SurfaceKind pool, int dx, int dy)
        {
            Create((x, y) => pool);
            Move(dx, dy);
            Tick();
            const int middle = 52 * 100 + 52;
            int axis = dx + 100 * dy;
            Assert.That(Heights[middle + axis], Is.GreaterThan(Heights[middle - axis] + .06f));
            var heights = (float[])Heights.Clone();
            var front = (Color32[])Pixels.Clone();
            Assert.Greater(front[middle + 2 * axis].a, 0);
            End();
            Create((x, y) => pool);
            Move(-dx, -dy);
            Tick();
            for (int i = -5; i <= 5; i++)
            {
                Assert.AreEqual(heights[middle + axis * i], Heights[middle - axis * i], .0001f);
                Assert.AreEqual(front[middle + axis * i].a, Pixels[middle - axis * i].a, 1f);
            }
        }

        [Test]
        public void ARestingDropHasNoSyntheticDirection()
        {
            Create((x, y) => SurfaceKind.ShallowWater);
            Move(0, 0);
            Tick();
            int c = 5252;
            for (int d = 1; d < 6; d++)
            {
                Assert.AreEqual(Pixels[c + d].a, Pixels[c - d].a);
                Assert.AreEqual(Pixels[c + 100 * d].a, Pixels[c - d].a);
            }
        }

        [Test]
        public void ACrossingAtHighSpeedHasABoundedFootprint()
        {
            Create((x, y) => SurfaceKind.ShallowWater);
            Move(1, 0);
            Tick();
            var reference = (Color32[])Pixels.Clone();
            End();
            Create((x, y) => SurfaceKind.ShallowWater);
            Move(2048, 0);
            Tick();
            CollectionAssert.AreEqual(reference, Pixels);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DryAndForeignBanksStayFreeOfFoam(bool dry)
        {
            Create(dry ? (Func<float, float, SurfaceKind>)Pool :
                (x, y) => x < 352 ? SurfaceKind.ShallowWater : SurfaceKind.Bog);
            Push(10.96f, 10.5f);
            for (int i = 0; i < 21; i++)
            {
                Tick();
                var px = Pixels;
                Assert.IsTrue(px.Any(p => p.a > 0));
                for (int j = 0; j < px.Length; j++)
                    if (j % 100 >= 55 && px[j].a != 0)
                        Assert.Fail($"Pressure crossed the bank at cell {j}, step {i}.");
            }
        }

        [Test]
        public void SaturationKeepsOneUploadAndNoTailAfterExpiry()
        {
            Create((x, y) => SurfaceKind.ShallowWater);
            for (int i = 0; i < 96; i++) Move(1, -1);
            Assert.AreEqual(32, Get("_pending"));
            Tick(.3f);
            Assert.AreEqual(1, Count("Uploads"));
            Assert.AreEqual(3, Count("Advances"));
            var before = Pixels;
            Assert.AreEqual(10000, before.Length);
            for (int i = 0; i < 180; i++) Tick(1f / 60);
            Assert.AreSame(before, Pixels);
            Assert.LessOrEqual(Count("Uploads"), 63);
            Assert.AreEqual(Vector4.zero, Shader.GetGlobalVector("_RhWakeRect"));
            int idle = Count("Uploads");
            Tick(.25f);
            Assert.AreEqual(idle, Count("Uploads"));
        }
    }
}
