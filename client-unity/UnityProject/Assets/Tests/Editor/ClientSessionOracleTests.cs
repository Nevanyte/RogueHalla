using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Roguehalla.Client.Tests.TrainingHudRig;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>P-CLIENT-SESSION-1: going from match to match works and leaves nothing behind.</summary>
    public sealed class ClientSessionOracleTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        static void Set(object target, string field, object value)
        {
            var info = target.GetType().GetField(field, Hidden);
            Assert.That(info, Is.Not.Null, "set-up: field " + field);
            info.SetValue(target, value);
        }

        static object Get(object target, string field) => target.GetType().GetField(field, Hidden).GetValue(target);

        static object Invoke(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, Hidden).Invoke(target, args);

        static ArenaView NewArena(string name, out GameObject host)
        {
            ShowcaseSprites.Initialize();
            host = new GameObject(name);
            var arena = host.AddComponent<ArenaView>();
            Wake(arena);
            return arena;
        }

        static void Wake(ArenaView arena)
        {
            if (Get(arena, "_actors") == null) Invoke(arena, "Awake");
        }

        static void Retire(ArenaView arena, GameObject host)
        {
            if (arena != null) arena.ReleasePresentation();
            if (host != null) Object.DestroyImmediate(host);
        }

        // ---- 1. Play Again after a failed rejoin -----------------------------------------------------------------------

        sealed class FlakyAccounts : IAccountTransport
        {
            public bool Fail = true;
            public int Requests;

            public Task<AccountHttpResponse> GetProfileAsync(string url, string ownerToken, string passcode, CancellationToken cancellation)
            {
                Requests++;
                // Status 0 is what the Unity transport reports for an unreachable or timed-out service.
                if (Fail) return Task.FromResult(new AccountHttpResponse(0));
                return Task.FromResult(new AccountHttpResponse(200, new AccountReply
                {
                    profile = new AccountProfile { name = "Alice", gv = 10, gvLifetime = 20,
                        stats = new AccountStats { runs = 1, wins = 0, draws = 0, deaths = 0, kills = 0 } },
                    token = new string('c', 64), created = true
                }));
            }
        }

        sealed class NoCredentials : IAccountCredentialStore
        {
            public string Read(string scope, string name) => null;
            public bool WriteConfirmed(string scope, string name, string token) => false;
        }

        /// <summary>A finished match with its results card up, and an account service that now fails.</summary>
        static Button EndedResults(TrainingHudRig f, out FlakyAccounts accounts)
        {
            accounts = new FlakyAccounts();
            var flow = new AccountHubFlow(new AccountSession(AccountEndpoint.FromPage(f.Client.PageUrl), accounts, new NoCredentials()));
            Set(f.Owner, "<Flow>k__BackingField", flow);

            var transport = GetField(f, "_transport");
            transport.GetType().GetMethod("Deliver").Invoke(transport, new object[] { new ServerMsg.Events { Tick = 3, List = new List<WireEvent> {
                new WireEvent { Kind = EventKind.Result, Result = new WireResult { Outcome = 0, Place = 1, Players = 8, Kills = 1, DurationSec = 70 } },
                new WireEvent { Kind = EventKind.MatchEnded } } } });
            Assert.That(f.Client.Session.State, Is.EqualTo(SessionState.Ended), "set-up: the match is over");
            Call(f.Hud, "LateUpdate");
            Set(f.Hud, "_pendingResultAt", -10f);
            Call(f.Hud, "LateUpdate");
            var button = ((RectTransform)GetField(f.Hud, "_results")).GetComponentsInChildren<Button>(true).Single(b => b.name == "Rejoin");
            Assert.That(button.gameObject.activeInHierarchy && button.interactable, Is.True, "set-up: Play Again is offered");
            return button;
        }

        static async Task Frames(TrainingHudRig f)
        {
            for (int i = 0; i < 5; i++) { await Task.Delay(1); Call(f.Hud, "LateUpdate"); }
        }

        [Test]
        public async Task PlayAgainSendsANewAttemptAfterAFailedRejoin()
        {
            using (var f = await Start(false))
            {
                var finished = f.Client.Session;
                var button = EndedResults(f, out var accounts);
                button.onClick.Invoke();
                await Frames(f);
                Assert.That(accounts.Requests, Is.EqualTo(1), "set-up: the first press asked the account service");
                Assert.That(button.gameObject.activeInHierarchy && button.interactable, Is.True, "Play Again stays usable after the failure");

                button.onClick.Invoke();
                await Frames(f);
                Assert.That(accounts.Requests, Is.EqualTo(2), "the second press sends a new attempt");
                Assert.That(button.gameObject.activeInHierarchy && button.interactable, Is.True, "and again after a second failure");

                accounts.Fail = false;
                button.onClick.Invoke();
                for (int i = 0; i < 75 && (f.Client.Session == null || f.Client.Session == finished); i++) await Task.Delay(1);
                Assert.That(accounts.Requests, Is.EqualTo(3), "the third press sends a new attempt");
                Assert.That(f.Client.Session, Is.Not.Null.And.Not.SameAs(finished), "the recovered service gets the player into a new match");
            }
        }

        [Test]
        public async Task AFailedRejoinSaysWhyOnTheResultsCard()
        {
            using (var f = await Start(false))
            {
                var button = EndedResults(f, out var accounts);
                button.onClick.Invoke();
                await Frames(f);
                Assert.That(accounts.Requests, Is.EqualTo(1), "set-up: the press asked the account service");
                var card = (RectTransform)GetField(f.Hud, "_results");
                Assert.That(card.gameObject.activeInHierarchy, Is.True, "the results stay up");
                var shown = card.GetComponentsInChildren<TMP_Text>(false).Where(t => t.enabled).Select(t => t.text).ToArray();
                Assert.That(shown.Any(t => t.Contains("reach the account service")), Is.True,
                    "the card names the failure; it shows: " + string.Join(" | ", shown));
            }
        }

        // ---- 2. surface effects are released with the match world ------------------------------------------------------

        static int SurfaceAssets() =>
            Resources.FindObjectsOfTypeAll<Material>().Count(m => m.name == "SurfaceFx" || m.name == "Surface relief strokes") +
            Resources.FindObjectsOfTypeAll<Mesh>().Count(m => m.name == "Prints" || m.name == "Ripples and wakes" || m.name == "Surface relief strokes");

        [Test]
        public void ReleasingAMatchWorldReleasesItsSurfaceMaterialsAndMeshes()
        {
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            bool saved = (bool)mode.GetValue(null);
            ArenaView arena = null; GameObject host = null;
            try
            {
                mode.SetValue(null, true);
                int before = SurfaceAssets();
                arena = NewArena("Finished match world", out host);
                var fx = SurfaceFx.Current;
                Assert.That(SurfaceAssets(), Is.GreaterThan(before), "set-up: the world owns surface assets");
                arena.ReleasePresentation();
                Object.DestroyImmediate(host);
                Assert.That(SurfaceAssets(), Is.EqualTo(before), "surface materials and meshes left behind");
                Assert.That(SurfaceFx.Current, Is.Not.SameAs(fx), "the retired effects are no longer current");
            }
            finally
            {
                Retire(arena, host);
                mode.SetValue(null, saved);
            }
        }

        // ---- 5. the launch backdrop is released while a match covers the menu ------------------------------------------

        [Test]
        public void TheBackdropWorldIsReleasedWhenHiddenAndBuiltAgainForTheMenu()
        {
            var made = new List<ArenaView>();
            var camera = new GameObject("Backdrop camera", typeof(Camera)).GetComponent<Camera>();
            camera.orthographic = true;
            var host = new GameObject("Backdrop host");
            try
            {
                ShowcaseSprites.Initialize();
                var backdrop = host.AddComponent<LaunchBackdrop>();
                backdrop.Initialize(camera, null);
                Set(backdrop, "ArenaAdded", new Action<ArenaView>(a => { made.Add(a); Wake(a); }));

                void ShowMenu()
                {
                    backdrop.SetVisible(true);
                    for (int i = 0; i < 5; i++) Invoke(backdrop, "LateUpdate");
                }

                ShowMenu();
                Assert.That(backdrop.Built && made.Count == 1 && made[0] != null, Is.True, "set-up: the menu shows its world");

                backdrop.SetVisible(false);   // the menu is hidden: a match is running
                Assert.That(made[0] == null, Is.True, "the backdrop world is still loaded during the match");
                Assert.That(backdrop.Built, Is.False);

                ShowMenu();
                Assert.That(made.Count, Is.EqualTo(2), "the menu returns with a newly built world");
                Assert.That(backdrop.Built && made[1] != null && made[1].gameObject.activeInHierarchy, Is.True);
                Assert.That(host.GetComponentsInChildren<ArenaView>(true).Length, Is.EqualTo(1), "one backdrop world at a time");
            }
            finally
            {
                foreach (var arena in made) if (arena != null) arena.ReleasePresentation();
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        // ---- 6. a failed relief load falls back to the classic ground --------------------------------------------------

        [TestCase("ground")]
        [TestCase("structures")]
        public void AFailedReliefLoadUsesTheClassicGroundAndWarnsOnce(string stage)
        {
            var warnings = new List<string>();
            Application.LogCallback hear = (message, trace, type) =>
            {
                if (type == LogType.Warning && message.IndexOf("relief", StringComparison.OrdinalIgnoreCase) >= 0) warnings.Add(message);
            };
            var arena = NewArena("Relief that cannot load", out var host);
            try
            {
                arena.EnableSculpture();
                bool reached = false;
                Set(arena, "ReliefFault", new Action<string>(at =>
                {
                    if (at != stage) return;
                    reached = true;
                    throw new InvalidOperationException("Landscape shader unavailable");
                }));
                Application.logMessageReceived += hear;

                var map = LaunchBackdrop.BuildMap();
                Assert.DoesNotThrow(() => arena.Build(map), "the failure must not escape the map build");
                Assert.That(reached, Is.True, "set-up: the " + stage + " stage ran (this test needs a graphics device)");

                Assert.That(arena.HasMap, Is.True);
                var ground = (RegionGround)Get(arena, "_regionGround");
                Assert.That(ground, Is.Not.Null, "the classic ground is built");
                Assert.That(ground.Root.activeInHierarchy && ground.Root.GetComponentsInChildren<Renderer>().Any(r => r.enabled), Is.True);
                Assert.That(Get(arena, "_relief"), Is.Null);
                var names = host.GetComponentsInChildren<Transform>().Select(t => t.name).ToArray();
                Assert.That(names, Has.None.EqualTo("Watercolour relief").And.None.EqualTo("Painted structures"), "no half-built relief stays");

                arena.Build(LaunchBackdrop.BuildMap());   // a later terrain revision of the same match
                Assert.That(warnings.Count, Is.EqualTo(1), string.Join(" | ", warnings));
            }
            finally
            {
                Application.logMessageReceived -= hear;
                Retire(arena, host);
            }
        }

        // ---- 7. a delivered reward chest inside the viewer's own camp ward is drawn ------------------------------------

        sealed class Wire7 : ITransport
        {
            public event Action Opened;
            public event Action<byte[]> Received;
            public event Action<string> Closed { add { } remove { } }
            public void Connect(string url) { }
            public void Send(byte[] frame) { }
            public void Close() { }
            public void Poll() { }
            public void Open() => Opened?.Invoke();
            public void Deliver(ServerMsg message) => Received?.Invoke(message.Encode());
        }

        // Tiles: the viewer stands at (4, 8); the cleared camp is 80 tiles away, far outside personal sight.
        [TestCase("own ward", 82, true)]
        [TestCase("another player's ward", 82, false)]
        [TestCase("expired own ward", 82, false)]
        [TestCase("no ward", 82, false)]
        [TestCase("own ward, chest beyond its sight", 45, false)]
        [TestCase("no ward, chest in personal sight", 6, true)]
        public void ADeliveredChestFollowsOwnAndWardSight(string ward, int chestTile, bool drawn)
        {
            const int width = 96, height = 16;
            var wire = new Wire7();
            var session = new Session(wire, new SessionOptions { Url = "ws://fixture/ws", Profile = "fixture", Now = () => 1000 });
            var arena = NewArena("Ward sight", out var host);
            try
            {
                var map = new MapBlob(width, height, new byte[width * height])
                    .WithPublic(new[] { new MapCamp(84 * 32, 8 * 32, 45, 1) }, null, null, null, null);
                session.Connect();
                wire.Open();
                wire.Deliver(new ServerMsg.Welcome { Protocol = Wire.ProtocolVersion, MatchId = new byte[16], Session = new byte[16],
                    PlayerId = 3, TickRate = 20, ServerMs = 1000, Map = map });
                wire.Deliver(new ServerMsg.Snapshot { Tick = 20, ServerTimeOverrideMs = 1000, Phase = 1,
                    Me = new WireSelf { Id = 3, X = 4 * 32, Y = 8 * 32, Hp = 100, MaxHp = 100, Status = 1, Weapon = 0 } });
                var camp = new WireCamp { State = 2, ClearedAt = 500, RespawnAt = 90000 };
                if (ward != "no ward" && !ward.StartsWith("no ward,"))
                    camp.Ward = new WireWard { Yours = !ward.StartsWith("another"), ExpiresAt = ward.StartsWith("expired") ? 500 : 60000 };
                wire.Deliver(new ServerMsg.State { Tick = 20, Items = new StateItem[] { new CampsState { Rows = new[] { camp } } } });
                wire.Deliver(new ServerMsg.State { Tick = 21, Items = new StateItem[] {
                    new RewardChestsState { Rows = new[] { new WireRewardChest { Handle = new RewardChestHandle(5),
                        X = (ushort)(chestTile * 32 * 8), Y = 8 * 32 * 8, ExpiresAt = 30000, CanChoose = false, Options = new WireRewardOption[0] } } } } });
                Assert.That(session.Collections.RewardChests.Count, Is.EqualTo(1), "set-up: the server delivered the chest");
                Assert.That(session.Collections.Camps.Count, Is.EqualTo(1), "set-up: the server delivered the camp");

                Assert.That(session.Me.X, Is.EqualTo(4 * 32f), "set-up: the viewer stands at tile 4");
                Assert.That(session.Collections.RewardChests[0].X, Is.EqualTo(chestTile * 32f), "set-up: the chest's tile");

                arena.Build(session.TerrainMap, session.Vision);
                arena.EnableSculpture();
                arena.RefreshVisibility(session);
                arena.LabFogTick(true, 4 * 32, 8 * 32);
                Set(arena, "_sourceTimeMs", 1000d);
                arena.PresentCollections(session.Collections);

                bool chest = host.GetComponentsInChildren<MeshFilter>().Any(m => m.sharedMesh != null && m.sharedMesh.name == "StatCrate" &&
                    m.GetComponent<MeshRenderer>().enabled);
                Assert.That(chest, Is.EqualTo(drawn), ward + ", chest at tile " + chestTile);
            }
            finally
            {
                Retire(arena, host);
            }
        }
    }

    /// <summary>P-CLIENT-SESSION-1 item 4: a camp accent that reuses a spell's renderer draws with the field paint.</summary>
    public sealed class ClientSessionAccentOracleTests : ObservedField
    {
        sealed class Warning : ICampAttacked
        {
            public bool IsAttacked(int campIndex) => true;
        }

        [Test]
        public void ACampAccentAfterSpellsUsesTheFieldPaint()
        {
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            bool saved = (bool)mode.GetValue(null);
            try
            {
                mode.SetValue(null, true);
                Field("_terrainMap", new MapBlob(28, 23, new byte[28 * 23]).WithPublic(
                    new[] { new MapCamp(191, 200, 45, 4) }, null, null, null, null));
                var rows = new[] { new CampView { State = 0, Alive = 1u } };
                Feed("Camps", rows);
                Draw();

                var hook = new AreaView { Kind = AreaKind.QuestHook, X = 100f, Y = 100f };
                Begin(1f);
                for (int i = 0; i < 8; i++) Brush("Cue", hook);
                Brush("End");
                var spellPaint = Figures().Select(f => f.GetComponent<MeshRenderer>().sharedMaterial).Distinct().ToArray();
                Assert.That(spellPaint.Length, Is.EqualTo(1), "set-up: the spell bodies share one paint");

                Begin(2f);
                Brush("AmbienceCamps", rows, (MatchPhase?)MatchPhase.Active, false, new Warning());
                Brush("End");
                var accent = Find("Amb_14").GetComponent<MeshRenderer>().sharedMaterial;
                Assert.That(accent, Is.Not.SameAs(spellPaint[0]), "the accent kept the spell's paint");
                Assert.That(accent.name, Is.EqualTo("Enamel and ink"));
            }
            finally { mode.SetValue(null, saved); }
        }
    }
}
