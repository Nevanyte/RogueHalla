using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedShallowsOracleTests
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
            root = new GameObject("Still water impressions");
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
        public void WalkingThroughStillWaterLeavesAStationaryWashWithoutCreatingARipple()
        {
            AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, true);
            Create((x, y) => SurfaceKind.ShallowWater);
            Advance(30);
            Assert.Zero(fx.Fluids.Live(now));
            Assert.Zero(fx.RipplesEmitted);
            Assert.Greater(fx.Tracks.Live(now), 0, "Keep foot contact visible with motion off.");
            Assert.IsTrue(Batches().Any(r => r.enabled && r.sortingOrder == SurfaceFx.TrackSortingOrder));
        }
    }
}
