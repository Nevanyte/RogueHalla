using System;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class QuestHoldBearingTests
    {
        sealed class Feed : ITransport
        {
            public event Action Opened;
            public event Action<byte[]> Received;
            public event Action<string> Closed;
            public void Connect(string url) => Opened?.Invoke();
            public void Send(byte[] frame) { }
            public void Close() => Closed?.Invoke("left");
            public void Poll() { }
            public void Deliver(ServerMsg msg) => Received?.Invoke(msg.Encode());
        }

        [TestCase("stay_a_while", "Meditate at the monk", "Stay still, do not attack")]
        [TestCase("hold_the_fort", "Hold guard house alone", "Stay in · rivals pause timer")]
        public void OnlyAnActiveHoldReplacesNavigationWithReportedSeconds(string def, string approach, string hold)
        {
            var host = new GameObject("Quest map", typeof(RectTransform), typeof(Canvas));
            var client = new GameObject("Test client").AddComponent<MatchClient>();
            client.enabled = false;
            var feed = new Feed();
            var session = new Session(feed, new SessionOptions { Url = "ws://localhost/ws", Profile = "fixture", Now = () => 1000 });
            var map = host.AddComponent<TacticalMapController>();
            try
            {
                session.Connect();
                feed.Deliver(new ServerMsg.Welcome { Protocol = Wire.ProtocolVersion, MatchId = new byte[16],
                    Session = new byte[16], PlayerId = 1, TickRate = 20, Map = new MapBlob(8, 8, new byte[64]) });
                map.Initialize(client, host.transform, hudStage: host.transform);
                map.Bind(session);
                var strip = map.MinimapRoot.Find("QuestStep");
                var label = strip.Find("Bearing/Direction").GetComponent<TMP_Text>();
                var caption = strip.Find("Action").GetComponent<TMP_Text>();
                var quest = new QuestHandle(1);
                uint tick = 0;
                void Check(string objective, uint seconds, string bearing, bool ready = false, bool pin = true)
                {
                    var row = new WireQuestRow { Handle = quest, Def = def, State = QuestRowState.Open, Name = def,
                        GiverLabel = "Keeper", Brief = "Visit the keeper", Reward = "Coins",
                        OwnerAccepted = true, OwnerReady = ready, OwnerProgress = seconds, Objective = objective };
                    var view = new WireQuestView { Rows = new[] { row }, Objectives = pin ?
                        new[] { new WireQuestObjective { Quest = quest, X = 96, Y = 48 } } : Array.Empty<WireQuestObjective>() };
                    feed.Deliver(new ServerMsg.Snapshot { Tick = ++tick, Phase = (byte)MatchPhase.Active,
                        Me = new WireSelf { Id = 1, X = 96, Y = 88, Hp = 100, MaxHp = 100, Status = 1 } });
                    feed.Deliver(new ServerMsg.State { Tick = tick,
                        Items = new StateItem[] { new QuestsState { Available = true, View = view } } });
                    map.Tick();
                    Assert.IsTrue(strip.gameObject.activeSelf);
                    Assert.AreEqual(objective, caption.text);
                    Assert.AreEqual(bearing, label.text, objective);
                }

                Check(approach, 0, "N");
                Check(hold, 0, "0s");
                Check(hold, 20, "20s");
                Check(hold, 20, "20s");
                Check("Wait for gates to reopen", 20, "", pin: false);
                Check(approach, 0, "N");
                Check(hold, 1, "1s");
                Check("Return to giver", 30, "N", ready: true);
            }
            finally
            {
                map.Bind(null);
                session.Leave();
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(client.gameObject);
            }
        }
    }
}
