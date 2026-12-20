using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedWickTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static object Sites(RegionRelief scene) =>
            typeof(RegionRelief).GetProperty("GlowSites", Hidden).GetValue(scene);
        static void Track(RegionRelief scene, string key, MeshRenderer owner, Vector3 foot, Quaternion turn, Vector3 scale) =>
            typeof(RegionRelief).GetMethod("TrackGlowSite", Hidden).Invoke(scene, new object[] { key, owner, foot, turn, scale });

        [Test]
        public void MirroredSocketMatchesThePlacedMeshAndStopsWhenHidden()
        {
            var go = new GameObject("Relief glow test");
            try
            {
                var renderer = go.AddComponent<MeshRenderer>();
                var scene = new RegionRelief();
                Track(scene, "Prop/sent.lantern", renderer, new Vector3(10, -20 * .78f, 0),
                    Quaternion.Euler(0, -90, 0), new Vector3(-2, 2, 2));
                var list = (IList)Sites(scene);
                Assert.AreEqual(1, list.Count);
                object site = list[0];
                var type = site.GetType();
                var tile = (Vector2)type.GetField("Tile", Hidden).GetValue(site);
                var lift = (float)type.GetField("Lift", Hidden).GetValue(site);
                Assert.That(tile.x, Is.EqualTo(9.932f).Within(.001f));
                Assert.That(tile.y, Is.EqualTo(20.134f).Within(.001f));
                Assert.That(lift, Is.EqualTo(2.512f).Within(.001f));
                var planner = new AccentLightPlanner();
                typeof(AccentLightPlanner).GetMethod("AddReliefLamp", Hidden).Invoke(planner, new[] { site });
                var result = new int[2];
                Assert.AreEqual(1, planner.Select(9, 19, 11, 21, 6, 2, result));
                renderer.enabled = false;
                Assert.AreEqual(0, planner.Select(9, 19, 11, 21, 6, 2, result));
                renderer.enabled = true;
                Assert.AreEqual(0, planner.Select(90, 90, 91, 91, 6, 2, result));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void VentAndSunDriftDoNotCreatePointLights()
        {
            var go = new GameObject("Non-lamp test");
            try
            {
                var renderer = go.AddComponent<MeshRenderer>();
                var scene = new RegionRelief();
                Track(scene, "Prop/fire.vent", renderer, Vector3.zero, Quaternion.identity, Vector3.one);
                Track(scene, "Sanctum/Light", renderer, Vector3.zero, Quaternion.identity, Vector3.one);
                Assert.AreEqual(0, ((IList)Sites(scene)).Count);
                Track(scene, "Grand/Gate_N_Dressing", renderer, Vector3.zero, Quaternion.identity, Vector3.one);
                Assert.AreEqual(2, ((IList)Sites(scene)).Count);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [TestCase("Gap/SentencedCandelabrum", .79f, false)]
        [TestCase("Prop/sent.lantern", 1.256f, false)]
        [TestCase("Prop/temple.brazier", 1.11f, true)]
        [TestCase("Prop/temple.lamp", 1.20f, true)]
        [TestCase("Prop/col.torch", .94f, true)]
        public void AStillCameraDropsHiddenLampsAndPicksThemBackUp(string name, float height, bool gold)
        {
            var go = new GameObject("Stationary lamp");
            var lights = new AccentLights();
            try
            {
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, false);
                lights.Initialize(go.transform);
                var owner = go.AddComponent<MeshRenderer>();
                var scene = new RegionRelief();
                Track(scene, name, owner, new Vector3(10, -20 * .78f, 0), Quaternion.identity, Vector3.one);
                lights.UseRelief(scene);
                Assert.AreEqual(1, lights.Planner.Count);
                var entry = lights.Planner.Clusters[0];
                Assert.That(entry.Lift, Is.EqualTo(height).Within(.002f));
                Assert.AreEqual(gold, entry.TempleLamp);
                void Tick()
                {
                    LocalLightField.Begin(12);
                    lights.Tick(10, 20, 3, 3, .35f, .5f);
                }
                Tick();
                Assert.AreEqual(1, lights.ActiveCount);
                owner.forceRenderingOff = true;
                Tick();
                Assert.Zero(lights.ActiveCount);
                owner.forceRenderingOff = false;
                Tick();
                Assert.AreEqual(1, lights.ActiveCount);
                lights.UseRelief(new RegionRelief());
                Assert.Zero(lights.ActiveCount);
                Assert.Zero(lights.Planner.Count);
            }
            finally
            {
                lights.Dispose(); Object.DestroyImmediate(go);
                LocalLightField.Clear(); AtmosphereQuality.RefreshFromSettings();
            }
        }
    }
}
