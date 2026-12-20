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
    public sealed class FinalCardOracleTests
    {
        static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        static object Socket(TrainingHudRig f) => GetField(f, "_transport");

        static void Deliver(TrainingHudRig f, ServerMsg message)
        {
            var transport = Socket(f);
            transport.GetType().GetMethod("Deliver").Invoke(transport, new object[] { message });
        }

        static void SendResult(TrainingHudRig f, byte outcome = 2, bool ended = false, uint tick = 3)
        {
            var list = new List<WireEvent> {
                new WireEvent { Kind = EventKind.Result, Result = new WireResult {
                    Outcome = outcome, Place = 3, Players = 8, Kills = 1, DurationSec = 70
                } }
            };
            if (ended) list.Add(new WireEvent { Kind = EventKind.MatchEnded });
            Deliver(f, new ServerMsg.Events { Tick = tick, List = list });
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

        static bool Card(TrainingHudRig f) => ((RectTransform)GetField(f.Hud, "_results")).gameObject.activeInHierarchy;

        static bool Offer(TrainingHudRig f) => ((Button)GetField(f.Hud, "_spectateButton")).gameObject.activeSelf;

        [TestCase(false)]
        [TestCase(true)]
        public async Task DeathDelayExpiresEvenWhenTheConnectionFallsSilent(bool ended)
        {
            using (var f = await Start(false))
            {
                var original = f.Client.Session;
                SendResult(f, 2, ended);
                Assert.That(original.State, Is.EqualTo(ended ? SessionState.Ended : SessionState.InMatch));
                Call(f.Hud, "LateUpdate");
                Assert.That(GetField(f.Hud, "_pendingResult"), Is.SameAs(original.LastResult));
                Assert.IsFalse(Card(f), "keep the defeat animation");
                Set(f.Hud, "_pendingResultAt", Time.unscaledTime + 10f);
                Call(f.Hud, "LateUpdate");
                Assert.IsFalse(Card(f), "do not show the card early");
                Set(f.Hud, "_pendingResultAt", -10f);
                Call(f.Hud, "LateUpdate");
                Assert.IsTrue(Card(f), "the last server packet cannot need a follow-up");
                Assert.That(GetField(f.Hud, "_lastResult"), Is.SameAs(original.LastResult));
                Assert.That(Offer(f), Is.EqualTo(!ended));
                Call(f.Hud, "LateUpdate");
                Assert.IsFalse((bool)GetField(f.Hud, "_dirty"), "no continuous rebuilds");
                Assert.That(f.Client.Session, Is.SameAs(original), "no implicit replay");
                var panel = (RectTransform)GetField(f.Hud, "_results");
                var replay = panel.GetComponentsInChildren<Button>(true).Single(b => b.name == (ended ? "Rejoin" : "Rejoin3"));
                Assert.IsTrue(replay.gameObject.activeInHierarchy && replay.interactable);
                replay.onClick.Invoke();
                await Replacement(f, original);
            }
        }

        static void Resume(TrainingHudRig f, bool otherRoom, bool otherPlayer)
        {
            var original = f.Client.Session;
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
                Me = new WireSelf { Id = player, X = 320, Y = 320, Hp = otherRoom || otherPlayer ? 100 : 0, MaxHp = 100, Status = 1, Weapon = 0 } });
            Assert.IsTrue(f.Client.LaunchVerified);
            Assert.That(original.PlayerId, Is.EqualTo(player));
            Assert.That(original.Welcome.MatchId, Is.EqualTo(id));
            Assert.That(original.LastResult, Is.Not.Null);
        }

        [TestCase(false, false, "shown")]
        [TestCase(true, false, "shown")]
        [TestCase(false, true, "shown")]
        [TestCase(true, true, "pending")]
        [TestCase(false, true, "watching")]
        [TestCase(true, false, "watching")]
        public async Task ReceiptBelongsToTheMatchAndThePlayer(bool otherRoom, bool otherPlayer, string stage)
        {
            using (var f = await Start(false))
            {
                var original = f.Client.Session;
                SendResult(f);
                var old = original.LastResult;
                if (stage == "pending") Call(f.Hud, "LateUpdate");
                else ShowCard(f);
                if (stage == "watching")
                {
                    Call(f.Hud, "StartSpectating");
                    Assert.IsTrue(f.Client.Spectator.Active);
                }
                Resume(f, otherRoom, otherPlayer);
                Assert.That(original.LastResult, Is.SameAs(old), "network receipt retained");
                Set(f.Hud, "_pendingResultAt", -10f);
                Call(f.Hud, "LateUpdate");
                bool same = !otherRoom && !otherPlayer;
                Assert.That(Card(f), Is.EqualTo(same), "an old card must not mask a new owner");
                Assert.That(Offer(f), Is.EqualTo(same), "the old Spectate action must retire too");
                if (same) return;
                Assert.IsFalse(f.Client.Spectator.Active);
                Call(f.Hud, "StartSpectating");
                Assert.IsFalse(f.Client.Spectator.Active, "old receipt cannot restart spectating");
                Assert.That(f.Client.Session, Is.SameAs(original));
                Deliver(f, new ServerMsg.Snapshot { Tick = 6, ServerTimeOverrideMs = 300, Phase = 1, Me = null });
                Call(f.Hud, "LateUpdate");
                Assert.IsFalse(Card(f), "stale result not rescheduled");
                SendResult(f, 2, false, 7);
                Call(f.Hud, "LateUpdate");
                Assert.IsFalse(Card(f), "the next receipt has its own delay");
                Set(f.Hud, "_pendingResultAt", -10f);
                Call(f.Hud, "LateUpdate");
                Assert.IsTrue(Card(f));
                Assert.IsTrue(Offer(f));
                Assert.That(GetField(f.Hud, "_lastResult"), Is.SameAs(original.LastResult).And.Not.SameAs(old));
            }
        }
    }
}
