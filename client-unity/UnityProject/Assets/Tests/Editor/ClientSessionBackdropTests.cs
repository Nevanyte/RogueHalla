using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>P-CLIENT-SESSION-1: hiding the launch backdrop frees what its world made, and the light switches survive.</summary>
    public sealed class ClientSessionBackdropTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        // Assets an ArenaView creates for itself, outside its game objects' hierarchy.
        static int WorldAssets() =>
            Resources.FindObjectsOfTypeAll<Material>().Count(m => m.name == "SurfaceFx" || m.name == "Surface relief strokes" || m.name == "Roguehalla / vision fog") +
            Resources.FindObjectsOfTypeAll<Mesh>().Count(m => m.name == "Prints" || m.name == "Ripples and wakes" || m.name == "Vision fog quad") +
            Resources.FindObjectsOfTypeAll<Texture2D>().Count(t => t.name == "Vision fog (alpha = amount)");

        [Test]
        public void EachHideReleasesTheWorldsAssetsAndKeepsTheLightSwitches()
        {
            var made = new List<ArenaView>();
            var camera = new GameObject("Backdrop camera", typeof(Camera)).GetComponent<Camera>();
            camera.orthographic = true;
            var host = new GameObject("Backdrop host");
            var switches = Shader.GetGlobalVector("_RhSwitch");
            try
            {
                ShowcaseSprites.Initialize();
                var backdrop = host.AddComponent<LaunchBackdrop>();
                backdrop.Initialize(camera, null);
                typeof(LaunchBackdrop).GetField("ArenaAdded", Hidden).SetValue(backdrop, new Action<ArenaView>(a =>
                {
                    made.Add(a);
                    if (typeof(ArenaView).GetField("_actors", Hidden).GetValue(a) == null)
                        typeof(ArenaView).GetMethod("Awake", Hidden).Invoke(a, null);
                }));
                int before = WorldAssets();
                var match = new Vector4(1, 1, 0, 1);

                for (int round = 1; round <= 2; round++)
                {
                    backdrop.SetVisible(true);
                    for (int i = 0; i < 5; i++) typeof(LaunchBackdrop).GetMethod("LateUpdate", Hidden).Invoke(backdrop, null);
                    Assert.That(made.Count, Is.EqualTo(round), "set-up: a world was built");
                    Assert.That(WorldAssets(), Is.GreaterThan(before), "set-up: the world owns assets");
                    Shader.SetGlobalVector("_RhSwitch", match);
                    backdrop.SetVisible(false);
                    Assert.That(WorldAssets(), Is.EqualTo(before), "assets left after hide " + round);
                    Assert.That(Shader.GetGlobalVector("_RhSwitch"), Is.EqualTo(match), "the light switches were cleared");
                }
            }
            finally
            {
                foreach (var arena in made) if (arena != null) arena.ReleasePresentation();
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(camera.gameObject);
                Shader.SetGlobalVector("_RhSwitch", switches);
            }
        }
    }
}
