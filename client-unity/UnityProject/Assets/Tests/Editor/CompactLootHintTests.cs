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
    /// <summary>Render the real first-run toast against the owner's reward panel, including delivery and removal frames.</summary>
    public sealed class CompactLootHintTests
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
            _events = new GameObject("Loot hint events", typeof(UiInputRoutingEventSystem));
            EventSystem.current = _events.GetComponent<UiInputRoutingEventSystem>();
            _root = new GameObject("Loot hint");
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

        RectTransform Reminder()
        {
            Assert.AreEqual(Hint, Field<string>("_feedback"));
            Assert.IsTrue(Field<bool>("_firstRunHint"));
            foreach (Transform item in Field<RectTransform>("_stage").Find("FeedbackLane"))
            {
                if (!item.gameObject.activeInHierarchy) continue;
                var text = item.Find("Text").GetComponent<TMP_Text>();
                if (text.text == Hint) return (RectTransform)item;
            }
            throw new InvalidOperationException("The reminder disappeared from the feedback model");
        }

        static Rect Bounds(RectTransform r)
        {
            var c = new Vector3[4];
            r.GetWorldCorners(c);
            return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
        }

        void Expect(bool panel, bool overlap, bool available)
        {
            var hint = Reminder();
            var group = hint.GetComponent<CanvasGroup>();
            var box = Field<RectTransform>("_rewards");
            Assert.IsFalse(group.blocksRaycasts || group.interactable);
            Assert.AreEqual(panel, box.gameObject.activeInHierarchy);
            if (panel)
            {
                var a = Bounds(hint);
                var b = Bounds(box);
                Debug.Log($"CompactLootHint reminder {a} chest {b} opacity {group.alpha} available {available}");
                Assert.IsTrue(a.width > 0 && a.height > 0 && b.width > 0 && b.height > 0);
                Assert.AreEqual(overlap, a.Overlaps(b), "expected real layout at this viewport");
                Assert.AreEqual(available, Field<UnityEngine.UI.Button>("_skip").interactable);
                foreach (var button in Field<UnityEngine.UI.Button[]>("_options"))
                {
                    Assert.IsTrue(button.gameObject.activeInHierarchy);
                    Assert.AreEqual(available, button.interactable);
                }
            }
            if (panel && overlap) Assert.AreEqual(0f, group.alpha, "movement hint draws behind the chest");
            else Assert.Greater(group.alpha, .9f, "clear movement hint must remain visible");
            Assert.Zero(_feed.Inputs);
        }

        [TestCase(640, 360, 1f)]
        [TestCase(640, 360, 1.5f)]
        [TestCase(640, 400, 1f)]
        [TestCase(640, 400, 1.5f)]
        [TestCase(960, 600, 1f)]
        [TestCase(960, 600, 1.5f)]
        [TestCase(1440, 900, 1f)]
        [TestCase(1440, 900, 1.5f)]
        public void FirstAndLastFramePreserveTheHintAndEveryChoice(int width, int height, float scale)
        {
            Size(width, height, scale);
            Frame();
            Frame();
            Expect(false, false, false);
            Deliver(true);
            Frame();
            Expect(true, width == 640, false);
            Frame();
            Expect(true, width == 640, false);
            Deliver(true, true);
            Frame();
            Expect(true, width == 640, true);
            Size(960, 600, scale);
            Frame();
            Expect(true, false, true);
            Size(width, height, scale);
            Frame();
            Expect(true, width == 640, true);
            Deliver(false);
            Frame();
            Expect(false, false, false);
        }

        [Test]
        public void CoveredReminderStillExpiresDuringActivePlay()
        {
            Size(640, 400, 1.5f);
            Frame();
            Frame();
            Expect(false, false, false);
            Deliver(true);
            for (int i = 0; i < 77; i++) Frame();
            Assert.IsTrue(Field<bool>("_firstRunHint"));
            Frame();
            Assert.IsFalse(Field<bool>("_firstRunHint"));
            Deliver(false);
            Frame();
            Assert.AreNotEqual(Hint, Field<string>("_feedback"));
            Assert.Zero(_feed.Inputs);
        }
    }
}
