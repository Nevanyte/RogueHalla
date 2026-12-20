using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Public delivered steps should feed the relief mesh and the existing capacity ledger together.</summary>
    public sealed class SculptedFootprintsOracleTests
    {
        [TestCase(SurfaceKind.Sand)]
        [TestCase(SurfaceKind.Snow)]
        [TestCase(SurfaceKind.Bog)]
        [TestCase(SurfaceKind.ShallowWater)]
        public void ADeliveredSurfaceMakesBoundedReliefWithoutDoubleDrawing(SurfaceKind surface)
        {
            var shader = Resources.Load<Shader>("Shaders/RhSurfaceStroke");
            Assert.IsNotNull(shader, "The sculpted print and wake material must travel with the client");
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.IsTrue(shader.isSupported);
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            bool original = (bool)mode.GetValue(null);
            SurfaceFx fx = null;
            var go = new GameObject("Relief and base mark budget");
            try
            {
                mode.SetValue(null, true);
                AtmosphereQuality.SetUrl("?fx.footsteps=0");
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, false);
                float time = 0;
                int frame = 0;
                fx = new SurfaceFx(go.transform, (x, y) => surface)
                    { Clock = () => time, FrameStamp = () => frame };
                bool wet = surface == SurfaceKind.Bog || surface == SurfaceKind.ShallowWater;
                var pool = wet ? fx.Fluids : fx.Tracks;
                pool.SetCap(13);
                for (frame = 1; frame <= 80; frame++)
                {
                    time += .05f;
                    fx.Note(2, frame * 8.5f, 0, ActorKind.Player, false, false, 1.6f, false, 0, 0);
                    fx.Tick(.05f);
                    Assert.LessOrEqual(pool.Live(time), 13);
                }
                Assert.Greater(pool.Added, 0);
                Assert.Greater(pool.Live(time), 0);
                var strokes = go.GetComponentsInChildren<MeshRenderer>()
                    .Where(r => r.sharedMaterial != null && r.sharedMaterial.shader == shader).ToArray();
                if (shader.isSupported)
                {
                    Assert.AreEqual(2, strokes.Length, "One persistent batch per channel");
                    Assert.IsTrue(strokes.All(r => r.GetComponent<MeshFilter>().sharedMesh.vertexCount > 8));
                    if (Camera.main == null)
                    {
                        Assert.IsTrue(strokes.Any(r => r.enabled &&
                            r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) > 6));
                        if (!wet) Assert.IsFalse(go.transform.Find("Prints").GetComponent<MeshRenderer>().enabled);
                    }
                }
                time += 15;
                fx.Tick(.05f);
                Assert.AreEqual(0, pool.Live(time));
                Assert.IsFalse(strokes.Any(r => r.enabled));
            }
            finally
            {
                mode.SetValue(null, original);
                fx?.Dispose();
                if (go) Object.DestroyImmediate(go);
                AtmosphereQuality.SetUrl("");
                AtmosphereQuality.RefreshFromSettings();
            }
        }
    }
}
