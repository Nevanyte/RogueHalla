using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedLampsTests
    {
        const BindingFlags All = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const int Width = LightShadowAtlas.Slots * LightShadowAtlas.Size;
        const int Size = LightShadowAtlas.Size;
        static readonly Type Lamp = typeof(SpriteActorPresenter).Assembly.GetType("Roguehalla.Client.LampInk", true);
        static int Read(LightShadowAtlas a, string name) => (int)typeof(LightShadowAtlas).GetProperty(name, All).GetValue(a);

        [TestCase(0f, 1f)]
        [TestCase(.75f, 1.6f)]
        [TestCase(1f, 2f)]
        [TestCase(1.5f, 4f)]
        [TestCase(1.999999f, 7.08f)]
        [TestCase(2.01f, 7.08f)]
        public void SidewaysElevationAndHorizonHaveFiniteExtent(float height, float expected)
        {
            var ray = Lamp.GetMethod("FloorRay", All);
            foreach (Vector2 axis in new[] { Vector2.up, Vector2.left, new Vector2(.6f, -.8f) })
            {
                Vector2 end = (Vector2)ray.Invoke(null, new object[] { axis, height, new Vector4(83, 24, 2, 6) });
                Assert.Less(Vector2.Distance(expected * axis, end), .00015f);
            }
        }

        [Test]
        public void OnlyTheGroundReceivesTheGreenChannelInTheExistingWallFetch()
        {
            string Code(string name) => Regex.Replace(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", name)), @"\s", "");
            string source = Code("Relief/SculptedLight.hlsl");
            StringAssert.Contains("if(shadowAmount>.99)", source);
            StringAssert.Contains("SculptedLights(float3(t,0.),lampNormal,gloss,1.,", Code("Relief/Landscape.shader"));
            StringAssert.Contains("SculptedLights(i.lightPoint,sn,.073,.88", Code("Sculpture/Figure.shader"));
            StringAssert.Contains("sn,gloss,.86,ld,ls", Code("Relief/Stone.shader"));
            StringAssert.Contains("wake*wetBloom", Code("Relief/Landscape.shader"));
            Assert.AreEqual(1, Regex.Matches(source, "SAMPLE_TEXTURE2D_LOD\\(_RhShadowAtlas").Count);
            StringAssert.Contains("lp.w/.78", source);
            StringAssert.Contains("CastIntoLights", File.ReadAllText(Path.Combine(Application.dataPath, "Scripts/View/ArenaView.Camera.cs")));
        }

        [Test]
        public void WallBindingRejectsBareSlotsAndReassignedLights()
        {
            var saved = Shader.GetGlobalTexture("_RhShadowAtlas");
            float prior = Shader.GetGlobalFloat("_RhLampInk");
            var walls = new WallSdf(new byte[1024], 32, 32);
            var atlas = new LightShadowAtlas();
            try
            {
                var at = new Vector4(10, 16, 1, 6);
                var fits = typeof(LightShadowAtlas).GetMethod("Matches", All);
                bool Accept(int n, Vector4 p) => (bool)fits.Invoke(atlas, new object[] { n, p });
                atlas.SetWalls(walls);
                atlas.Request(3, at.x, at.y, 6f / ArenaView.GroundSquash);
                Assert.False(Accept(3, at));
                atlas.Tick();
                Assert.True(Accept(3, at));
                Assert.False(Accept(-1, at));
                Assert.False(Accept(LightShadowAtlas.Slots, at));
                Assert.False(Accept(2, at));
                Assert.False(Accept(3, new Vector4(10, 16, 1, 5)));
                Assert.False(Accept(3, new Vector4(10, 15, 1, 6)));
                atlas.Release(3);
                Assert.False(Accept(3, at));
            }
            finally
            {
                atlas.Dispose(); walls.Dispose();
                Shader.SetGlobalTexture("_RhShadowAtlas", saved);
                Shader.SetGlobalFloat("_RhLampInk", prior);
            }
        }

        [Test]
        public void AVisibleMovingRigInterruptsItsOwnLampsAndClearsOnExit()
        {
            var saved = Shader.GetGlobalTexture("_RhShadowAtlas");
            float prior = Shader.GetGlobalFloat("_RhLampInk");
            var settings = typeof(ShowcaseSettings).GetField("_current", All);
            var old = settings.GetValue(null);
            var original = AtmosphereShadows.Field;
            var root = new GameObject("Lamp audience");
            var helper = new GameObject("Offline switches");
            helper.SetActive(false);
            var prefs = helper.AddComponent<ShowcaseSettings>();
            var wall = new WallSdf(new byte[1024], 32, 32);
            var atlas = new LightShadowAtlas();
            var actors = new SpriteActorPresenter(root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            var priorClock = SpriteActorPresenter.FadeClock;
            float now = 10;
            try
            {
                SpriteActorPresenter.FadeClock = () => now;
                settings.SetValue(null, prefs);
                var reduced = typeof(ShowcaseSettings).GetField("_reducedMotion", All);
                reduced.SetValue(prefs, false);
                AtmosphereQuality.SetUrl("");
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, false);
                var field = new RegionField();
                byte[] terrain = new byte[32 * 32];
                for (int i = 0; i < terrain.Length; i++) terrain[i] = 1;
                field.Build(terrain, 32, 32);
                AtmosphereShadows.Field = field;
                actors.EnableSculpture();
                atlas.SetWalls(wall);
                LocalLightField.ClearView();
                LocalLightField.Begin(12);
                for (int k = 0; k < 3; k++)
                {
                    float x = k == 0 ? 14f : k == 1 ? 18f : 31f;
                    atlas.Request(k, x, 16f, 6f / ArenaView.GroundSquash);
                    atlas.Tick();
                    LocalLightField.Add(x, 16, 1.4f, 6f, 2, 1, .8f, k + 1, k);
                }
                // Unslotted moving flashes cannot accidentally use an earlier page.
                LocalLightField.Add(16, 16, 1, 4, 8, 8, 8, 1, -1);
                var shader = typeof(SpriteActorPresenter).GetMethod("CastIntoLights", All);
                void Update(bool peek = false) => shader.Invoke(actors, new object[] { atlas, peek });
                int Count() => Read(atlas, "LampCasts");
                int Writes() => Read(atlas, "LampUploads");
                void Pose(int n, int count)
                {
                    now += 1f / 30;
                    actors.Begin();
                    for (uint i = 1; i <= count; i++)
                        actors.Present(i, 16 * 32 + i, 15 * 32 + n + i, .1f * n, 83, FactionId.Frost,
                            ActorStatus.Alive, WeaponId.Shield, ActorKind.Player, null, 0, 0, i == 1);
                    actors.End(1f / 30);
                }
                Pose(0, 1);
                Update();
                if (!SystemInfo.SupportsTextureFormat(TextureFormat.RG16))
                {
                    Assert.AreEqual(0, Writes());
                    Assert.AreSame(atlas.Texture, Shader.GetGlobalTexture("_RhShadowAtlas"));
                    return;
                }
                Assert.AreEqual(2, Count());
                Assert.AreEqual(1, Writes());
                var page = (Texture2D)Shader.GetGlobalTexture("_RhShadowAtlas");
                Assert.AreEqual(TextureFormat.RG16, page.format);
                Assert.AreEqual(Width * Size * 2, page.GetRawTextureData().Length);
                byte[] ground = atlas.Texture.GetRawTextureData();
                byte[] first = page.GetRawTextureData();
                int[] sums = new int[5];
                for (int i = 0; i < ground.Length; i++)
                {
                    Assert.AreEqual(ground[i], first[i * 2]);
                    int slot = (i % Width) / Size;
                    int y = i / Width;
                    int x = i % Size;
                    int ink = first[2 * i + 1];
                    sums[slot] += ink;
                    if (x == 0 || x == Size - 1 || y == 0 || y == Size - 1) Assert.AreEqual(0, ink);
                    if (slot == 0 && x < Size / 2 - 2 || slot == 1 && x > Size / 2 + 2)
                        Assert.AreEqual(0, ink, "Each pose falls away from its own light.");
                }
                Assert.Greater(sums[0], 255);
                Assert.Greater(sums[1], 255);
                Assert.AreEqual(0, sums[2] + sums[3] + sums[4]);
                Pose(41, 1);
                Update();
                Assert.AreSame(page, Shader.GetGlobalTexture("_RhShadowAtlas"));
                byte[] moved = page.GetRawTextureData();
                int changed = 0;
                for (int i = 1; i < moved.Length; i += 2) if (first[i] != moved[i]) changed++;
                Assert.Greater(changed, 6);
                Pose(42, 16);
                Update();
                Assert.LessOrEqual(Count(), 12);
                Assert.Greater(Count(), 2);
                Assert.AreEqual(3, Writes());
                Update(true);
                Assert.AreEqual(0, Count());
                Assert.AreSame(atlas.Texture, Shader.GetGlobalTexture("_RhShadowAtlas"));
                reduced.SetValue(prefs, true);
                Update();
                Assert.AreEqual(0, Count());
                reduced.SetValue(prefs, false);
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, true);
                Update();
                Assert.AreEqual(0, Count());
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.Medium, false);
                Update();
                Assert.AreEqual(0, Count());
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.Low, false);
                Update();
                Assert.AreEqual(0, Count());
                Assert.AreEqual(3, Writes());
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, false);
                Pose(43, 1);
                Update();
                Assert.AreEqual(2, Count());
                Pose(44, 0);
                Update();
                Assert.AreEqual(0, Count());
                Assert.AreEqual(4, Writes());
                Assert.AreEqual(0, Shader.GetGlobalFloat("_RhLampInk"));
                Assert.AreSame(atlas.Texture, Shader.GetGlobalTexture("_RhShadowAtlas"));
                CollectionAssert.AreEqual(ground, atlas.Texture.GetRawTextureData());
            }
            finally
            {
                LocalLightField.Clear(); LocalLightField.ClearView();
                actors.DisposeSculpture(); atlas.Dispose(); wall.Dispose();
                SpriteActorPresenter.FadeClock = priorClock;
                settings.SetValue(null, old);
                AtmosphereShadows.Field = original;
                AtmosphereQuality.SetUrl(""); AtmosphereQuality.RefreshFromSettings();
                Shader.SetGlobalTexture("_RhShadowAtlas", saved);
                Shader.SetGlobalFloat("_RhLampInk", prior);
                Object.DestroyImmediate(root); Object.DestroyImmediate(helper);
            }
        }
    }
}
