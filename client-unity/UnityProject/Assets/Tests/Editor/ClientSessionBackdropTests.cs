using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using TMPro;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>P-CLIENT-SESSION-1: the launch backdrop's world is freed when hidden and never takes anything from a live match.</summary>
    public sealed class ClientSessionBackdropTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        // Assets an ArenaView creates for itself, outside its game objects' hierarchy.
        static int WorldAssets() =>
            Resources.FindObjectsOfTypeAll<Material>().Count(m => m.name == "SurfaceFx" || m.name == "Surface relief strokes" || m.name == "Roguehalla / vision fog") +
            Resources.FindObjectsOfTypeAll<Mesh>().Count(m => m.name == "Prints" || m.name == "Ripples and wakes" || m.name == "Vision fog quad") +
            Resources.FindObjectsOfTypeAll<Texture2D>().Count(t => t.name == "Vision fog (alpha = amount)");

        [Test]
        public void ReleasingOneAtmosphereKeepsTheOthersParticleTextures()
        {
            var hosts = new[] { new GameObject("Match atmosphere"), new GameObject("Backdrop atmosphere") };
            var live = new[] { new AtmosphereParticles(), new AtmosphereParticles() };
            try
            {
                ShowcaseSprites.Initialize();
                var materials = new Material[2];
                for (int i = 0; i < 2; i++)
                {
                    live[i].Initialize(hosts[i].transform);
                    var bank = ((Array)typeof(AtmosphereParticles).GetField("_banks", Hidden).GetValue(live[i])).GetValue(0);
                    materials[i] = (Material)typeof(AtmosphereParticles).GetMethod("BankMaterial", Hidden).Invoke(live[i], new[] { bank, "ember" });
                }
                var texture = materials[0].mainTexture;
                Assert.That(texture != null && materials[1].mainTexture == texture, Is.True, "set-up: the two share one texture");

                live[1].Dispose();
                Assert.That(materials[1] == null, Is.True, "the disposed atmosphere's material is released");
                Assert.That(texture != null && materials[0].mainTexture == texture, Is.True, "the live atmosphere lost its texture");

                live[0].Dispose();
                Assert.That(AtmosphereTextures.Get("ember"), Is.SameAs(texture), "the kept texture is reused, not made again");
            }
            finally
            {
                foreach (var particles in live) particles.Dispose();
                foreach (var host in hosts) Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void NoBackdropIsBuiltOverAClientArenaThatHasAMap()
        {
            var camera = new GameObject("Backdrop camera", typeof(Camera)).GetComponent<Camera>();
            var host = new GameObject("Backdrop host");
            var match = new GameObject("Match arena");
            var client = new GameObject("Backdrop client").AddComponent<MatchClient>();
            ArenaView arena = null;
            try
            {
                ShowcaseSprites.Initialize();
                arena = match.AddComponent<ArenaView>();
                Wake(arena);
                arena.Build(LaunchBackdrop.BuildMap());
                client.Arena = arena;
                var backdrop = host.AddComponent<LaunchBackdrop>();
                backdrop.Initialize(camera, client);
                int made = 0;
                typeof(LaunchBackdrop).GetField("ArenaAdded", Hidden).SetValue(backdrop, new Action<ArenaView>(a => { made++; Wake(a); }));

                backdrop.SetVisible(true);
                for (int i = 0; i < 5; i++) typeof(LaunchBackdrop).GetMethod("LateUpdate", Hidden).Invoke(backdrop, null);
                Assert.That(made, Is.Zero, "a second world was built over the match");
                Assert.That(backdrop.Built, Is.False);
                Assert.That(client.Arena, Is.SameAs(arena));
            }
            finally
            {
                if (arena != null) arena.ReleasePresentation();
                foreach (var go in new[] { host, match, client.gameObject, camera.gameObject }) Object.DestroyImmediate(go);
            }
        }

        [Test]
        public async Task NoBackdropIsBuiltWhileAJoinIsPending()
        {
            using (var rig = await TrainingHudRig.Start(true))
            {
                var camera = new GameObject("Backdrop camera", typeof(Camera)).GetComponent<Camera>();
                var host = new GameObject("Backdrop host");
                var next = new GameObject("Next arena");
                var before = rig.Client.Arena;
                var confirmed = typeof(MatchClient).GetField("_modeConfirmed", Hidden);
                try
                {
                    ShowcaseSprites.Initialize();
                    // One arena carries the scene's one sun: the last match's is off before the next one's is made.
                    foreach (var sun in before.GetComponentsInChildren<Light2D>(true)) sun.enabled = false;
                    rig.Client.Arena = next.AddComponent<ArenaView>();
                    Wake(rig.Client.Arena);
                    confirmed.SetValue(rig.Client, false);
                    Assert.That(rig.Client.LaunchPending && !rig.Client.Arena.HasMap, Is.True, "set-up: joining, the map has not arrived");
                    var backdrop = host.AddComponent<LaunchBackdrop>();
                    backdrop.Initialize(camera, rig.Client);
                    int made = 0;
                    typeof(LaunchBackdrop).GetField("ArenaAdded", Hidden).SetValue(backdrop, new Action<ArenaView>(a => { made++; Wake(a); }));
                    void Frames() { for (int i = 0; i < 5; i++) typeof(LaunchBackdrop).GetMethod("LateUpdate", Hidden).Invoke(backdrop, null); }

                    backdrop.SetVisible(true);
                    Frames();
                    Assert.That(made, Is.Zero, "a world built now would take the coming match's water ripples with it");
                    confirmed.SetValue(rig.Client, true);
                    Frames();
                    Assert.That(made, Is.EqualTo(1), "the scenery comes when no join is pending");
                }
                finally
                {
                    rig.Client.Arena = before;
                    foreach (var go in new[] { host, next, camera.gameObject }) Object.DestroyImmediate(go);
                }
            }
        }

        [Test]
        public async Task TheResultsCardSaysWhenTheConnectionChanged()
        {
            using (var f = await TrainingHudRig.Start(false))
            {
                const string changed = "The connection changed. Start your run again.";
                var transport = TrainingHudRig.GetField(f, "_transport");
                transport.GetType().GetMethod("Deliver").Invoke(transport, new object[] { new ServerMsg.Events { Tick = 3, List = new List<WireEvent> {
                    new WireEvent { Kind = EventKind.Result, Result = new WireResult { Outcome = 0, Place = 1, Players = 8 } },
                    new WireEvent { Kind = EventKind.MatchEnded } } } });
                TrainingHudRig.Call(f.Hud, "LateUpdate");
                typeof(MatchHud).GetField("_pendingResultAt", Hidden).SetValue(f.Hud, -10f);
                TrainingHudRig.Call(f.Hud, "LateUpdate");
                typeof(MatchClient).GetProperty("AccountUiError").SetValue(f.Client, changed);
                TrainingHudRig.Call(f.Hud, "LateUpdate");
                var card = (RectTransform)TrainingHudRig.GetField(f.Hud, "_results");
                Assert.That(card.GetComponentsInChildren<TMP_Text>(false).Select(t => t.text), Has.Member(changed));
            }
        }

        static void Wake(ArenaView arena)
        {
            if (typeof(ArenaView).GetField("_actors", Hidden).GetValue(arena) == null)
                typeof(ArenaView).GetMethod("Awake", Hidden).Invoke(arena, null);
        }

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
                    Wake(a);
                }));
                // What destroying the arena does in play: the atmosphere's teardown clears the shared light switches.
                typeof(LaunchBackdrop).GetField("ArenaRetiring", Hidden).SetValue(backdrop, new Action<ArenaView>(a =>
                    typeof(RegionAtmosphere).GetMethod("OnDestroy", Hidden).Invoke(a.GetComponent<RegionAtmosphere>(), null)));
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
