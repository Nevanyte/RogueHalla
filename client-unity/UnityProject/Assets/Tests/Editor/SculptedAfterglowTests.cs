using System.Reflection;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;

namespace Roguehalla.Client.Tests
{
    /// <summary>Exercise contact priority on the same body and Fx intake as a drawn arena.</summary>
    public sealed class SculptedAfterglowTests : ObservedField
    {
        readonly List<InterpActor> _empty = new List<InterpActor>();
        GameObject _helper;
        ShowcaseSettings _previous;
        static readonly FieldInfo Current = typeof(ShowcaseSettings).GetField("_current", BindingFlags.NonPublic | BindingFlags.Static);

        void Prepare()
        {
            _previous = (ShowcaseSettings)Current.GetValue(null);
            _helper = new GameObject("Glow settings");
            _helper.SetActive(false);
            var settings = _helper.AddComponent<ShowcaseSettings>();
            typeof(ShowcaseSettings).GetField("_reducedMotion", Hidden).SetValue(settings, false);
            Current.SetValue(null, settings);
            AtmosphereQuality.SetUrl("");
            AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, false);
            Arena.EnableSculpture();
            LocalLightField.Clear();
            LocalLightField.ClearView();
        }

        [TearDown]
        public void Restore()
        {
            if (!_helper) return;
            LocalLightField.Clear();
            LocalLightField.ClearView();
            Current.SetValue(null, _previous);
            AtmosphereQuality.SetUrl("");
            AtmosphereQuality.RefreshFromSettings();
            Object.DestroyImmediate(_helper);
        }

        void Draw(int x, int y, WeaponId w = WeaponId.Axe) =>
            Arena.Present(_empty, new SelfView { Id = 8, Weapon = w, Faction = FactionId.Fire, X = x, Y = y,
                Hp = 100, MaxHp = 100, Status = ActorStatus.Alive }, null, -.65f);

        void Send(params WireFx[] list) =>
            Arena.ConfirmedFx(new ServerMsg.Fx { List = new List<WireFx>(list) });

        static WireFx Swing(float aim) =>
            new WireFx { Kind = FxKind.Swing, By = 8, Weapon = 4, A = aim, X = 400, Y = 400 };
        static WireFx Signature(byte code, bool passive = false) =>
            new WireFx { Kind = FxKind.SigHit, Victim = 8, By = 16, Amount = 5, HitKind = code, Passive = passive };

        void Finish() => typeof(ArenaView).GetMethod("LateUpdate", Hidden).Invoke(Arena, null);

        [Test]
        public void DeferredProjectionUsesThePresentedActorAndClearsWhenTheCameraHolds()
        {
            if (!SystemInfo.SupportsTextureFormat(TextureFormat.RG16))
            {
                Assert.Zero(Shader.GetGlobalFloat("_RhLampInk"));
                return;
            }
            Prepare();
            var before = AtmosphereShadows.Field;
            var previous = Shader.GetGlobalTexture("_RhShadowAtlas");
            float prior = Shader.GetGlobalFloat("_RhLampInk");
            var lights = ((RegionAtmosphere)Get("_atmos")).Lights;
            var walls = new WallSdf(new byte[1024], 32, 32);
            var atlas = new LightShadowAtlas();
            var old = lights.ShadowAtlas;
            try
            {
                var field = new RegionField();
                var tiles = new byte[32 * 32];
                for (int i = 0; i < tiles.Length; i++) tiles[i] = 1;
                field.Build(tiles, 32, 32);
                AtmosphereShadows.Field = field;
                lights.ShadowAtlas = atlas;
                atlas.SetWalls(walls);
                atlas.Request(0, 14, 16, 6f / ArenaView.GroundSquash);
                atlas.Tick();
                LocalLightField.Begin(12);
                LocalLightField.Add(14, 16, 1.42f, 6, 1.46f, .63f, .22f, 0, 0);
                int Uploads() => (int)typeof(LightShadowAtlas).GetProperty("LampUploads", Hidden).GetValue(atlas);
                Field("_lampFrame", Time.frameCount);
                Draw(512, 512);
                Assert.AreEqual(0, Uploads());
                Finish();
                Assert.AreEqual(1, Uploads());
                Assert.AreEqual(1f, Shader.GetGlobalFloat("_RhLampInk"));
                Finish();
                Assert.AreEqual(1, Uploads());
                Field("_castFrame", Time.frameCount + 5);
                Finish();
                Assert.AreEqual(0f, Shader.GetGlobalFloat("_RhLampInk"));
                Assert.AreSame(atlas.Texture, Shader.GetGlobalTexture("_RhShadowAtlas"));
                Field("_lampFrame", Time.frameCount);
                Field("_peekAtComposition", true);
                Finish();
                Assert.AreEqual(1, Uploads());
                Field("_peekAtComposition", false);
                Field("_lampFrame", Time.frameCount);
                Draw(512, 512);
                Arena.Present(_empty, null, null, 0);
                Finish();
                Assert.AreEqual(1, Uploads());
            }
            finally
            {
                lights.ShadowAtlas = old;
                atlas.Dispose(); walls.Dispose();
                AtmosphereShadows.Field = before;
                Shader.SetGlobalTexture("_RhShadowAtlas", previous);
                Shader.SetGlobalFloat("_RhLampInk", prior);
            }
        }

