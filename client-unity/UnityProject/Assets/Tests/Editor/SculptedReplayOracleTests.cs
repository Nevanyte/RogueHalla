using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.UI;
using static Roguehalla.Client.Tests.TrainingHudRig;

namespace Roguehalla.Client.Tests
{
    // Drives the existing owned-account rig through the real decoder, HUD and button callbacks.
    // Only the wait for the defeat animation is advanced by hand.
    public sealed class SculptedReplayOracleTests
    {
        static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        static object Socket(TrainingHudRig f) => GetField(f, "_transport");

        static void Deliver(TrainingHudRig f, ServerMsg message)
        {
            var transport = Socket(f);
            transport.GetType().GetMethod("Deliver").Invoke(transport, new object[] { message });
        }

        static void SendResult(TrainingHudRig f, byte outcome = 2, bool ended = false)
        {
            var list = new List<WireEvent> {
                new WireEvent { Kind = EventKind.Result, Result = new WireResult {
                    Outcome = outcome, Place = 3, Players = 8, Kills = 1, DurationSec = 70
                } }
            };
            if (ended) list.Add(new WireEvent { Kind = EventKind.MatchEnded });
            Deliver(f, new ServerMsg.Events { Tick = 3, List = list });
            Assert.That(f.Client.Session.LastResult?.Outcome, Is.EqualTo(outcome));
        }

        static Button ShowCard(TrainingHudRig f, bool third = true)
        {
            Call(f.Hud, "LateUpdate");
            Set(f.Hud, "_pendingResultAt", -10f);
            // A following server frame triggers the same HUD refresh as a real spectated match.
            if (f.Client.Session.State == SessionState.InMatch)
                Deliver(f, new ServerMsg.Snapshot { Tick = 4, ServerTimeOverrideMs = 200,
                    Phase = 1, Training = f.Practice, Me = null });
            Call(f.Hud, "LateUpdate");
            var panel = (RectTransform)GetField(f.Hud, "_results");
            Assert.IsTrue(panel.gameObject.activeInHierarchy, "results card visible");
            var button = panel.GetComponentsInChildren<Button>(true)
                .Single(item => item.name == (third ? "Rejoin3" : "Rejoin"));
            Assert.IsTrue(button.gameObject.activeInHierarchy && button.interactable, "available replay control");
            return button;
        }

