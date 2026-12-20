using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedCurrentsTests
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

        [TestCase("Relief/Landscape")]
        [TestCase("Shaders/RhSurfaceStroke")]
        public void GroundAndFlightCompileForWebGL(string path)
        {
            var shader = Resources.Load<Shader>(path);
            Assert.IsNotNull(shader);
            var compiler = typeof(RegionShaderWebCompileEditModeTests).GetMethod(
                "FragmentErrorsOnWeb", BindingFlags.NonPublic | BindingFlags.Static);
            var keywords = path.Contains("Stroke")
                ? Enumerable.Range(0, 4).Select(i => "USE_SHAPE_LIGHT_TYPE_" + i).ToArray()
                : Array.Empty<string>();
            var errors = (string[])compiler.Invoke(null, new object[] { shader, keywords });
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void AOneTileBankStopsEvenOverlappingWakes()
        {
            Create(Pool);
            Push(10.97f, 10.5f); Push(10.43f, 10.8f);
            Tick();
            float peak = 0;
            for (int i = 0; i < 38; i++)
            {
                Tick();
                var a = Heights;
                peak = Mathf.Max(peak, Mathf.Abs(a[53 * 100 + 46]));
                Assert.IsTrue(a.All(z => z >= -1 && z <= 1));
                for (int j = 0; j < a.Length; j++)
                    if (j % 100 >= 55 && a[j] != 0) Assert.Fail("A dry bank crossed at " + j);
            }
            Assert.Greater(peak, .01f, "Pressure must propagate beyond the entering boot.");
        }

        [Test]
        public void ACornerCannotSeedADisconnectedPool()
        {
            Create((x, y) => (x < 352) == (y < 352) ? SurfaceKind.Bog : SurfaceKind.Grass);
            Push(10.99f, 10.99f);
            for (int i = 0; i < 11; i++) Tick();
            var a = Heights;
            Assert.That(a.Any(x => x != 0));
            for (int k = 0; k < a.Length; k++)
                if (k % 100 >= 55 && k / 100 >= 55 && a[k] != 0) Assert.Fail("Diagonal wave leak");
        }

        [TestCase(24)]
        [TestCase(48)]
        [TestCase(120)]
        public void NoUploadBeforeEntryOrAfterSettlingAndBoundedWorkDuringPlay(int hz)
        {
            Create(Pool);
            Tick(); Assert.IsNull(Get("_sheet"));
            Push(10.47f, 10.3f);
            for (int i = 0; i < hz; i++) Tick(1f / hz);
            Assert.That(Count("Advances"), Is.InRange(23, 24));
            Assert.LessOrEqual(Count("Uploads"), 24);
            var texture = (Texture2D)Get("_sheet");
            Assert.AreEqual(100 * 100 * 4, texture.GetRawTextureData<byte>().Length);
            Assert.AreEqual(texture, Shader.GetGlobalTexture("_RhWakeSheet"));
            var rest = Heights.Select(v => v*v).Sum();
            for (int i = 0; i < hz; i++) Tick(1f / hz);
            Assert.Less(Heights.Select(v => v*v).Sum(), rest);
            for (int i = 0; i < hz; i++) Tick(1f / hz);
            int uploads = Count("Uploads");
            Assert.AreEqual(0, Shader.GetGlobalVector("_RhWakeRect").w);
            for (int i = 0; i < hz; i++) Tick(1f / hz);
            Assert.AreEqual(uploads, Count("Uploads"));
        }

        [Test]
        public void FollowingAPanRetainsWorldPositionAndACutEmptiesThePatch()
        {
            Create(Pool);
            Push(9.1f, 10.1f); Tick();
            var before = (float[])Heights.Clone();
            Tick(1f / 24, 12.4f, 9.5f);
            var previous = (float[])Get("_previous");
            Assert.AreEqual(before[50*100 + 45], previous[55*100 + 35]);
            Assert.AreNotEqual(0, previous[55*100 + 35]);
            Tick(1f / 24, 66.5f, 91);
            Assert.AreEqual(0, Shader.GetGlobalVector("_RhWakeRect").w);
            Assert.That(Heights.All(v => v == 0));
            Push(66, 91); Tick(1f / 24, 66.5f, 91);
            Assert.Greater(Shader.GetGlobalVector("_RhWakeRect").w, 0);
            Tick(.4f, 66.5f, 91);
            Assert.AreEqual(0, Shader.GetGlobalVector("_RhWakeRect").w);
        }

        [Test]
        public void WaveQualityStopsAContactAlreadyOnTheWater()
        {
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.NonPublic | BindingFlags.Static);
            bool original = (bool)mode.GetValue(null);
            SurfaceFx fx = null;
            var group = new GameObject("Water quality");
            float now = 0;
            int stamp = 0;
            try
            {
                mode.SetValue(null, true);
                AtmosphereQuality.SetUrl("?fx.footsteps=0");
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, false);
                fx = new SurfaceFx(group.transform, (x, y) => SurfaceKind.ShallowWater)
                    { Clock = () => now, FrameStamp = () => stamp };
                void Travel()
                {
                    for (int i = 0; i < 25; i++)
                    {
                        stamp++; now += 1f / 30;
                        fx.Note(7, stamp * 4f, 288, Roguehalla.Net.ActorKind.Player, true, false, 1.74f, false, 0, 0);
                        fx.Tick(1f / 30);
                    }
                }
                Travel();
                Assert.Greater(fx.RipplesEmitted, 0);
                if (!Resources.Load<Shader>("Shaders/RhSurfaceStroke").isSupported) return;
                Assert.Greater(Shader.GetGlobalVector("_RhWakeRect").w, 0);
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, true);
                Travel();
                Assert.AreEqual(0, Shader.GetGlobalVector("_RhWakeRect").w);
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, false);
                Travel();
                Assert.Greater(Shader.GetGlobalVector("_RhWakeRect").w, 0);
                fx.Reset();
                Assert.AreEqual(0, Shader.GetGlobalVector("_RhWakeRect").w);
                AtmosphereQuality.SetUrl("?fx.footsteps=0&fx.ripples=0&fx.glisten=0");
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.Low, false);
                Travel();
                Assert.AreEqual(0, Shader.GetGlobalVector("_RhWakeRect").w);
            }
            finally
            {
                mode.SetValue(null, original);
                fx?.Dispose();
                if (group) UnityEngine.Object.DestroyImmediate(group);
                AtmosphereQuality.SetUrl("");
                AtmosphereQuality.RefreshFromSettings();
            }
        }

        [Test]
        public void RoomCurrentsDoNotRequireAHalfFloatTexture()
        {
            const int width = 24, height = 20;
            var terrain = new byte[width * height];
            var tiles = new byte[width * height];
            var region = Enumerable.Repeat((byte)RegionId.Fire, width * height).ToArray();
            for (int j = 2; j < height - 2; j++) terrain[j * width + 7] = (byte)TerrainKind.Lava;
            var map = new MapBlob(width, height, tiles, terrain, region, MapBlob.GroundTerrainAll);
            var trace = typeof(RegionGround).Assembly.GetType("Roguehalla.Client.StormBoundCurrent", true);
            var method = trace.GetMethod("ReliefMap", BindingFlags.Static | BindingFlags.NonPublic);
            object[] args = { map, PlagueGround.Build(map), terrain, Vector4.zero };
            var painted = (Texture2D)method.Invoke(null, args);
            try
            {
                Assert.IsTrue(painted);
                Assert.AreEqual(TextureFormat.RGBA32, painted.format);
                Assert.AreEqual(TextureWrapMode.Clamp, painted.wrapMode);
                var domain = (Vector4)args[3];
                Assert.AreEqual(1, domain.x * painted.width, .000001);
                Assert.AreEqual(1, domain.y * painted.height, .000001);
            }
            finally { if (painted) UnityEngine.Object.DestroyImmediate(painted); }
        }

        [Test]
        public void DryAndInvalidContactsHaveNoVisiblePressure()
        {
            Create(Pool);
            Push(11.5f,10); Push(float.NaN, 10);
            Tick();
            Assert.AreEqual(0, Count("Uploads"));
            Assert.AreEqual(0, Count("Advances"));
            Push(10, 10);
            Tick(.18f);
            Assert.AreEqual(3, Count("Advances"));
            Assert.AreEqual(1, Count("Uploads"));
        }
    }
}
