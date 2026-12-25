using System;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;

namespace Roguehalla.Net.Tests
{
    public sealed class QuestForageOracleTests
    {
        [TestCase(true, false, false)]
        [TestCase(true, true, true)]
        [TestCase(false, false, true)]
        public void UseTheFirstSiteOfThisQuestEvenBesideASparePickup(bool carrying, bool atForager, bool here)
        {
            var handle = new QuestHandle(7);
            var row = new WireQuestRow
            {
                Handle = handle, Name = "Feed or Hunt", Def = "feed_or_hunt", State = QuestRowState.Open,
                OwnerAccepted = true, Objective = carrying ? "Feed the Warren Forager" : "Gather feed for forager",
                GiverLabel = "Keeper", Brief = "", Reward = ""
            };
            var other = new WireQuestObjective { Quest = new QuestHandle(5), X = 100, Y = 250 };
            var letter = new WireQuestRow
            {
                Handle = other.Quest, Name = "Letters", Def = "letters", State = QuestRowState.Open,
                OwnerAccepted = true, Objective = "Deliver", GiverLabel = "Mira", Brief = "", Reward = ""
            };
            var gather = new WireQuestObjective { Quest = handle, X = 1251, Y = 4032 };
            var forager = new WireQuestObjective { Quest = handle, X = 1840, Y = 2864 };
            var contact = atForager ? forager : gather;
            var expected = carrying ? forager : gather;
            var action = new WireQuestAction
            {
                Quest = handle, Action = 3, Label = atForager ? "Feed" : "Gather feed",
                Points = new[] { contact.X, contact.Y }
            };
            var view = Journal(new[] { row, letter }, new[] { other, expected, carrying ? gather : forager }, new[] { action });
            var step = QuestDirection.Read(view, view.Rows[0]);
            Assert.IsTrue(step.HasPoint);
            Assert.IsTrue(step.Interaction);
            Assert.AreEqual(row.Objective, step.Step);
            Assert.AreEqual(here, step.ActionAtPin);
            Assert.AreEqual(expected.X, step.X);
            Assert.AreEqual(expected.Y, step.Y);
        }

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
    }
}
