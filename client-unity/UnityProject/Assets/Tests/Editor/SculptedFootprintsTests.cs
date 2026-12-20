using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedFootprintsTests
    {
        static readonly PropertyInfo Mode = typeof(Bootstrap).GetProperty("UseSculpture",
            BindingFlags.Static | BindingFlags.NonPublic);

        GameObject root;
        SurfaceFx fx;
        float now;
        int frame;
        bool saved;

        [SetUp]
        public void Prepare()
        {
            saved = (bool)Mode.GetValue(null);
            root = new GameObject("Test surface strip");
            now = 0;
            frame = 0;
            AtmosphereQuality.SetUrl("?fx.footsteps=0");
            AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, false);
        }

        void Create(System.Func<float, float, SurfaceKind> surface, bool sculpted = true)
        {
            Mode.SetValue(null, sculpted);
            fx = new SurfaceFx(root.transform, surface) { Clock = () => now, FrameStamp = () => frame };
        }

        [TearDown]
        public void Restore()
        {
            Mode.SetValue(null, saved);
            fx?.Dispose();
            fx = null;
            if (root) Object.DestroyImmediate(root);
            AtmosphereQuality.SetUrl("");
            AtmosphereQuality.RefreshFromSettings();
        }

        void Advance(int count, int actors = 1, float y = 300, bool dead = false)
        {
            for (int i = 0; i < count; i++)
            {
                now += .05f;
                frame++;
                for (int actor = 0; actor < actors; actor++)
                    fx.Note((uint)actor + 2, frame * 8.5f, y + actor * 3, ActorKind.Player, false,
                        dead, 1.6f, false, 0, 0);
                fx.Tick(.05f);
            }
        }

        MeshRenderer[] Batches() => root.GetComponentsInChildren<MeshRenderer>()
            .Where(r => r.sharedMaterial && r.sharedMaterial.shader == Resources.Load<Shader>("Shaders/RhSurfaceStroke"))
            .ToArray();

        [Test]
        public void RecyclingAndResetKeepOneLedger()
        {
            Create((x, y) => SurfaceKind.Sand);
            fx.Tracks.SetCap(16);
            Advance(24, 16);
            Assert.Greater(fx.Tracks.Recycled, 0);
            Assert.AreEqual(16, fx.Tracks.Live(now));
            Assert.LessOrEqual(fx.Tracks.LastDrawn, 16);
            fx.Reset();
            Advance(1, 0);
            Assert.AreEqual(0, fx.Tracks.Live(now));
            Assert.AreEqual(0, fx.Tracks.LastDrawn);
            Assert.IsFalse(Batches().Any(r => r.enabled));
            Advance(20, 2);
            Assert.Greater(fx.Tracks.Live(now), 0);
            int total = fx.Tracks.Added;
            Advance(240, 0);
            Assert.AreEqual(total, fx.Tracks.Added);
            Assert.AreEqual(0, fx.Tracks.Live(now));
            Assert.IsFalse(Batches().Any(r => r.enabled));
        }

        [Test]
        public void DetailOverflowUsesAtlasWithoutCountingAnyPrintTwice()
        {
            Create((x, y) => SurfaceKind.Snow);
            Advance(18, 64);
            Assert.Greater(fx.Tracks.Live(now), 128);
            Assert.AreEqual(fx.Tracks.Added, fx.Tracks.Live(now));
            if (Camera.main != null) return;
            int live = fx.Tracks.Live(now);
            Assert.AreEqual(live, fx.Tracks.LastDrawn);
            var atlas = root.transform.Find("Prints").GetComponent<MeshRenderer>();
            Assert.IsTrue(atlas.enabled);
            int quads = (int)atlas.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 6;
            Assert.AreEqual(live - (Batches().Any(r => r.enabled) ? 128 : 0), quads);
        }

        [Test]
        public void ReducedMotionAndSurfaceSwitchesWorkMidJourney()
        {
            Create((x, y) => y < 320 ? SurfaceKind.Sand : SurfaceKind.ShallowWater);
            Advance(24, 18);
            Assert.Greater(fx.Tracks.Live(now), 0);
            Assert.Greater(fx.Fluids.Live(now), 0);
            AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, true);
            Advance(8, 18);
            Assert.AreEqual(0, fx.Fluids.Capacity);
            Assert.AreEqual(0, fx.Fluids.Live(now));
            Assert.Greater(fx.Tracks.Live(now), 0);
            Assert.IsFalse(Batches().Any(r => r.sortingOrder == SurfaceFx.FluidSortingOrder && r.enabled));
            AtmosphereQuality.SetUrl("?fx.tracks=0&fx.footsteps=0");
            AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, false);
            Advance(20, 18);
            Assert.AreEqual(0, fx.Tracks.Capacity);
            Assert.AreEqual(0, fx.Tracks.Live(now));
            Assert.Greater(fx.Fluids.Live(now), 0);
            Assert.IsFalse(Batches().Any(r => r.sortingOrder == SurfaceFx.TrackSortingOrder && r.enabled));
        }

        [TestCase(SurfaceKind.Ice)]
        [TestCase(SurfaceKind.Flagstone)]
        [TestCase(SurfaceKind.TempleFloor)]
        [TestCase(SurfaceKind.Lava)]
        [TestCase(SurfaceKind.HolyLight)]
        [TestCase(SurfaceKind.Limestone)]
        public void QuietGroundNeverAcquiresNewScuffs(SurfaceKind surface)
        {
            Create((x, y) => surface);
            Advance(42);
            Assert.AreEqual(0, fx.Tracks.Added + fx.Fluids.Added);
            Assert.IsFalse(Batches().Any(r => r.enabled));
        }

        [Test]
        public void DeadActorsDoNotLeaveWetOrDryMarks()
        {
            Create((x, y) => y < 320 ? SurfaceKind.Sand : SurfaceKind.Bog);
            Advance(38, 18, 300, true);
            Assert.AreEqual(0, fx.Tracks.Added + fx.Fluids.Added);
        }

        [Test]
        public void ClassicModeKeepsTheAtlasOnly()
        {
            Create((x, y) => SurfaceKind.Sand, false);
            Advance(15);
            Assert.Greater(fx.Tracks.Added, 0);
            Assert.IsEmpty(Batches());
            if (!Camera.main) Assert.IsTrue(root.transform.Find("Prints").GetComponent<MeshRenderer>().enabled);
        }

        [TestCase(SurfaceKind.Bog)]
        [TestCase(SurfaceKind.ShallowWater)]
        public void GrowingTrianglesStayInsideASingleTileChannel(SurfaceKind water)
        {
            Create((x, y) => y >= 288 && y < 320 ? water : SurfaceKind.Mud);
            Advance(45, 1, 301);
            Assert.Greater(fx.Fluids.Live(now), 0);
            if (Camera.main != null || !Resources.Load<Shader>("Shaders/RhSurfaceStroke").isSupported) return;
            var r = Batches().Single(b => b.sortingOrder == SurfaceFx.FluidSortingOrder);
            Assert.IsTrue(r.enabled);
            var mesh = r.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] centre = mesh.vertices;
            var shape = new List<Vector3>();
            var life = new List<Vector4>();
            var end = new List<Vector2>();
            mesh.GetUVs(0, shape);
            mesh.GetUVs(1, life);
            mesh.GetUVs(2, end);
            int[] indices = mesh.triangles;
            Assert.Greater(indices.Length, 6);
            foreach (int k in indices.Distinct())
            {
                float south = -centre[k].y / ArenaView.GroundSquash;
                float delta = shape[k].y * Mathf.Max(life[k].w, end[k].x);
                Assert.That(south + delta, Is.InRange(8.99999f, 10.00001f));
            }
        }
    }
}
