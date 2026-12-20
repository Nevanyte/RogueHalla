using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedImpressionsOracleTests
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
        public void SandCarriesASeparateShortFlightAboveTheSettledSole()
        {
            Create((x, y) => SurfaceKind.Sand);
            Advance(8);
            Assert.Greater(fx.PrintsEmitted, 0);
            if (!Resources.Load<Shader>("Shaders/RhSurfaceStroke").isSupported)
            {
                var batch = typeof(SurfaceFx).Assembly.GetType("Roguehalla.Client.SurfaceStrokeBatch", true);
                var vertex = batch.GetNestedType("Vertex", BindingFlags.NonPublic);
                Assert.That(vertex.GetField("Motion"), Is.Not.Null, "The packed contact data needs a motion channel.");
                return;
            }
            var tracks = Batches().Single(r => r.sortingOrder == SurfaceFx.TrackSortingOrder);
            var mesh = tracks.GetComponent<MeshFilter>().sharedMesh;
            var flight = new List<Vector4>();
            mesh.GetUVs(3, flight);
            Assert.That(flight.Any(p => p.z > .025f && p.w > 0 && p.w < .5f), Is.True,
                "Short sand arcs need a peak height and a landing time independent of the ten-second print.");
        }
    }
}
