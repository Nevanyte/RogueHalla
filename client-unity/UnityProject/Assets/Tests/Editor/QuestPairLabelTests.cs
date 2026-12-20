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
    public sealed class QuestPairLabelTests
    {
        const string Parcel = "Take the parcel · Smuggler's Run";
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
            _theme = UiTheme.Current;
            UiTheme.Current = UiTheme.Placeholder();
            _prior = EventSystem.current;
            _events = new GameObject("Pair events", typeof(UiInputRoutingEventSystem));
            EventSystem.current = _events.GetComponent<UiInputRoutingEventSystem>();
            _root = new GameObject("Pair fixture");
            var client = _root.AddComponent<MatchClient>();
            client.enabled = false;
            _wire = new Transport { Sent = _sent };
            _session = new Session(_wire, new SessionOptions { Url = "ws://test/ws", Profile = "reader", Now = () => 1000 });
            typeof(MatchClient).GetMethod("InitializeLayoutReview", Fields).Invoke(client, new object[] { _session });
            _hud = client.Hud;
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
        }

        T Part<T>(string name) => (T)typeof(MatchHud).GetField(name, Fields).GetValue(_hud);

        void Layout(int width, float scale)
        {
            int height = width * 5 / 8;
            float factor = HudLayout.CanvasScalerFactor(width, height);
            Part<HudStage>("_stageScaler").Apply(width, height, factor);
            Part<HudStage>("_chromeScaler").Apply(width, height, factor);
            MythicUi.ApplyTextScale(_hud.transform, scale);
        }

        void Deliver(bool cannon, bool longAction = false)
        {
            ++_tick;
            _wire.Deliver(new ServerMsg.Snapshot { Tick = _tick, ServerTimeOverrideMs = 1000, Phase = 1,
                Me = new WireSelf { Id = 1, X = 64, Y = 64, Hp = 100, MaxHp = 100, Status = 1, Weapon = 0 } });
            var row = new WireQuestRow { Handle = Quest, State = QuestRowState.Open, OwnerAccepted = true,
                Name = longAction ? "Whispers in the Brush" : "Smuggler's Run",
                Def = longAction ? "whispers_in_the_brush" : "smugglers_run", GiverX = 160, GiverY = 160,
                GiverLabel = "Giver", Brief = "Quest", Objective = "Collect", Reward = "Spell", ExpiresAt = 61000 };
            var act = new WireQuestAction { Quest = Quest, Action = 3, Target = 0, Points = new[] { 64.0, 64.0 },
                Label = longAction ? "Collect hidden token" : "Take the parcel" };
            _wire.Deliver(new ServerMsg.State { Tick = _tick, Items = new StateItem[] {
                new PropsState { Rows = new[] { new WireProp { Handle = Travel, X = 64, Y = 64, Kind = PropKind.Cannon } },
                    Focus = cannon ? new WireFocus { Handle = Travel } : (WireFocus?)null },
                new QuestsState { Available = true, View = new WireQuestView { Rows = new[] { row }, Actions = new[] { act } } }
            } });
            typeof(MatchHud).GetMethod("LateUpdate", Fields).Invoke(_hud, null);
            typeof(MatchHud).GetMethod("TickPlayerFlows", Fields).Invoke(_hud, null);
            var label = Part<TMP_Text>("_questActionCaption");
            label.GetComponent<MythicTextScale>().Refit();
            label.ForceMeshUpdate();
        }

        // Check the geometry that TextMeshPro actually emits, including the scale
        // of any inset content inside the launcher. Preferred sizes alone missed this.
        void Read(string caption, bool paired, float minimum)
        {
            var launcher = Part<Button>("_questActionLauncher");
            var box = (RectTransform)launcher.transform;
            var key = Part<RectTransform>("_questInteractKey");
            var text = Part<TMP_Text>("_questActionCaption");
            Assert.IsTrue(launcher.IsInteractable() && box.gameObject.activeInHierarchy);
            Assert.AreEqual(caption, text.text);
            Assert.AreEqual(paired ? "Click" : "F", Part<TMP_Text>("_questKeyLabel").text);
            Assert.AreEqual(paired, Part<Button>("_pickup").gameObject.activeInHierarchy);
            var lines = text.textInfo.lineCount;
            float effective = text.fontSize * text.transform.lossyScale.y / box.lossyScale.y;
            var right = box.InverseTransformPoint(key.TransformPoint(key.rect.max)).x;
            TestContext.WriteLine($"{caption} / {effective:F2} local units / {lines} lines / {box.rect}");
            Assert.AreEqual(caption.Length, text.textInfo.characterCount);
            Assert.That(effective, Is.GreaterThanOrEqualTo(minimum));
            Assert.That(lines, Is.InRange(1, 2));
            for (int i = 0; i < text.textInfo.characterCount; i++)
            {
                var letter = text.textInfo.characterInfo[i];
                if (!letter.isVisible) continue;
                var low = box.InverseTransformPoint(text.transform.TransformPoint(letter.bottomLeft));
                var high = box.InverseTransformPoint(text.transform.TransformPoint(letter.topRight));
                Assert.That(low.x, Is.GreaterThanOrEqualTo(right - .5f), $"Key overlaps letter {i}");
                Assert.That(high.x, Is.LessThanOrEqualTo(box.rect.xMax + .5f), $"Letter {i} over right edge");
                Assert.That(low.y, Is.GreaterThanOrEqualTo(box.rect.yMin - .5f), $"Letter {i} below button");
                Assert.That(high.y, Is.LessThanOrEqualTo(box.rect.yMax + .5f), $"Letter {i} above button");
            }
        }

        [TestCase(1f)]
        [TestCase(1.5f)]
        public void ParcelUsesAvailableHeightAndStillFitsAfterResize(float scale)
        {
            Layout(640, scale);
            Deliver(true);
            Read(Parcel, true, 13f);
            Assert.AreEqual(2, Part<TMP_Text>("_questActionCaption").textInfo.lineCount);
            Deliver(true, true);
            Read("Collect hidden token · Whispers in the Brush", true, 10f);
            Deliver(false);
            Read(Parcel, false, 12f);
            Layout(960, scale);
            Deliver(true);
            Read(Parcel, true, 10f);
            Layout(640, scale);
            Deliver(true);
            Read(Parcel, true, 13f);
        }

        [TestCase(640, 1f)]
        [TestCase(640, 1.5f)]
        [TestCase(960, 1f)]
        [TestCase(960, 1.5f)]
        public void TravelAndQuestUseSeparateControlsAndCommands(int width, float scale)
        {
            Layout(width, scale);
            Deliver(true);
            var left = Part<Button>("_pickup");
            var right = Part<Button>("_questActionLauncher");
            Assert.IsTrue(left.IsInteractable() && right.IsInteractable());
            var a = (RectTransform)left.transform;
            var b = (RectTransform)right.transform;
            Assert.Less(a.TransformPoint(a.rect.max).x, b.TransformPoint(b.rect.min).x);
            left.onClick.Invoke();
            _session.FlushInput();
            Assert.AreEqual(CommandKind.Pickup, _sent.Single().Kind);
            Assert.AreEqual(Travel, _sent.Single().PickupRef);
            _sent.Clear();
            right.onClick.Invoke();
            var choice = Part<List<Button>>("_nearbyQuestButtons").First();
            Assert.IsTrue(choice.gameObject.activeInHierarchy);
            Assert.AreEqual(Parcel, choice.GetComponentInChildren<TMP_Text>().text);
            choice.onClick.Invoke();
            _session.FlushInput();
            var action = _sent.Single();
            Assert.AreEqual(CommandKind.QuestInteract, action.Kind);
            Assert.AreEqual(Quest, action.QuestRef);
            Assert.AreEqual(3, action.QuestAction);
            Assert.AreEqual(0, action.QuestTarget);
        }
    }
}