        [TestCase(0f)]
        [TestCase(1.5707963f)]
        [TestCase(3.1415926f)]
        [TestCase(-1.13f)]
        public void ReleaseFacesTheConfirmedAimWhileThePlayerStrafes(float aim)
        {
            Prepare();
            Draw(550, 407);
            Send(Swing(aim));
            Draw(535, 416);
            Finish();
            Assert.AreEqual(1, LocalLightField.LiveFlashes);
            LocalLightField.Begin(12);
            LocalLightField.AddFlashes(0);
            Assert.AreEqual(1, LocalLightField.Count);
            var glow = LocalLightField.PositionAt(0);
            Assert.AreEqual(535f / 32 + .38f * Mathf.Cos(aim), glow.x, .001f);
            Assert.AreEqual(416f / 32 + .38f * Mathf.Sin(aim), glow.y, .001f);
            LocalLightField.AddFlashes(.21f);
            Assert.AreEqual(0, LocalLightField.LiveFlashes);
        }

        [TestCase("away")]
        [TestCase("peek")]
        [TestCase("swap")]
        [TestCase("accessibility")]
        [TestCase("exhausted")]
        [TestCase("reset")]
        [TestCase("noFx")]
        [TestCase("passive")]
        [TestCase("ability")]
        [TestCase("hidden")]
        [TestCase("ranged")]
        [TestCase("pending")]
        public void IneligibleEventsLeaveNoExtraLight(string route)
        {
            Prepare();
            Draw(400, 400);
            if (route == "passive") Send(Signature(1, true));
            else if (route == "ability") Send(Signature(16));
            else if (route == "hidden") Send(new WireFx { Kind = FxKind.SigHit, Victim = 777, HitKind = 1 });
            else if (route == "ranged") Send(new WireFx { Kind = FxKind.Swing, By = 8, Weapon = 1 });
            else if (route == "pending") Send(new WireFx { Kind = FxKind.Windup, By = 8, Weapon = 4, Ms = 470 });
            else Send(Swing(1));
            switch (route)
            {
                case "peek": Field("_peekAtComposition", true); break;
                case "swap": Draw(400, 400, WeaponId.Bow); break;
                case "away": Arena.Present(_empty, null, null, 0); break;
                case "accessibility": AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, true); break;
                case "noFx": AtmosphereQuality.FxLights = false; break;
                case "reset": Arena.ResetTransientPresentation(); break;
                case "exhausted":
                    LocalLightField.Begin(12);
                    for (int i = 0; i < 12; i++) LocalLightField.Add(12, 12, 1, 5, 1, 1, 1);
                    break;
            }
            Finish();
            Assert.AreEqual(0, LocalLightField.LiveFlashes, route);
            Assert.False(((CombatContactLight)Get("_contactLight")).Peek(out _));
        }

        [TestCase((byte)1)]
        [TestCase((byte)2)]
        [TestCase((byte)3)]
        [TestCase((byte)4)]
        [TestCase((byte)5)]
        public void VisibleSignatureMatchesTheDeliveredPigment(byte code)
        {
            Prepare();
            Draw(470, 401);
            Send(Signature(code), Swing(.2f), Signature(code));
            Finish();
            Assert.AreEqual(1, LocalLightField.LiveFlashes);
            LocalLightField.Begin(12);
            LocalLightField.AddFlashes(0);
            var c = LocalLightField.ColorAt(0);
            var rgb = Roguehalla.Net.Ui.Indicators.SigColour(code);
            Assert.AreEqual(((rgb >> 16) & 255) * .76f / 255, c.x, .0001f);
            Assert.AreEqual(((rgb >> 8) & 255) * .76f / 255, c.y, .0001f);
            Assert.AreEqual((rgb & 255) * .76f / 255, c.z, .0001f);
            Assert.AreEqual(470 / 32f, LocalLightField.PositionAt(0).x, .0001f);
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void ARealContactKeepsItsOriginalLight(bool block, bool first)
        {
            Prepare();
            Draw(460, 410);
            var h = new WireFx { Kind = block ? FxKind.Block : FxKind.Hit, By = 16, Id = 8, Victim = 8, Amount = 21 };
            if (first) Send(h, Signature(2), Swing(0));
            else Send(Swing(0), Signature(2), h);
            Finish();
            Assert.AreEqual(1, LocalLightField.LiveFlashes);
            LocalLightField.Begin(12);
            LocalLightField.AddFlashes(0);
            Assert.AreEqual(2.4f, LocalLightField.PositionAt(0).w, .0001f);
        }

        static readonly Vector3 Here = Vector3.zero;

        [TestCase((byte)1, true)]
        [TestCase((byte)5, true)]
        [TestCase((byte)16, false)]
        [TestCase((byte)20, false)]
        [TestCase((byte)0, false)]
        [TestCase((byte)6, false)]
        [TestCase((byte)21, false)]
        public void SignatureKindsAreExplicit(byte kind, bool expected)
        {
            Assert.That(CombatContactLight.Signature(kind), Is.EqualTo(expected));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ExistingHitWinsRegardlessOfIntakeOrder(bool hitFirst)
        {
            var q = new CombatContactLight();
            if (hitFirst) q.ObserveHit(7, 2, Here, 1f);
            q.Offer(7, 2, -1);
            if (!hitFirst) q.ObserveHit(7, 2, Here, 1f);
            Assert.That(q.TryTake(1.03f, Here, out _), Is.False);
            Assert.That(q.Peek(out _), Is.False);
        }

        [Test]
        public void VisibleSourceSuppressesItsMeleeEvenAcrossReach()
        {
            var q = new CombatContactLight();
            q.ObserveHit(9, 3, new Vector3(3, 0, 0), 2f);
            q.Offer(3, 0, 1);
            Assert.That(q.TryTake(2.05f, Here, out _), Is.False);
            q.EndFrame();
            q.Offer(4, 0, 1);
            Assert.That(q.TryTake(2.05f, new Vector3(2.5f, 0, 0), out _), Is.False);
        }

        [Test]
        public void UnrelatedVisibleActorAndExpiredHitDoNotBlock()
        {
            var q = new CombatContactLight();
            q.ObserveHit(9, 3, Here, 1f);
            q.Offer(4, 0, 1);
            Assert.That(q.TryTake(1.02f, new Vector3(8, 0, 0), out var a), Is.True);
            Assert.That(a.Actor, Is.EqualTo(4));
            q.EndFrame();
            q.Offer(3, 0, 1);
            Assert.That(q.TryTake(1.2f, Here, out _), Is.True);
        }

        [Test]
        public void RateLimitIsPerActorAndKindAndResetClearsHistory()
        {
            var q = new CombatContactLight();
            q.Offer(4, 2, -1);
            q.Offer(4, 2, -1);
            Assert.That(q.TryTake(1f, Here, out _), Is.True);
            Assert.That(q.Peek(out _), Is.False);
            q.EndFrame();
            q.Offer(4, 2, -1);
            q.Offer(5, 2, -1);
            Assert.That(q.TryTake(1.1f, Here, out _), Is.False);
            Assert.That(q.TryTake(1.1f, Here, out var other), Is.True);
            Assert.That(other.Actor, Is.EqualTo(5));
            q.Clear();
            q.Offer(4, 2, -1);
            Assert.That(q.TryTake(1.1f, Here, out _), Is.True);
        }

        [Test]
        public void CapacityAndSkipDoNotLeakPositionsBetweenRequests()
        {
            var q = new CombatContactLight();
            for (uint id = 1; id <= 20; id++) q.Offer(id, 0, 0);
            q.Skip(); // caller could not revalidate the first figure
            int count = 0;
            while (q.Peek(out _))
                if (q.TryTake(1f, new Vector3(20 + count++, 0, 0), out _)) { }
            Assert.That(count, Is.EqualTo(7));
            q.EndFrame();
            Assert.That(q.Peek(out _), Is.False);
        }
    }
}