        static async Task<Session> Replacement(TrainingHudRig f, Session retired)
        {
            for (int i = 0; i < 75 && f.Client.Session == null; i++) await Task.Delay(1);
            Assert.That(retired.State, Is.EqualTo(SessionState.Ended), "the finished seat must leave");
            Assert.That(f.Client.Session, Is.Not.Null, f.Client.AccountUiError);
            Assert.That(f.Client.Session, Is.Not.SameAs(retired), f.Client.AccountUiError);
            return f.Client.Session;
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        public async Task PlayAgainFromDefeatWatchingAndClosedResults(bool watch, bool ended)
        {
            using (var f = await Start(false))
            {
                var original = f.Client.Session;
                var originalSocket = Socket(f);
                SendResult(f, (byte)(ended ? 0 : 2), ended);
                var button = ShowCard(f, !ended);
                if (watch)
                {
                    Call(f.Hud, "StartSpectating");
                    Assert.IsTrue(f.Client.Spectator.Active);
                    Call(f.Hud, "SpectateNext");
                    button.onClick.Invoke();
                    Assert.That(f.Client.Session, Is.SameAs(original), "hidden control while watching");
                    Call(f.Hud, "StopSpectating");
                    Assert.IsTrue(button.gameObject.activeInHierarchy);
                }
                int arenaCount = ((System.Collections.IList)GetField(f, "_arenas")).Count;
                button.onClick.Invoke();
                var current = await Replacement(f, original);
                Assert.That(Socket(f), Is.Not.SameAs(originalSocket));
                Assert.IsFalse(f.Client.Spectator.Active);
                Assert.That(f.Client.Faction, Is.EqualTo(4));
                Assert.That(f.Client.Profile, Is.EqualTo("Alice"));
                Assert.That(f.Client.SelectedLaunchMode, Is.EqualTo(MatchLaunchMode.Arena));
                Assert.IsFalse(button.gameObject.activeInHierarchy);
                button.onClick.Invoke();
                Assert.That(f.Client.Session, Is.SameAs(current), "old control cannot cancel the next connection");
                Assert.That(((System.Collections.IList)GetField(f, "_arenas")).Count, Is.EqualTo(arenaCount + 1));
            }
        }

        [Test]
        public async Task OrdinaryJoinCannotRetireAnOpenSessionEvenWithAResult()
        {
            using (var f = await Start(false))
            {
                var live = f.Client.Session;
                Call(f.Hud, "JoinAgain");
                Assert.That(f.Client.Session, Is.SameAs(live));
                SendResult(f);
                ShowCard(f);
                f.Client.Join(f.Client.Profile, 4);
                StringAssert.Contains("already open", f.Client.AccountUiError);
                Assert.That(f.Client.Session, Is.SameAs(live));
                Assert.That(live.State, Is.EqualTo(SessionState.InMatch));
            }
        }

        [TestCase("superseded")]
        [TestCase("training")]
        [TestCase("different endpoint")]
        [TestCase("not a death")]
        [TestCase("stale binding")]
        public async Task NeverLeaveAnUnverifiedOrUnrelatedSeat(string condition)
        {
            using (var f = await Start(condition == "training"))
            {
                var original = f.Client.Session;
                SendResult(f, (byte)(condition == "not a death" ? 0 : 2));
                var replay = ShowCard(f, condition != "training" && condition != "not a death");
                if (condition == "superseded") SendResult(f);
                if (condition == "different endpoint") f.Client.Url = "wss://training.example/second/ws";
                if (condition == "stale binding") Set(f.Hud, "_session", null);
                try
                {
                    replay.onClick.Invoke();
                    Assert.That(f.Client.Session, Is.SameAs(original));
                    Assert.That(original.State, Is.EqualTo(SessionState.InMatch));
                }
                finally { if (condition == "stale binding") Set(f.Hud, "_session", original); }
            }
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        public async Task ReconnectRequiresTheSameRoomAndOwner(bool otherRoom, bool otherPlayer)
        {
            using (var f = await Start(false))
            {
                var original = f.Client.Session;
                SendResult(f);
                var replay = ShowCard(f);
                var socket = (ITransport)Socket(f);
                socket.Close();
                original.RetryNow();
                original.Poll();
                socket.GetType().GetMethod("Open").Invoke(socket, null);
                byte[] id = new byte[16];
                if (otherRoom) id[9] = 4;
                uint player = otherPlayer ? 7u : 3u;
                Deliver(f, new ServerMsg.Welcome { Protocol = Wire.ProtocolVersion, MatchId = id, Session = new byte[16],
                    PlayerId = player, TickRate = 20, ServerMs = 100, Map = new MapBlob(32, 32, new byte[1024]) });
                Deliver(f, new ServerMsg.Snapshot { Tick = 5, ServerTimeOverrideMs = 250, Phase = 1,
                    Me = new WireSelf { Id = player, X = 320, Y = 320, Hp = 0, MaxHp = 100, Status = 1, Weapon = 0 } });
                Assert.IsTrue(f.Client.LaunchVerified);
                Assert.That(original.PlayerId, Is.EqualTo(player));
                Assert.That(original.Welcome.MatchId, Is.EqualTo(id));
                Assert.That(original.LastResult, Is.Not.Null);
                replay.onClick.Invoke();
                if (otherRoom || otherPlayer) Assert.That(f.Client.Session, Is.SameAs(original));
                else await Replacement(f, original);
            }
        }

        [Test]
        public async Task AReplacementChosenDuringTeardownWins()
        {
            using (var f = await Start(false))
            {
                var original = f.Client.Session;
                SendResult(f);
                var replay = ShowCard(f);
                original.StateChanged += state =>
                {
                    if (state == SessionState.Ended) f.Client.Join("alice", 4, MatchLaunchMode.Training);
                };
                replay.onClick.Invoke();
                await Replacement(f, original);
                Assert.That(f.Client.SelectedLaunchMode, Is.EqualTo(MatchLaunchMode.Training));
                Assert.That(((System.Collections.IList)GetField(f, "_arenas")).Count, Is.EqualTo(2));
            }
        }
    }
}
