using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Roguehalla.Client.Tests
{
    /// <summary>Measure the live HUD while short-screen feedback changes around a grounded swing.</summary>
    public sealed class CompactFeedbackOracleTests
    {
        const string Hint = "WASD or right-click move · Left-click attack · H help";
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly PropertyInfo Art = typeof(Bootstrap).GetProperty("UseSculpture", Static);
        static readonly FieldInfo Current = typeof(ShowcaseSettings).GetField("_current", Static);
        static readonly MethodInfo Late = typeof(MatchHud).GetMethod("LateUpdate", Fields);

        sealed class Feed : ITransport
        {
            public event Action Opened;
            public event Action<byte[]> Received;
            public event Action<string> Closed;
            public int Inputs;
            public void Connect(string url) { }
            public void Send(byte[] data) { if (ClientMsg.Decode(data) is ClientMsg.Input) Inputs++; }
            public void Close() => Closed?.Invoke("closed");
            public void Poll() { }
            public void Open() => Opened?.Invoke();
            public void Deliver(ServerMsg packet) => Received?.Invoke(packet.Encode());
        }

        Feed _feed;
        MatchHud _hud;
        GameObject _root, _events;
        EventSystem _previous;
        ShowcaseSettings _priorSettings;
        UiTheme _theme;
        bool _art;
        bool? _motion;
        float? _delta;
        uint _tick;

        T Field<T>(string key) => (T)typeof(MatchHud).GetField(key, Fields).GetValue(_hud);

        [SetUp]
        public void Start()
        {
            _art = (bool)Art.GetValue(null);
            _priorSettings = ShowcaseSettings.Current;
            _theme = UiTheme.Current;
            _motion = UiMotion.ReducedOverride;
            _delta = MatchHud.NoticeDtOverride;
            _previous = EventSystem.current;
            Art.SetValue(null, true);
            UiTheme.Current = UiTheme.Placeholder();
            MatchHud.NoticeDtOverride = .25f;
            _events = new GameObject("Feedback path events", typeof(UiInputRoutingEventSystem));
            EventSystem.current = _events.GetComponent<UiInputRoutingEventSystem>();
            _root = new GameObject("Feedback path");
            var client = _root.AddComponent<MatchClient>();
            client.enabled = false;
            _feed = new Feed();
            var session = new Session(_feed, new SessionOptions { Url = "ws://test/ws", Profile = "hint", Now = () => 1000 });
            typeof(MatchClient).GetMethod("InitializeLayoutReview", Fields).Invoke(client, new object[] { session });
            _hud = client.Hud;
            Current.SetValue(null, Field<ShowcaseSettings>("_showcaseSettings"));
            typeof(MatchHud).GetMethod("ApplyFolds", Fields).Invoke(_hud, new object[] { true, true });
            session.Connect();
            _feed.Open();
            _feed.Deliver(new ServerMsg.Welcome { Protocol = Wire.ProtocolVersion, PlayerId = 1,
                MatchId = new byte[16], Session = new byte[16], ServerMs = 50, TickRate = 40,
                Map = new MapBlob(32, 32, new byte[1024]) });
            _tick = 1;
            _feed.Deliver(new ServerMsg.Snapshot { Tick = _tick, ServerTimeOverrideMs = 75, Phase = 1,
                Me = new WireSelf { Id = 1, X = 64, Y = 64, Hp = 100, MaxHp = 100, Status = 1, Weapon = 0 } });
        }

        [TearDown]
        public void Stop()
        {
            if (_root != null) UnityEngine.Object.DestroyImmediate(_root);
            if (_events != null) UnityEngine.Object.DestroyImmediate(_events);
            if (_previous != null) EventSystem.current = _previous;
            MatchHud.NoticeDtOverride = _delta;
            UiMotion.ReducedOverride = _motion;
            UiTheme.Current = _theme;
            Art.SetValue(null, _art);
            Current.SetValue(null, _priorSettings);
        }

        void Size(int w, int h, float text)
        {
            UiMotion.ReducedOverride = text > 1f;
            var settings = Field<ShowcaseSettings>("_showcaseSettings");
            typeof(ShowcaseSettings).GetField("_textScale", Fields).SetValue(settings, text);
            var pref = Field<UiDisplayPreferences>("_uiPrefs");
            typeof(UiDisplayPreferences).GetProperty("MinimapScale").SetValue(pref, 1f);
            float scale = HudLayout.CanvasScalerFactor(w, h);
            Field<HudStage>("_stageScaler").Apply(w, h, scale);
            Field<HudStage>("_chromeScaler").Apply(w, h, scale);
            typeof(MatchHud).GetMethod("ApplyLegacyViewport", Fields).Invoke(_hud, new object[] { HudLayout.Viewport(w, h) });
            MythicUi.ApplyTextScale(_hud.transform, text);
        }

        void Deliver(bool show, bool available = false)
        {
            var row = new WireRewardChest { Handle = new RewardChestHandle(23), X = (ushort)(available ? 64 : 512), Y = 64,
                ExpiresAt = 60000, CanChoose = available, Options = new[] { new WireRewardOption { Kind = 1, Id = 0 },
                    new WireRewardOption { Kind = 1, Id = 79 }, new WireRewardOption { Kind = 2, Id = 7 } } };
            _feed.Deliver(new ServerMsg.State { Tick = ++_tick,
                Items = new StateItem[] { new RewardChestsState { Rows = show ? new[] { row } : Array.Empty<WireRewardChest>() } } });
        }

        void Frame() => Late.Invoke(_hud, null);

        const string Full = "Already at full health";
        const string Empty = "No potion stored";
        RectTransform Stage => Field<RectTransform>("_stage");

        void Potions(params PotionNotice[] kinds)
        {
            var events = new ServerMsg.Events { Tick = ++_tick };
            foreach (var kind in kinds) events.List.Add(new WireEvent { Kind = EventKind.PotionNotice, PotionNotice = (byte)kind });
            _feed.Deliver(events);
        }

        void Settle(int w, int h, float text, bool hint = true)
        {
            Size(w, h, text);
            Frame(); Frame();
            if (hint) return;
            typeof(MatchHud).GetMethod("EndFirstRunHint", Fields).Invoke(_hud, null);
            Frame(); Frame();
        }

        // All measurements are in stage coordinates, including shifted parent lanes.
        HudStageRect Area(RectTransform t)
        {
            var c = new Vector3[4];
            t.GetWorldCorners(c);
            var lo = Stage.InverseTransformPoint(c[0]);
            var hi = Stage.InverseTransformPoint(c[2]);
            return new HudStageRect(lo.x + Stage.rect.width / 2, Stage.rect.height / 2 - hi.y, hi.x - lo.x, hi.y - lo.y);
        }

        HudStageRect Toast(string expected, string lane = "FeedbackLane", float minAlpha = .9f)
        {
            foreach (RectTransform t in Stage.Find(lane))
            {
                if (!t.gameObject.activeInHierarchy) continue;
                var value = t.Find("Text").GetComponent<TMP_Text>();
                if (value.text != expected) continue;
                var group = t.GetComponent<CanvasGroup>();
                Assert.IsFalse(group.interactable || group.blocksRaycasts);
                Assert.Greater(group.alpha, minAlpha);
                var r = Area(t);
                Assert.Greater(r.Width, 24f);
                Assert.IsTrue(r.Inside(Stage.rect.width + .01f, Stage.rect.height + .01f), expected + " inside stage");
                return r;
            }
            throw new AssertionException("Missing visible line " + expected);
        }

        void Clear(HudStageRect r)
        {
            float w = Stage.rect.width, h = Stage.rect.height;
            // ArenaView's settled follow is +1.5 units in the 18-unit vertical field.
            float ground = h * (0.5f + 1.5f / 18f);
            var feet = new HudStageRect(w * .5f - 50f, ground - 35f, 100f, 70f);
            Assert.IsFalse(r.Overlaps(feet), $"feedback y={r.Top}..{r.Bottom}, grounded swing y={ground}");
            Assert.IsFalse(r.Overlaps(HudRegions.CombatZone(w, h)), $"feedback in combat y={r.Top}..{r.Bottom} at {w}x{h}");
        }

        [TestCase(640, 400, 1f)]
        [TestCase(640, 400, 1.25f)]
        [TestCase(640, 360, 1f)]
        [TestCase(800, 450, 1.25f)]
        [TestCase(960, 540, 1f)]
        public void DoubleRefusalClearsTheSwingAndKeepsTheRow(int w, int h, float text)
        {
            Settle(w, h, text);
            var row = Area(Field<RectTransform>("_weaponBar"));
            var prompt = Area(Field<RectTransform>("_questRewardHud"));
            var map = Area(_hud.TacticalMap.MinimapRoot);
            Potions(PotionNotice.Full, PotionNotice.Full);
            Frame();
            var r = Toast(Full + " x2");
            Clear(r);
            Assert.IsFalse(r.Overlaps(Toast(Hint)) || r.Overlaps(map) || r.Overlaps(row) || r.Overlaps(prompt));
            Assert.AreEqual(row, Area(Field<RectTransform>("_weaponBar")));
            Assert.AreEqual(prompt, Area(Field<RectTransform>("_questRewardHud")));
            Assert.AreEqual(map, Area(_hud.TacticalMap.MinimapRoot));
            Assert.AreEqual(2, Field<ToastLaneModel>("_feedbackModel").Line(1).Count);
            Assert.Zero(_feed.Inputs);
        }

        [TestCase(1f)]
        [TestCase(1.25f)]
        public void BothRepliesKeepTheirIdentityAndRestoreDesktopSlots(float text)
        {
            Settle(640, 400, text, false);
            Potions(PotionNotice.Full, PotionNotice.Empty);
            Frame();
            var a = Toast(Full);
            var b = Toast(Empty);
            Clear(a); Clear(b);
            Assert.IsFalse(a.Overlaps(b));
            Size(1280, 800, text);
            Frame();
            var first = Toast(Full);
            var second = Toast(Empty);
            Assert.AreEqual(800f - HudRegions.FeedbackBottom, first.Bottom, .1f);
            Assert.AreEqual(first.Top - HudRegions.PillGap, second.Bottom, .1f);
            Size(640, 400, text);
            Frame();
            Clear(Toast(Full)); Clear(Toast(Empty));
            for (int i = 0; i < 30; i++) Frame();
            Assert.Zero(Field<ToastLaneModel>("_feedbackModel").Count);
            Assert.Zero(_feed.Inputs);
        }

        [Test]
        public void ADepartureNeverDropsTheLineAcrossThePlayer()
        {
            Settle(640, 400, 1f);
            Potions(PotionNotice.Empty);
            Frame();
            var live = Toast(Empty);
            var hint = Toast(Hint);
            typeof(MatchHud).GetMethod("EndFirstRunHint", Fields).Invoke(_hud, null);
            MatchHud.NoticeDtOverride = .05f;
            for (int i = 0; i < 9; i++)
            {
                Frame();
                var r = Toast(Empty);
                Assert.AreEqual(live.Top, r.Top, .1f, "surviving feedback moved on frame " + i);
                if (i < 4)
                {
                    var fade = Toast(Hint, minAlpha: .05f);
                    Assert.AreEqual(hint.Top, fade.Top, .1f, "leaving controls line dropped");
                    Assert.IsFalse(fade.Overlaps(r));
                }
                Clear(r);
            }
        }

        [Test]
        public void CrowdedNoticesKeepTheReplyVisibleAndANewChestOwnsItsSpace()
        {
            Settle(640, 400, 1f);
            var events = Field<ToastLaneModel>("_eventModel");
            events.Push("First wave", NoticeTone.Info);
            events.Push("Second wave", NoticeTone.Info);
            events.Push("Third wave", NoticeTone.Info);
            Potions(PotionNotice.Empty);
            Frame();
            var r = Toast(Empty);
            foreach (string wave in new[] { "First wave", "Second wave", "Third wave" })
                Assert.IsFalse(r.Overlaps(Toast(wave, "EventLane")));
            events.Clear();
            Deliver(true, true);
            Frame();
            var panel = Field<RectTransform>("_rewards");
            Assert.IsTrue(panel.gameObject.activeInHierarchy);
            Assert.IsFalse(Toast(Empty).Overlaps(Area(panel)));
            Deliver(false);
            Frame();
            Assert.IsFalse(panel.gameObject.activeInHierarchy);
            Clear(Toast(Empty));
            Assert.IsFalse(Toast(Empty).Overlaps(Toast(Hint)));
        }
    }
}
