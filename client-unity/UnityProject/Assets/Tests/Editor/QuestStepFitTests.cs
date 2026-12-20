using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class QuestStepFitTests
    {
        static readonly PropertyInfo Art = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.NonPublic | BindingFlags.Static);
        const BindingFlags Fields = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        static readonly QuestHandle Quest = new QuestHandle(71);
        static readonly PickupHandle Travel = new PickupHandle(5);
        readonly List<WireCommand> _sent = new List<WireCommand>();
        GameObject _root, _events;
        EventSystem _prior;
        UiTheme _theme;
        MatchHud _hud;
        Session _session;
        Transport _wire;
        bool _oldMode;
        uint _tick;

        sealed class Transport : ITransport
        {
            public event Action Opened;
            public event Action<byte[]> Received;
            public event Action<string> Closed;
            public List<WireCommand> Sent;
            public void Connect(string url) { }
            public void Poll() { }
            public void Close() => Closed?.Invoke("closed");
            public void Open() => Opened?.Invoke();
            public void Deliver(ServerMsg m) => Received?.Invoke(m.Encode());
            public void Send(byte[] bytes)
            {
                if (ClientMsg.Decode(bytes) is ClientMsg.Input batch) Sent.AddRange(batch.Commands);
            }
        }

        [SetUp]
        public void Start()
        {
            _oldMode = (bool)Art.GetValue(null);
            Art.SetValue(null, true);
            _theme = UiTheme.Current;
            UiTheme.Current = UiTheme.Placeholder();
            _prior = EventSystem.current;
            _events = new GameObject("Step events", typeof(UiInputRoutingEventSystem));
            EventSystem.current = _events.GetComponent<UiInputRoutingEventSystem>();
            _root = new GameObject("Step fixture");
            var client = _root.AddComponent<MatchClient>();
            client.enabled = false;
            _wire = new Transport { Sent = _sent };
            _session = new Session(_wire, new SessionOptions { Url = "ws://test/ws", Profile = "reader", Now = () => 1000 });
            typeof(MatchClient).GetMethod("InitializeLayoutReview", Fields).Invoke(client, new object[] { _session });
            _hud = client.Hud;
            // Edit Mode skips the player’s initial fold pass. Use the same closed
            // champion tab as the clean Web profile, without storing a preference.
            typeof(MatchHud).GetMethod("ApplyFolds", Fields).Invoke(_hud, new object[] { true, true });
            _session.Connect();
            _wire.Open();
            _wire.Deliver(new ServerMsg.Welcome { Protocol = Wire.ProtocolVersion, MatchId = new byte[16],
                Session = new byte[16], PlayerId = 1, TickRate = 40, ServerMs = 50, Map = new MapBlob(32, 32, new byte[1024]) });
            _tick = 1;
            _sent.Clear();
        }

        [TearDown]
        public void Stop()
        {
            UnityEngine.Object.DestroyImmediate(_root);
            UnityEngine.Object.DestroyImmediate(_events);
            if (_prior != null) EventSystem.current = _prior;
            UiTheme.Current = _theme;
            Art.SetValue(null, _oldMode);
        }

        T Part<T>(string name) => (T)typeof(MatchHud).GetField(name, Fields).GetValue(_hud);

        void Layout(int width, int height, float scale, float size)
        {
            // Change the review instance only, leaving the saved preferences alone.
            var prefs = Part<UiDisplayPreferences>("_uiPrefs");
            typeof(UiDisplayPreferences).GetProperty("MinimapScale").SetValue(prefs, size);
            float factor = HudLayout.CanvasScalerFactor(width, height);
            Part<HudStage>("_stageScaler").Apply(width, height, factor);
            Part<HudStage>("_chromeScaler").Apply(width, height, factor);
            var view = HudLayout.Viewport(width, height);
            typeof(MatchHud).GetMethod("ApplyLegacyViewport", Fields).Invoke(_hud, new object[] { view });
            MythicUi.ApplyTextScale(_hud.transform, scale);
            Assert.AreEqual(HudLayout.SculptedMinimapSize(view.UiWidth, view.UiHeight, size),
                _hud.TacticalMap.MinimapRoot.rect.width, .01f);
        }

        void Deliver(string id, string name, string step, string action, bool nearby)
        {
            ++_tick;
            _wire.Deliver(new ServerMsg.Snapshot { Tick = _tick, ServerTimeOverrideMs = 1000, Phase = 1,
                Me = new WireSelf { Id = 1, X = 64, Y = 64, Hp = 100, MaxHp = 100, Status = 1, Weapon = 0 } });
            var row = new WireQuestRow { Handle = Quest, State = QuestRowState.Open, OwnerAccepted = true,
                Name = name, Def = id, GiverX = 64, GiverY = 64, GiverLabel = "Giver",
                Brief = "Quest", Objective = step, Reward = "Spell", ExpiresAt = 61000 };
            WireQuestAction Offer(byte kind, byte target, string title) => new WireQuestAction {
                Quest = Quest, Action = kind, Target = target, Points = new[] { 64.0, 64.0 }, Label = title };
            var actions = !nearby ? Array.Empty<WireQuestAction>() : id == "two_banners" ?
                new[] { Offer(2, 0, action), Offer(2, 1, "Carry the rival banner") } : new[] { Offer(3, 0, action) };
            var point = new WireQuestObjective { Quest = Quest, X = 64, Y = 64 };
            _wire.Deliver(new ServerMsg.State { Tick = _tick, Items = new StateItem[] {
                new PropsState { Rows = new[] { new WireProp { Handle = Travel, X = 64, Y = 64, Kind = PropKind.Cannon } },
                    Focus = nearby ? new WireFocus { Handle = Travel } : (WireFocus?)null },
                new QuestsState { Available = true, View = new WireQuestView { Rows = new[] { row },
                    Actions = actions, Objectives = new[] { point } } }
            } });
            typeof(MatchHud).GetMethod("LateUpdate", Fields).Invoke(_hud, null);
            typeof(MatchHud).GetMethod("TickPlayerFlows", Fields).Invoke(_hud, null);
            // Run the two components in HUD order through the end of the frame.
            var map = _hud.TacticalMap;
            map.Tick();
            typeof(TacticalMapController).GetMethod("LateUpdate", Fields)?.Invoke(map, null);
            Canvas.ForceUpdateCanvases();
        }

        static Rect Bounds(RectTransform node, Transform stage)
        {
            var low = stage.InverseTransformPoint(node.TransformPoint(node.rect.min));
            var high = stage.InverseTransformPoint(node.TransformPoint(node.rect.max));
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        static void Read(RectTransform strip, string step, float size)
        {
            Assert.IsTrue(strip.gameObject.activeInHierarchy, step);
            var caption = strip.Find("Action").GetComponent<TMP_Text>();
            caption.ForceMeshUpdate();
            Assert.AreEqual(step, caption.text);
            Assert.AreEqual(step.Length, caption.textInfo.characterCount);
            Assert.IsFalse(caption.isTextTruncated);
            Assert.GreaterOrEqual(caption.fontSize, size - .02f, "Direction shrank near the cannon");
            Assert.AreEqual("Here", strip.Find("Bearing/Direction").GetComponent<TMP_Text>().text);
            Assert.IsFalse(strip.GetComponentsInChildren<Graphic>().Any(g => g.raycastTarget),
                "Reading an instruction must not intercept a click");
            float edge = Bounds((RectTransform)strip.Find("Bearing"), strip).xMin;
            for (int i = 0; i < caption.textInfo.characterCount; ++i)
            {
                var letter = caption.textInfo.characterInfo[i];
                if (!letter.isVisible) continue;
                var left = strip.InverseTransformPoint(caption.transform.TransformPoint(letter.bottomLeft));
                var right = strip.InverseTransformPoint(caption.transform.TransformPoint(letter.topRight));
                Assert.GreaterOrEqual(left.x, strip.rect.xMin - .5f);
                Assert.LessOrEqual(right.x, edge + .5f, step);
            }
        }

        [TestCase(640, 360, 1f)]
        [TestCase(640, 360, 1.5f)]
        [TestCase(640, 400, 1f)]
        [TestCase(640, 400, 1.5f)]
        [TestCase(960, 600, 1f)]
        [TestCase(960, 600, 1.5f)]
        [TestCase(1280, 800, 1f)]
        [TestCase(1280, 800, 1.5f)]
        public void StepClearsNearbyPromptsAndReturnsWhenFocusChanges(int width, int height, float scale)
        {
            var map = _hud.TacticalMap.MinimapRoot;
            var strip = (RectTransform)map.Find("QuestStep");
            var caption = strip.Find("Action").GetComponent<TMP_Text>();
            var left = Part<Button>("_pickup");
            var right = Part<Button>("_questActionLauncher");
            var conflicts = new List<string>();
            void Check(string id, string name, string step, string title)
            {
                Deliver(id, name, step, title, false);
                var home = strip.anchoredPosition;
                var normal = strip.sizeDelta;
                Assert.AreEqual(21f, home.y, .01f);
                float size = caption.fontSize;
                Deliver(id, name, step, title, true);
                Assert.IsTrue(left.gameObject.activeInHierarchy && right.gameObject.activeInHierarchy);
                Assert.IsTrue(left.IsInteractable() && right.IsInteractable());
                var a = Bounds((RectTransform)left.transform, map);
                var b = Bounds((RectTransform)right.transform, map);
                var band = Bounds(strip, map);
                Debug.Log($"StepFit {width}x{height} text {scale} {name} map {map.rect.width} rect {map.rect} step {band} pickup {a} quest {b}");
                if (width == 640)
                    Assert.AreEqual(147.6f, b.width * .8f, 1f, "Check the actual folded Web prompt width");
                Assert.Less(a.xMax, b.xMin);
                Assert.GreaterOrEqual(band.yMin, map.rect.yMax);
                if (band.Overlaps(a) || band.Overlaps(b))
                    conflicts.Add($"{name} at map width {map.rect.width}, step {band}, travel {a}, quest {b}");
                Read(strip, step, size);
                Deliver(id, name, step, title, false);
                Assert.IsFalse(right.gameObject.activeInHierarchy);
                Assert.AreEqual(home, strip.anchoredPosition);
                Assert.AreEqual(normal, strip.sizeDelta);
            }
            foreach (float size in new[] { 1f, .75f, 1f })
            {
                Layout(width, height, scale, size);
                Check("smugglers_run", "Smuggler's Run", "Pick up the parcel", "Take the parcel");
                Check("letters", "Letters", "Deliver letter before lock", "Deliver the letter");
                Check("two_banners", "Two Banners", "Choose a banner at giver", "Carry the Gallows banner");
                // Stress the lane with a long direction and another nearby interaction.
                Check("the_bargain", "The Bargain", "Bring 8 stacks or spare weapon", "Talk to the hag");
            }
            Assert.IsEmpty(conflicts, string.Join("\n", conflicts));
        }

        [TestCase(360)]
        [TestCase(400)]
        public void ButtonsStillDispatchSeparateCommandsAfterResizingInPlace(int height)
        {
            foreach (float size in new[] { 1f, .75f })
            {
                Layout(640, height, 1.5f, size);
                Deliver("smugglers_run", "Smuggler's Run", "Pick up the parcel", "Take the parcel", true);
            }
            var click = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            Part<Button>("_pickup").OnPointerClick(click);
            _session.FlushInput();
            Assert.AreEqual(CommandKind.Pickup, _sent.Single().Kind);
            Assert.AreEqual(Travel, _sent.Single().PickupRef);
            _sent.Clear();
            Part<Button>("_questActionLauncher").OnPointerClick(click);
            var choice = Part<List<Button>>("_nearbyQuestButtons").First();
            Assert.IsTrue(choice.gameObject.activeInHierarchy);
            choice.OnPointerClick(click);
            _session.FlushInput();
            var action = _sent.Single();
            Assert.AreEqual(CommandKind.QuestInteract, action.Kind);
            Assert.AreEqual(Quest, action.QuestRef);
            Assert.AreEqual(3, action.QuestAction);
            Assert.AreEqual(0, action.QuestTarget);
        }
    }
}
