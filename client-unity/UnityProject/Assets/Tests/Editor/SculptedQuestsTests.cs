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
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedQuestsTests
    {
        const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        const BindingFlags Member = BindingFlags.Instance | BindingFlags.NonPublic;
        PropertyInfo _mode;
        object _prior;
        GameObject _host;
        RectTransform _canvas;
        TraderRowsRealOrderEditModeTests.TestTransport _transport;
        Session _session;
        uint _tick;

        [SetUp]
        public void SetUp()
        {
            _mode = typeof(Bootstrap).GetProperty("UseSculpture", Static);
            _prior = _mode.GetValue(null);
            _mode.SetValue(null, true);
            _host = new GameObject("Quest book", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _host.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            _canvas = (RectTransform)_host.transform;
            _canvas.sizeDelta = new Vector2(1440, 900);
            _transport = new TraderRowsRealOrderEditModeTests.TestTransport();
            _session = new Session(_transport, new SessionOptions { Url = "ws://fixture/ws", Profile = "guide", Now = () => 1000 });
            _session.Connect();
            _transport.Deliver(new ServerMsg.Welcome { Protocol = Wire.ProtocolVersion, MatchId = new byte[16],
                Session = new byte[16], PlayerId = 1, TickRate = 20, Map = new MapBlob(5, 5, new byte[25]) });
            _transport.Sent.Clear();
            _tick = 1;
        }

        [TearDown]
        public void TearDown()
        {
            _session?.Leave();
            UnityEngine.Object.DestroyImmediate(_host);
            _mode.SetValue(null, _prior);
        }

        static WireQuestRow Row(uint id, string name, bool active = false) => new WireQuestRow
        {
            Handle = new QuestHandle(id), Def = name, Name = name, GiverLabel = "The keeper at the north crossing",
            GiverX = 66, GiverY = 66, Objective = "Reach the mountain pass", Reward = "Ice Wall",
            Brief = "Follow the river.", ExpiresAt = 61000, OwnerAccepted = active,
            CanAccept = !active, State = active ? QuestRowState.Open : QuestRowState.Preview
        };

        void Deliver(WireQuestRow[] rows, params WireQuestAction[] actions)
        {
            var view = new WireQuestView { Rows = rows, Actions = actions };
            _transport.Deliver(new ServerMsg.State { Tick = _tick++, Items = new StateItem[] { new QuestsState { Available = true, View = view } } });
        }

        QuestJournalView Journal(QuestAcceptLatch latch = null)
        {
            var journal = _host.AddComponent<QuestJournalView>();
            journal.Initialize(_canvas, latch: latch);
            journal.Bind(_session);
            journal.SetVisible(true);
            journal.Refresh();
            return journal;
        }

        WireCommand[] Commands()
        {
            _session.FlushInput();
            return _transport.Sent.Select(frame => ClientMsg.Decode(frame)).OfType<ClientMsg.Input>()
                .SelectMany(input => input.Commands).ToArray();
        }

        [Test]
        public void DetailAndSelectedSealFollowAllDisclosedDefinitionsAndClearOnAnUnknownDefinition()
        {
            var journal = Journal();
            var seen = new HashSet<Sprite>();
            var mark = journal.Root.Find("QuestDetail/QuestDetailMark").GetComponent<Image>();
            string[] ids = {
                "the_warden", "hold_the_fort", "bounty_hunter", "smugglers_run", "two_banners",
                "ember_walk", "the_burning_crown", "let_him_cook", "elite_slayer", "tuber_eats",
                "barrow_run", "the_bargain", "a_cruel_joke", "a_bone_to_pick", "feed_or_hunt",
                "rime_hunt", "watchtowers", "whispers_in_the_brush", "even_skeletons_get_cold", "lost_brother",
                "pilgrims_path", "gatecrasher", "letters", "stay_a_while", "trade_up",
            };
            uint i = 1;
            foreach (var id in ids)
            {
                var a = Row(i++, id);
                var b = Row(i++, "new_definition");
                Deliver(new[] { a, b });
                journal.Refresh();
                journal.SelectQuest(a.Handle);
                Assert.IsTrue(mark.enabled, id);
                Assert.IsFalse(mark.raycastTarget);
                StringAssert.EndsWith("G.quest." + id.Replace('_', '.'), mark.sprite.name);
                Assert.IsTrue(seen.Add(mark.sprite));
                journal.SelectQuest(b.Handle);
                Assert.IsFalse(mark.enabled);
                Assert.IsNull(mark.sprite);
                var seal = journal.Root.GetComponentsInChildren<Image>().Single(x => x.name == "__QuestSeal");
                Assert.AreEqual("QuestRow1", seal.transform.parent.name);
                Assert.IsFalse(seal.raycastTarget);
            }
            Assert.AreEqual(25, seen.Count);
            Assert.IsEmpty(Commands());
        }

        [Test]
        public void QuestCounterAndTabsHaveSeparateRowsAndTheListGrowsWithText()
        {
            Deliver(new[] { Row(1, "even_skeletons_get_cold"), Row(2, "the_burning_crown") });
            var journal = Journal();
            var hud = _host.AddComponent<MatchHud>();
            typeof(MatchHud).GetMethod("AddPlayerFlowTabs", Member).Invoke(hud, new object[] { journal.Root });
            var state = (RectTransform)journal.Root.Find("JournalState");
            var tabs = (RectTransform)journal.Root.Find("TradersTab");
            Assert.Greater(state.anchorMin.y, tabs.anchorMax.y);
            var label = journal.Root.GetComponentsInChildren<TMP_Text>().First(x => x.name == "QuestRowLabel");
            var cell = label.transform.parent.GetComponent<LayoutElement>();
            var update = typeof(QuestJournalView).GetMethod("LateUpdate", Member);
            MythicUi.ApplyTextScale(journal.Root, 1f);
            update.Invoke(journal, null);
            var before = cell.preferredHeight;
            MythicUi.ApplyTextScale(journal.Root, 1.5f);
            update.Invoke(journal, null);
            Assert.Greater(cell.preferredHeight, before);
            Assert.IsNotNull(cell.GetComponent<LedgerInkFocus>());
            Assert.LessOrEqual(label.fontSizeMin, 12);
        }

        [Test]
        public void TrackerLimitsRowsAndKeepsTheCountdownIndependentOfTheJournal()
        {
            _transport.Deliver(new ServerMsg.Snapshot { Tick = _tick++, Phase = (byte)MatchPhase.Active,
                Me = new WireSelf { Id = 1, X = 64, Y = 64, Faction = 1, Hp = 100, MaxHp = 100, Status = 1 } });
            var rows = Enumerable.Range(1, 5).Select(i => Row((uint)i, "hold_the_fort", true)).ToArray();
            Deliver(rows);
            var tracker = new QuestTrackerView(_canvas);
            tracker.Refresh(_session, true, 166, 405, .65f);
            Assert.AreEqual(3, tracker.Rows);
            Assert.IsTrue(tracker.Root.GetComponentsInChildren<TMP_Text>().Any(x => x.text.Contains("+2")));
            var frame = tracker.Root.Find("__QuestEdge");
            Assert.IsNotNull(frame);
            for (int i = 0; i < 10; i++) tracker.Refresh(_session, true, 166, 405, .1f);
            Assert.AreEqual(1, tracker.Root.GetComponentsInChildren<Image>().Count(x => x.name == "__QuestEdge"));
            tracker.Refresh(_session, false, 166, 405, .65f);
            Assert.AreEqual(0, tracker.Rows);
        }

        [Test]
        public void TimeWarningAndAcceptFollowTheSameOfferAndLatch()
        {
            var row = Row(6, "rime_hunt");
            Deliver(new[] { row });
            var latch = new QuestAcceptLatch();
            var journal = Journal(latch);
            journal.SelectQuest(row.Handle);
            var offer = new QuestOfferCard(_canvas, latch, () => { }, () => { });
            var delivered = _session.Collections.Quests.Rows[0];
            offer.Open(delivered, 1, 0);
            offer.Place(HudRegions.OfferCard(900, 160, 0, offer.WantedHeight, 780));
            offer.Tick(.8f);
            var ends = offer.Root.GetComponentsInChildren<TMP_Text>().Single(x => x.text.StartsWith("Ends in"));
            var quiet = ends.color;
            offer.Refresh(delivered, 1, 40000);
            Assert.AreNotEqual(quiet, ends.color);
            Assert.AreEqual((Color)UiTheme.Current.Warning, ends.color);
            offer.Refresh(delivered, 1, 53000);
            Assert.AreEqual((Color)UiTheme.Current.Danger, ends.color);
            Assert.IsTrue(journal.TryAccept(row.Handle));
            offer.MarkAccepting();
            Assert.IsTrue(offer.Accepting);
            Assert.IsFalse(offer.Root.Find("Footer/Accept").GetComponent<Button>().interactable);
            Assert.IsFalse(journal.TryAccept(row.Handle));
            Assert.IsFalse(delivered.OwnerAccepted);
            var command = Commands().Single();
            Assert.AreEqual(CommandKind.QuestAccept, command.Kind);
            Assert.AreEqual(row.Handle, command.QuestRef);
        }

        [Test]
        public void TrackingAndFirstAbandonPressNeverSendAnAbandon()
        {
            var row = Row(2, "the_warden", true);
            var action = new WireQuestAction { Quest = row.Handle, Action = 1, Target = 0, Label = "Abandon" };
            Deliver(new[] { row }, action);
            var journal = Journal();
            journal.SelectQuest(row.Handle);
            var button = journal.Root.Find("QuestDetail/AbandonQuest").GetComponent<Button>();
            journal.Root.Find("QuestDetail/TrackQuest").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(row.Handle, journal.TrackedQuest);
            button.onClick.Invoke();
            Assert.AreEqual("Confirm abandon", button.GetComponentInChildren<TMP_Text>().text);
            Assert.IsEmpty(Commands());
            button.onClick.Invoke();
            var command = Commands().Single();
            Assert.AreEqual(CommandKind.QuestInteract, command.Kind);
            Assert.AreEqual(row.Handle, command.QuestRef);
            Assert.AreEqual(1, command.QuestAction);
        }

        [Test]
        public void RivalSealsFollowActorOrderAndAreAbsentWhileTrackingAHiddenRival()
        {
            var hunt = _host.AddComponent<SentencedHuntPanel>();
            hunt.Initialize(_canvas);
            var me = new WireSelf { Id = 1, X = 64, Y = 64, Faction = 1, Hp = 100, MaxHp = 100, Status = 1 };
            var rivals = Enumerable.Range(0, 5).Select(i => new WireActor
                { Id = (uint)i + 2, Status = 1, X = 70 + i, Y = 66, Faction = (byte)i, HpPct = 86 }).ToArray();
            _transport.Deliver(new ServerMsg.Snapshot { Tick = _tick++, Phase = (byte)MatchPhase.Active, Me = me, Actors = rivals });
            hunt.Refresh(_session, true);
            string[] names = { "eldra", "varr", "moss", "torven", "solvi" };
            for (int i = 0; i < names.Length; ++i)
            {
                var icon = hunt.Root.Find("Rival" + i + "/FactionIcon").GetComponent<Image>();
                Assert.IsTrue(icon.isActiveAndEnabled);
                Assert.IsFalse(icon.raycastTarget);
                StringAssert.Contains(names[i] + ".faction.seal", icon.sprite.name);
            }
            me.HuntTarget = 12;
            _transport.Deliver(new ServerMsg.Snapshot { Tick = _tick++, Phase = (byte)MatchPhase.Active, Me = me, Actors = Array.Empty<WireActor>() });
            typeof(SentencedHuntPanel).GetField("_nextRefresh", Member).SetValue(hunt, 0f);
            hunt.Refresh(_session, true);
            Assert.IsFalse(hunt.Root.GetComponentsInChildren<Image>().Any(x => x.name == "FactionIcon"));
            Assert.IsEmpty(Commands());
        }

        [Test]
        public void ComparisonModeKeepsTheOriginalControls()
        {
            _mode.SetValue(null, false);
            var journal = Journal();
            var tracker = new QuestTrackerView(_canvas);
            var offer = new QuestOfferCard(_canvas, new QuestAcceptLatch(), () => { }, () => { });
            foreach (var panel in new[] { journal.Root, tracker.Root, offer.Root })
                Assert.IsNull(panel.Find("__QuestEdge"));
            Assert.IsNull(journal.Root.Find("QuestDetail/QuestDetailMark"));
            Assert.IsNotNull(offer.Root.Find("Footer/Accept").GetComponent<Button>());
        }
    }
}
