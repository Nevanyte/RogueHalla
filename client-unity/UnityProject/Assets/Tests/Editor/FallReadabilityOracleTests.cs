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
    /// <summary>Read the fall in the actual HUD across two life transitions and a result.</summary>
    public sealed class FallReadabilityOracleTests
    {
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
            _events = new GameObject("Fall notice events", typeof(UiInputRoutingEventSystem));
            EventSystem.current = _events.GetComponent<UiInputRoutingEventSystem>();
            _root = new GameObject("Fall notice");
            var client = _root.AddComponent<MatchClient>();
            client.enabled = false;
            _feed = new Feed();
            var session = new Session(_feed, new SessionOptions { Url = "ws://test/ws", Profile = "hint", Now = () => 1000 });
            typeof(MatchClient).GetMethod("InitializeLayoutReview", Fields).Invoke(client, new object[] { session });
            _hud = client.Hud;
            _hud.HudLocalMs = () => _ms;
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

        void Size(int w, int h, float text, float map = 1f)
        {
            UiMotion.ReducedOverride = text > 1f;
            var settings = Field<ShowcaseSettings>("_showcaseSettings");
            typeof(ShowcaseSettings).GetField("_textScale", Fields).SetValue(settings, text);
            var pref = Field<UiDisplayPreferences>("_uiPrefs");
            typeof(UiDisplayPreferences).GetProperty("MinimapScale").SetValue(pref, map);
            float scale = HudLayout.CanvasScalerFactor(w, h);
            Field<HudStage>("_stageScaler").Apply(w, h, scale);
            Field<HudStage>("_chromeScaler").Apply(w, h, scale);
            typeof(MatchHud).GetMethod("ApplyLegacyViewport", Fields).Invoke(_hud, new object[] { HudLayout.Viewport(w, h) });
            MythicUi.ApplyTextScale(_hud.transform, text);
        }

        void Frame() => Late.Invoke(_hud, null);

        RectTransform Stage => Field<RectTransform>("_stage");

        void Potions(params PotionNotice[] kinds)
        {
            var events = new ServerMsg.Events { Tick = ++_tick };
            foreach (var kind in kinds) events.List.Add(new WireEvent { Kind = EventKind.PotionNotice, PotionNotice = (byte)kind });
            _feed.Deliver(events);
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

        double _ms = 15000;
        RectTransform Box => Field<TMP_Text>("_deathLine").transform.parent as RectTransform;
        float Alpha
        {
            get
            {
                var group = Box.GetComponent<CanvasGroup>();
                return group == null ? 1f : group.alpha;
            }
        }

        void StartPlay(int width = 640, int height = 400, float text = 1, float map = 1)
        {
            Size(width, height, text, map);
            Frame();
            typeof(MatchHud).GetMethod("EndFirstRunHint", Fields).Invoke(_hud, null);
            Frame(); Frame();
            Assert.IsFalse(Box.gameObject.activeSelf);
        }

        void Show(bool down)
        {
            _feed.Deliver(new ServerMsg.Snapshot { Tick = ++_tick, ServerTimeOverrideMs = 50 + 25 * _tick,
                Phase = 1, Me = new WireSelf { Id = 1, X = 64, Y = 64, Hp = down ? 0 : 40,
                    MaxHp = 100, Status = (byte)(down ? 2 : 1), Weapon = 0 } });
            Frame();
            Assert.AreEqual(down, Box.gameObject.activeInHierarchy);
            Assert.Zero(_feed.Inputs);
        }

        [TestCase(530, 310, 1f, 2f)]
        [TestCase(568, 320, 1f, 1f)]
        [TestCase(568, 320, 1.5f, 2f)]
        [TestCase(640, 360, 1.5f, .75f)]
        [TestCase(640, 400, 1f, 1f)]
        [TestCase(640, 400, 1f, 2f)]
        [TestCase(640, 480, 1.5f, 2f)]
        [TestCase(640, 607, 1f, 1.25f)]
        [TestCase(960, 600, 1f, 1.5f)]
        public void SmallScreenShowsTheWholeFall(int width, int height, float text, float map)
        {
            StartPlay(width, height, text, map);
            var journal = Stage.Find("Journal") as RectTransform;
            var button = Area(journal);
            var mini = Area(_hud.TacticalMap.MinimapRoot);
            var weapon = Area(Field<RectTransform>("_weaponBar"));
            Potions(PotionNotice.Full, PotionNotice.Empty);
            Show(true);
            var b = Area(Box);
            Assert.IsTrue(b.Inside(Stage.rect.width, Stage.rect.height));
            var zone = HudRegions.CombatZone(Stage.rect.width, Stage.rect.height);
            Assert.GreaterOrEqual(b.Top, zone.Bottom + HudRegions.PillHeight + HudRegions.PillGap);
            Assert.IsFalse(b.Overlaps(mini) || b.Overlaps(button));
            Assert.GreaterOrEqual(b.Width, 380f * .79f);
            Assert.That(b.Width / b.Height, Is.EqualTo(380f / 64f).Within(.01f));
            foreach (RectTransform line in Stage.Find("FeedbackLane"))
                if (line.gameObject.activeInHierarchy) Assert.IsFalse(b.Overlaps(Area(line)));
            for (int n = 0; n < 8; n++) { _ms += 200; Frame(); Assert.AreEqual(b, Area(Box)); }
            Assert.AreEqual(button, Area(journal));
            Assert.AreEqual(mini, Area(_hud.TacticalMap.MinimapRoot));
            Assert.AreEqual(1f, Alpha);
            Assert.AreEqual("YOU DIED", Field<TMP_Text>("_deathLine").text);
            Show(false);
            Assert.AreEqual(weapon, Area(Field<RectTransform>("_weaponBar")));
        }

        [TestCase(640, 608)]
        [TestCase(1280, 800)]
        [TestCase(1920, 1080)]
        public void NormalScreenStaysCentred(int w, int h)
        {
            StartPlay(w,h);
            Show(true);
            Assert.AreEqual(Vector2.zero, Box.anchoredPosition);
            Assert.AreEqual(Vector3.one, Box.localScale);
            Assert.AreEqual(new Vector2(380,64), Box.sizeDelta);
        }

        [Test]
        public void HalfSecondEaseUsesTheHudClockEvenWithoutNewSnapshots()
        {
            StartPlay();
            Show(true);
            Assert.That(Alpha, Is.LessThan(.02f));
            var group = Box.GetComponent<CanvasGroup>();
            Assert.IsFalse(group.blocksRaycasts || group.interactable);
            _ms += 125;
            Frame();
            Assert.That(Alpha, Is.EqualTo(.378f).Within(.012f));
            _ms += 125;
            Show(true);
            Assert.That(Alpha, Is.EqualTo(.685f).Within(.012f));
            _ms += 125;
            Frame();
            Assert.That(Alpha, Is.EqualTo(.907f).Within(.012f));
            _ms += 125;
            Frame();
            Assert.AreEqual(1f, Alpha);
            _ms += 1400;
            Frame();
            Assert.AreEqual(1f, Alpha);
            Assert.IsTrue(Box.gameObject.activeSelf);
        }

        [Test]
        public void ResizeMovesAnExistingLineWithoutRestartingItsFade()
        {
            StartPlay(1280,800);
            Show(true);
            _ms += 250;
            Size(568,320,1,2);
            Frame();
            Assert.That(Alpha, Is.EqualTo(.685f).Within(.012f));
            Assert.Greater(Area(Box).Top, HudRegions.CombatZone(Stage.rect.width, Stage.rect.height).Bottom);
            Size(1280,800,1);
            Frame();
            Assert.AreEqual(Vector2.zero, Box.anchoredPosition);
            Assert.AreEqual(Vector3.one, Box.localScale);
            Assert.That(Alpha, Is.EqualTo(.685f).Within(.012f));
        }

        [Test]
        public void RevivalCanInterruptAFadeAndAnotherFallStartsFresh()
        {
            StartPlay();
            Show(true);
            _ms += 350;
            Show(false);
            _ms += 40;
            Show(true);
            Assert.That(Alpha, Is.LessThan(.02f));
            _ms += 500;
            Frame();
            Assert.AreEqual(1f, Alpha);
            Show(false);
        }

        [Test]
        public void ReducedMotionFinishesTheCurrentFadeAndNeverRewinds()
        {
            StartPlay();
            Show(true);
            _ms += 75;
            Frame();
            Assert.That(Alpha, Is.InRange(.1f, .5f));
            UiMotion.ReducedOverride = true;
            Frame();
            Assert.AreEqual(1f, Alpha);
            UiMotion.ReducedOverride = false;
            Frame();
            Assert.AreEqual(1f, Alpha);
            Show(false);
            UiMotion.ReducedOverride = true;
            Show(true);
            Assert.AreEqual(1f, Alpha);
        }

        [Test]
        public void NoNewFallOnRebindOrTimelineReset()
        {
            StartPlay();
            Show(true);
            _ms += 120;
            Frame();
            Assert.Less(Alpha, .6f);
            _hud.Bind(Field<Session>("_session"));
            Frame();
            Assert.IsTrue(Box.gameObject.activeSelf);
            Assert.AreEqual(1f, Alpha);
            Show(false);
            Show(true);
            Assert.Less(Alpha,.02f);
            typeof(MatchHud).GetMethod("ResetHudTimeline", Fields).Invoke(_hud, null);
            Frame();
            Assert.AreEqual(1f, Alpha);
        }

        [Test]
        public void ResultsTakeOverOnAQuietSocket()
        {
            StartPlay();
            Show(true);
            _ms += 600;
            Frame();
            Field<RectTransform>("_results").gameObject.SetActive(true);
            Frame();
            Assert.IsFalse(Box.gameObject.activeSelf);
            Assert.Zero(_feed.Inputs);
        }
    }
}
