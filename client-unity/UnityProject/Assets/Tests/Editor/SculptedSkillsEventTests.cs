using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedSkillsEventTests
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        sealed class Offline : ITransport
        {
            public event Action Opened { add { } remove { } }
            public event Action<byte[]> Received { add { } remove { } }
            public event Action<string> Closed { add { } remove { } }
            public void Connect(string url) { }
            public void Close() { }
            public void Send(byte[] frame) { }
            public void Poll() { }
        }

        [Test]
        public void OnlyAConfirmedUseForTheCurrentLivingOwnerGetsAPotionMark()
        {
            var scene = new GameObject("Skill notice");
            var arena = scene.AddComponent<ArenaView>();
            var session = new Session(new Offline(), new SessionOptions { Now = () => 2000 });
            object Read(string name) => typeof(ArenaView).GetField(name, Fields).GetValue(arena);
            void Write(string name, object value) => typeof(ArenaView).GetField(name, Fields).SetValue(arena, value);
            void Call(string method, params object[] args) => typeof(ArenaView).GetMethod(method, Fields).Invoke(arena, args);
            void Tell(PotionNotice kind) =>
                Call("StrokeFromEvent", new WireEvent { Kind = EventKind.PotionNotice, PotionNotice = (byte)kind });
            void Owner(uint id) => typeof(Session).GetProperty("Welcome", Fields)
                .SetValue(session, new ServerMsg.Welcome { PlayerId = id, TickRate = 20 });
            void Check(bool large)
            {
                Assert.AreEqual(1, Read("_strokeCount"));
                var list = (Array)Read("_strokes");
                var active = list.GetValue(0);
                object Value(string field) => active.GetType().GetField(field, Fields).GetValue(active);
                Assert.AreEqual(19u, Value("Actor"));
                Assert.AreEqual(true, Value("Personal"));
                Assert.AreEqual(InkMove.Potion, Value("Move"));
                Assert.AreEqual(large, Value("LargePotion"));
                active.GetType().GetField("Start", Fields).SetValue(active, Time.unscaledTime - .2f);
                list.SetValue(active, 0);
                Call("DrawStrokes", false);
                var brush = (InkCanvas)Read("_actions");
                Assert.Greater(brush.Used, 0);
                Assert.Zero(brush.Dropped);
            }
            try
            {
                Call("Awake");
                var actors = (SpriteActorPresenter)Read("_actors");
                actors.EnableSculpture();
                void Show(ActorStatus status)
                {
                    actors.Begin();
                    actors.Present(19, 400, 442, .31f, 72, (FactionId)1, status, WeaponId.Sword,
                        ActorKind.Player, null, 0, 0, true);
                    actors.End();
                }
                Show(ActorStatus.Alive);
                Write("_visionSession", session);
                Write("_localId", 19u);
                Owner(8);
                Tell(PotionNotice.Used);
                Assert.Zero((int)Read("_strokeCount"));
                Owner(19);
                foreach (PotionNotice kind in Enum.GetValues(typeof(PotionNotice)))
                    if (kind != PotionNotice.Used && kind != PotionNotice.LargeUsed) Tell(kind);
                Assert.Zero((int)Read("_strokeCount"));
                Tell(PotionNotice.LargeUsed);
                Check(true);
                Tell(PotionNotice.BagFull);
                Check(true);
                Tell(PotionNotice.Used);
                Check(false);
                Owner(8);
                Call("DrawStrokes", false);
                Assert.Zero((int)Read("_strokeCount"));
                Owner(19);
                Show(ActorStatus.Dead);
                Tell(PotionNotice.LargeUsed);
                Assert.Zero((int)Read("_strokeCount"));
            }
            finally
            {
                arena.ReleasePresentation();
                Object.DestroyImmediate(scene);
            }
        }
    }
}
