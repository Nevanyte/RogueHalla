using System;
using System.Collections.Generic;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;

namespace Roguehalla.Net.Tests
{
    /// <summary>The three displays agree after a full replacement, including an empty one.</summary>
    public sealed class QuestDirectionTests
    {
        static WireQuestRow Row(uint n, string key, bool active = true, bool ready = false) => new WireQuestRow
        {
            Handle = new QuestHandle(n), Def = key, Name = key, State = QuestRowState.Open,
            GiverLabel = "Mira", GiverX = n * 5, GiverY = 25, Objective = "Find the mark", Brief = "", Reward = "",
            OwnerAccepted = active, OwnerReady = ready, CanAccept = !active
        };

        static QuestView Journal(WireQuestRow[] rows, WireQuestObjective[] points = null, WireQuestAction[] actions = null)
        {
            var link = new FakeTransport();
            var session = new Session(link, new SessionOptions
                { Url = "ws://x/ws", Profile = "p", Ticket = Array.Empty<byte>(), Now = () => 0 });
            session.Connect();
            link.Open();
            link.Deliver(new ServerMsg.Welcome { Protocol = Wire.ProtocolVersion, MatchId = new byte[16],
                Session = new byte[16], PlayerId = 1, TickRate = 40, Map = new MapBlob(4, 4, new byte[16]) });
            link.Deliver(new ServerMsg.State { Tick = 1, Items = new StateItem[]
            {
                new QuestsState { Available = true, View = new WireQuestView
                {
                    OwnerRoster = new RosterId(7),
                    Roster = new[] { new WireQuestRosterEntry { Id = new RosterId(7), Label = "owner" } },
                    Rows = rows, Objectives = points ?? Array.Empty<WireQuestObjective>(),
                    Actions = actions ?? Array.Empty<WireQuestAction>()
                } }
            } });
            var result = session.Collections.Quests;
            session.Leave();
            return result;
        }

        [Test]
        public void ATrackedQuestSurvivesTheThreeRowCutAndExpiryFallsBackToTheUrgentQuest()
        {
            var last = Row(5, "barrow_run");
            var timed = Row(3, "letters");
            timed.ExpiresAt = 3500;
            var view = Journal(new[] { Row(1, "watchtowers"), Row(2, "the_warden"), timed, Row(4, "lost_brother"), last });
            var rows = new List<QuestTrackerRow>();
            Assert.AreEqual(5, QuestTracker.Build(view, 500, rows, last.Handle));
            Assert.AreEqual(3, rows.Count);
            Assert.AreSame(rows[0].Quest, QuestDirection.Focus(view, last.Handle));
            Assert.AreEqual(last.Def, rows[0].Quest.Def);
            Assert.AreEqual(3, rows[1].SecondsLeft);
            StringAssert.StartsWith(last.Name, QuestMapGuide.Copy(view, last.Handle));
            view = Journal(new[] { Row(1, "watchtowers"), timed });
            Assert.AreEqual(timed.Def, QuestDirection.Focus(view, last.Handle).Def);
            Assert.IsNull(QuestDirection.Focus(Journal(Array.Empty<WireQuestRow>()), last.Handle));
        }

        [Test]
        public void AnUnresolvedBrushSearchAllowsOtherRegionsWithoutPromisingAThirdLocation()
        {
            var row = Row(7, "whispers_in_the_brush");
            row.Objective = "Search bushes up close";
            row.OwnerProgress = 2;
            var view = Journal(new[] { row });
            var step = QuestDirection.Read(view, view.Rows[0]);
            Assert.IsTrue(step.SearchingBrush);
            StringAssert.Contains("bushes", step.Step);
            StringAssert.Contains("any region", step.Step);
            Assert.LessOrEqual(step.Step.Length, QuestTracker.ObjectiveChars);
            StringAssert.Contains(step.Step, QuestMapGuide.Copy(view));
            StringAssert.Contains("Grass marks", QuestMapGuide.Copy(view));
            Assert.IsFalse(step.HasPoint);
            StringAssert.DoesNotContain("start in Rime", QuestMapGuide.Copy(view));

            row.Objective = "Pick up hidden token";
            view = Journal(new[] { row }, new[] { new WireQuestObjective { Quest = row.Handle, X = 19, Y = 28 } });
            step = QuestDirection.Read(view, view.Rows[0]);
            Assert.That(step.Step, Is.EqualTo(row.Objective));
            Assert.IsTrue(step.HasPoint);
            StringAssert.DoesNotContain("Grass marks", QuestMapGuide.Copy(view));

            row.Objective = "Wait for gates to reopen";
            view = Journal(new[] { row });
            step = QuestDirection.Read(view, view.Rows[0]);
            Assert.That(step.Step, Is.EqualTo(row.Objective));
            Assert.IsFalse(step.SearchingBrush);
        }

