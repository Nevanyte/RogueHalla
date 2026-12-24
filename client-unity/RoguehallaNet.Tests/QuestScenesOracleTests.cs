using System;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;

namespace Roguehalla.Net.Tests
{
    /// <summary>Quest map directions use only facts delivered in the viewer's quest state.</summary>
    public sealed class QuestScenesOracleTests
    {
        static QuestView View(params WireQuestRow[] rows)
        {
            var transport = new FakeTransport();
            var session = new Session(transport, new SessionOptions { Url = "ws://x/ws", Profile = "p", Ticket = Array.Empty<byte>(), Now = () => 0 });
            session.Connect(); transport.Open();
            transport.Deliver(new ServerMsg.Welcome { Protocol = Wire.ProtocolVersion, MatchId = new byte[16], Session = new byte[16],
                PlayerId = 1, TickRate = 20, Map = new MapBlob(4, 4, new byte[16]) });
            transport.Deliver(new ServerMsg.State { Tick = 1, Items = new StateItem[]
            {
                new QuestsState { Available = true, View = new WireQuestView
                {
                    OwnerRoster = new RosterId(7),
                    Roster = new[] { new WireQuestRosterEntry { Id = new RosterId(7), Label = "owner" } },
                    Rows = rows,
                    Objectives = rows.Length == 0 ? Array.Empty<WireQuestObjective>() :
                        new[] { new WireQuestObjective { Quest = rows[0].Handle, X = 64, Y = 96 } },
                } },
            } });
            var result = session.Collections.Quests;
            session.Leave();
            return result;
        }

        static WireQuestRow Row(uint handle, string name, bool accepted, bool ready = false, string objective = "") => new WireQuestRow
        {
            Handle = new QuestHandle(handle), Def = "letters", GiverX = 1, GiverY = 2, State = QuestRowState.Open,
            Name = name, GiverLabel = "Mira", Brief = "", Objective = objective, Reward = "", OwnerAccepted = accepted, OwnerReady = ready,
        };

        [Test]
        public void ARemoteRewardUsesItsDeliveredContactInsteadOfTheOriginalGiver()
        {
            var text = QuestMapGuide.Copy(View(Row(1, "Letters", true, true, "Return to the recipient")));
            StringAssert.Contains("recipient", text);
            StringAssert.DoesNotContain("Return to Mira", text);
        }

        [Test]
        public void CurrentWorkTakesPrecedenceOverUnacceptedOffers()
        {
            var text = QuestMapGuide.Copy(View(Row(2, "New contract", false), Row(1, "Letters", true, false, "Deliver the letter")));
            StringAssert.StartsWith("Letters", text);
        }
    }
}
