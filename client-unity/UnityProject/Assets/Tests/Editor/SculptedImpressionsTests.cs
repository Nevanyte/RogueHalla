using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedImpressionsTests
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

        [TestCase(SurfaceKind.Grass, false)]
        [TestCase(SurfaceKind.Sand, true)]
        [TestCase(SurfaceKind.Mud, true)]
        [TestCase(SurfaceKind.ShallowWater, true)]
        [TestCase(SurfaceKind.Bog, true)]
        public void ContactsHaveBoundedTravelAndKeepTheSameTwoBatches(SurfaceKind kind, bool ballistic)
        {
            const float top = 288, bottom = 320;
            Create((x, y) => y >= top && y < bottom ? kind : SurfaceKind.TempleFloor);
            Advance(50, 1, 304);
            Assert.Greater(fx.PrintsEmitted + fx.RipplesEmitted, 0);
            if (!Resources.Load<Shader>("Shaders/RhSurfaceStroke").isSupported || Camera.main != null) return;
            var surfaces = Batches();
            Assert.AreEqual(2, surfaces.Length);
            var visible = surfaces.Single(b => b.enabled);
            var mesh = visible.GetComponent<MeshFilter>().sharedMesh;
            Assert.LessOrEqual(mesh.vertexCount, 128 * 72);
            var centre = mesh.vertices;
            var shape = new List<Vector3>(); mesh.GetUVs(0, shape);
            var life = new List<Vector4>(); mesh.GetUVs(1, life);
            var end = new List<Vector2>(); mesh.GetUVs(2, end);
            var travel = new List<Vector4>(); mesh.GetUVs(3, travel);
            var moving = 0;
            foreach (int k in mesh.triangles.Distinct())
            {
                var v = travel[k];
                if (v.w == 0) continue;
                moving++;
                if (v.w > 0)
                {
                    Assert.IsTrue(ballistic);
                    Assert.That(v.z, Is.EqualTo(9.81f * v.w * v.w / 8f).Within(.0001f));
                    Assert.That(v.w, Is.InRange(.06f, .55f));
                }
                for (int j = 0; j <= 24; j++)
                {
                    float u = j / 24f;
                    float drift = v.w < 0 ? 1 - Mathf.Pow(2, -7 * u) * Mathf.Cos(2 * Mathf.PI * u) : u;
                    float extent = Mathf.Max(life[k].w, end[k].x);
                    float y = -centre[k].y / ArenaView.GroundSquash + (shape[k].y + drift * v.y) * extent;
                    if (!(y >= 8.9999f && y <= 10.0001f)) Assert.Fail("A reaction crossed the bank.");
                }
            }
            Assert.Greater(moving, 0);
            var material = visible.sharedMaterial;
            Assert.AreEqual(1f, material.GetFloat("_RhGroundMotion"));
            AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, true);
            Assert.AreEqual(0f, material.GetFloat("_RhGroundMotion"));
            fx.Reset();
            Assert.AreEqual(0, fx.Fluids.Live(now) + fx.Tracks.Live(now));
            Assert.IsTrue(surfaces.All(r => !r.enabled));
        }

        [Test]
        public void AnUnmovingActorDoesNotKeepThrowingSand()
        {
            Create((x, y) => SurfaceKind.Sand);
            Advance(24);
            int count = fx.PrintsEmitted;
            Assert.Greater(count, 0);
            for (int i = 0; i < 250; i++)
            {
                frame++; now += .05f;
                fx.Note(2, 24 * 8.5f, 300, ActorKind.Player, false, false, 1.6f, false, 0, 0);
                fx.Tick(.05f);
            }
            Assert.AreEqual(count, fx.PrintsEmitted);
            Assert.AreEqual(0, fx.Tracks.Live(now));
        }
    }
}