        [TestCase("whispers_in_the_brush")]
        [TestCase("gatecrasher")]
        [TestCase("bounty_hunter")]
        public void NoRevealedPointNeverRetainsAPreviousPinOrUsesAnotherPlayersTarget(string key)
        {
            var owner = Row(1, key);
            var other = Row(2, "letters");
            var target = new WireQuestObjective { Quest = owner.Handle, X = 86, Y = 119 };
            var visible = Journal(new[] { owner, other }, new[] { target });
            Assert.AreEqual(86, QuestDirection.Read(visible, visible.Rows[0]).X);
            Assert.IsFalse(QuestDirection.Read(visible, visible.Rows[0]).SearchingBrush);
            target.Quest = other.Handle;
            var hidden = Journal(new[] { owner, other }, new[] { target },
                new[] { new WireQuestAction { Quest = other.Handle, Action = 3, Label = "Take" } });
            var step = QuestDirection.Read(hidden, hidden.Rows[0]);
            Assert.IsFalse(step.HasPoint);
            Assert.AreEqual(key == "whispers_in_the_brush", step.SearchingBrush);
            Assert.AreEqual(step.SearchingBrush, QuestMapGuide.Copy(hidden).Contains("Grass marks"));
            Assert.IsFalse(step.Interaction);
            Assert.AreEqual(0, step.X);
        }

        [Test]
        public void ASelectedOfferWinsAtSharedGiversOnlyWhileItIsAvailable()
        {
            var close = Row(1, "pilgrims_path", false);
            var selected = Row(2, "gatecrasher", false);
            var view = Journal(new[] { close, selected });
            Assert.AreEqual(selected.Handle, QuestOffer.Pick(view, 5, 25, out int reach, selected.Handle).Handle);
            Assert.AreEqual(2, reach);
            Assert.AreEqual(close.Handle, QuestOffer.Pick(view, 5, 25, out _).Handle);
            selected.CanAccept = false;
            view = Journal(new[] { close, selected });
            Assert.AreEqual(close.Handle, QuestOffer.Pick(view, 5, 25, out reach, selected.Handle).Handle);
            Assert.AreEqual(1, reach);
        }

        [Test]
        public void BannerChoiceUsesGiverAndASelectionReplacesThePin()
        {
            var banner = Row(1, "two_banners");
            var choosing = Journal(new[] { banner }, actions: new[] { new WireQuestAction
                { Quest = banner.Handle, Action = 2, Target = 1, Label = "Carry the rival banner" } });
            var step = QuestDirection.Read(choosing, choosing.Rows[0]);
            Assert.AreEqual(banner.GiverX, step.X);
            Assert.IsTrue(step.Interaction);
            var taken = Journal(new[] { banner }, new[] { new WireQuestObjective { Quest = banner.Handle, X = 64, Y = 100 } });
            Assert.AreEqual(64, QuestDirection.Read(taken, taken.Rows[0]).X);
        }

        [Test]
        public void InRangePickupWinsWithoutReorderingOrInventingAPin()
        {
            var row = Row(1, "ember_walk");
            var points = new[]
            {
                new WireQuestObjective { Quest = row.Handle, X = 20, Y = 20 },
                new WireQuestObjective { Quest = row.Handle, X = 30, Y = 20 },
                new WireQuestObjective { Quest = row.Handle, X = 30, Y = 40 }
            };
            var action = new WireQuestAction { Quest = row.Handle, Action = 3, Target = 2,
                Label = "Collect ember token", Points = new[] { 30d, 40d } };
            var view = Journal(new[] { row }, points, new[] { action });
            var guide = QuestDirection.Read(view, view.Rows[0]);
            Assert.IsTrue(guide.Interaction);
            Assert.IsTrue(guide.ActionAtPin);
            Assert.AreEqual(40, guide.Y);
            Assert.AreEqual(20, view.Objectives[0].X);
            Assert.AreEqual(2, view.Actions[0].Target);
            var replaced = Journal(new[] { row }, new[] { points[0] }, new[] { action });
            Assert.AreEqual(20, QuestDirection.Read(replaced, replaced.Rows[0]).X);
            Assert.IsFalse(QuestDirection.Read(replaced, replaced.Rows[0]).ActionAtPin);
            var empty = Journal(new[] { row }, actions: new[] { action });
            Assert.IsFalse(QuestDirection.Read(empty, empty.Rows[0]).HasPoint);
        }

        [Test]
        public void CashOutHereDoesNotSignalArrivalAtTheNextTrader()
        {
            var trader = Row(2, "trade_up");
            var pin = new WireQuestObjective { Quest = trader.Handle, X = 165, Y = 48 };
            var cash = new WireQuestAction { Quest = trader.Handle, Action = 4,
                Label = "Cash out", Points = new[] { 50d, 48d } };
            var view = Journal(new[] { trader }, new[] { pin }, new[] { cash });
            var step = QuestDirection.Read(view, view.Rows[0]);
            Assert.IsTrue(step.Interaction);
            Assert.IsFalse(step.ActionAtPin);
            Assert.AreEqual(165, step.X);
        }

        [Test]
        public void ARewardChoiceIsDifferentFromWalkingBack()
        {
            var letter = Row(1, "letters", ready: true);
            var view = Journal(new[] { letter }, new[] { new WireQuestObjective { Quest = letter.Handle, X = 96, Y = 100 } },
                new[] { new WireQuestAction { Quest = letter.Handle, Action = 8, Target = 2, Label = "Leave" } });
            var step = QuestDirection.Read(view, view.Rows[0]);
            Assert.IsTrue(step.Choosing);
            Assert.IsFalse(step.Interaction);
            StringAssert.Contains("Choose your reward", QuestMapGuide.Copy(view));
        }
    }
}
