using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedShallowsTests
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

        [TestCase(SurfaceKind.ShallowWater, false)]
        [TestCase(SurfaceKind.ShallowWater, true)]
        [TestCase(SurfaceKind.Bog, false)]
        [TestCase(SurfaceKind.Bog, true)]
        public void AStillPrintFadesInTheDryBatchAndHasNoDynamicRipple(SurfaceKind kind, bool calm)
        {
            AtmosphereQuality.ApplyPreset(calm ? ShowcaseQuality.High : ShowcaseQuality.Low, calm);
            Create((x, y) => kind);
            Advance(30);
            Assert.Greater(fx.PrintsEmitted, 1);
            Assert.Zero(fx.RipplesEmitted);
            Assert.Zero(fx.Fluids.Live(now));
            Assert.AreEqual(1, Batches().Count(r => r.enabled));
            Assert.AreEqual(SurfaceFx.TrackSortingOrder, Batches().Single(r => r.enabled).sortingOrder);
            now += 2.1f;
            fx.Tick(.016f);
            Assert.Zero(fx.Tracks.Live(now));
            Assert.False(Batches().Any(r => r.enabled));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ClassicAndDisabledTracksStayClear(bool sculpted)
        {
            if (sculpted) AtmosphereQuality.SetUrl("?fx.tracks=0&fx.footsteps=0");
            AtmosphereQuality.ApplyPreset(ShowcaseQuality.Low, false);
            Create((x, y) => SurfaceKind.Bog, sculpted);
            Advance(25);
            Assert.Zero(fx.PrintsEmitted + fx.RipplesEmitted);
            Assert.Zero(fx.Tracks.Live(now) + fx.Fluids.Live(now));
        }

        [Test]
        public void StillSurfaceToHighUsesOnlyTheNormalWakeAfterTheSwitch()
        {
            AtmosphereQuality.ApplyPreset(ShowcaseQuality.Low, false);
            Create((x, y) => SurfaceKind.ShallowWater);
            Advance(27);
            int marks = fx.PrintsEmitted;
            Assert.Greater(marks, 0);
            AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, false);
            Advance(37);
            Assert.Greater(fx.RipplesEmitted, 0);
            Assert.AreEqual(marks, fx.PrintsEmitted);
            Assert.Zero(fx.Tracks.Live(now));
        }
    }
}
