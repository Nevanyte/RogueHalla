using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedWickOracleTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static object Sites(RegionRelief scene) =>
            typeof(RegionRelief).GetProperty("GlowSites", Hidden).GetValue(scene);
        static void Track(RegionRelief scene, string key, MeshRenderer owner, Vector3 foot, Quaternion turn, Vector3 scale) =>
            typeof(RegionRelief).GetMethod("TrackGlowSite", Hidden).Invoke(scene, new object[] { key, owner, foot, turn, scale });

        [Test]
        public void ReliefReplacesLegacyLanternsByTheTwoBraziersOnOneGate()
        {
            var hook = typeof(AccentLights).GetMethod("UseRelief", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(hook, "A relief scene must own the locations of its light sources.");
            var go = new GameObject("Relief gate test");
            var lights = new AccentLights();
            try
            {
                var renderer = go.AddComponent<MeshRenderer>();
                var scene = new RegionRelief();
                Track(scene, "Grand/Gate_N_Dressing", renderer, new Vector3(90, -90 * .78f, 0),
                    Quaternion.identity, Vector3.one);
                lights.Planner.AddLantern(100, 120, 1.8f);
                lights.Planner.AddTempleLamp(101, 120, 1.8f);
                for (int refresh = 0; refresh < 2; refresh++)
                {
                    hook.Invoke(lights, new object[] { scene });
                    var rows = lights.Planner.Clusters;
                    Assert.AreEqual(2, rows.Count);
                    Assert.That(rows[0].X, Is.EqualTo(87.5f).Within(.001f));
                    Assert.That(rows[1].X, Is.EqualTo(92.5f).Within(.001f));
                    Assert.That(rows[0].Y, Is.EqualTo(72.5f).Within(.001f));
                    Assert.That(rows[1].Lift, Is.EqualTo(2.60f).Within(.001f));
                }
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}

