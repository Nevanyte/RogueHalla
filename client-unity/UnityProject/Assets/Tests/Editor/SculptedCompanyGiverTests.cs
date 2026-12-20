using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Use the observed actor and reliable row together. Neither stream may start a visit alone.</summary>
    public sealed class SculptedCompanyGiverTests : ObservedField
    {
        static readonly BindingFlags Members = Hidden | BindingFlags.Public;
        SpriteActorPresenter _actors;
        Func<float> _prior;
        float _now;
        readonly object _welcome = new object();
        readonly QuestHandle _quest = new QuestHandle(10);
        static object ReadField(object o, string key) => o.GetType().GetField(key, Members).GetValue(o);

        [SetUp]
        public void Clock()
        {
            _prior = SpriteActorPresenter.FadeClock;
            _now = 21;
            SpriteActorPresenter.FadeClock = () => _now;
            Draw();
            _actors = (SpriteActorPresenter)Get("_actors");
        }

        [TearDown]
        public void Restore() => SpriteActorPresenter.FadeClock = _prior;

        QuestView Board(bool received = false, bool ready = false, bool remote = false, bool duplicate = false)
        {
            var row = new WireQuestRow { Handle = _quest, GiverX = 290, GiverY = 304, Def = remote ? "letters" : "fixture",
                State = received ? QuestRowState.Done : QuestRowState.Open,
                OwnerAccepted = ready || received, OwnerReady = ready, OwnerCompleted = received };
            return Read<QuestView>(new QuestsState { Available = true, View = new WireQuestView
            {
                Rows = duplicate ? new[] { row, row } : new[] { row },
                Objectives = new[] { new WireQuestObjective { Quest = _quest, X = remote ? 480 : 290, Y = 304 } }
            } });
        }

        string Present(QuestView board, int frames = 1, bool quiet = false, bool twin = false, float x = 290)
        {
            for (int i = 0; i < frames; i++)
            {
                _now += .05f;
                _actors.Begin();
                void DrawAt(uint id) => _actors.Present(id, x, 304, 1f, 100, null, ActorStatus.Alive, null,
                    ActorKind.QuestGiver, null, 0, 0, false);
                DrawAt(8);
                if (twin) DrawAt(9);
                _actors.End();
                Func<float, float, bool> canSee = (a, b) => Sight;
                _actors.GetType().GetMethod("SeeGivers", Members)
                    .Invoke(_actors, new object[] { board, _welcome, 2u, canSee, quiet });
            }
            var figure = ReadField(((IDictionary)ReadField(_actors, "_active"))[8u], "Figure");
            return (string)figure.GetType().GetProperty("Pose", Members).GetValue(figure);
        }

        [Test]
        public void GreetingThenTurnInThenReceiptFollowOneVisibleOwnerRow()
        {
            var open = Board();
            Assert.AreEqual("Idle", Present(open));
            Assert.AreEqual("Offer", Present(open, 16));
            Assert.AreEqual("Idle", Present(open, 25));
            var ready = Board(ready: true);
            Assert.AreEqual("Return", Present(ready, 3));
            var done = Board(received: true);
            Assert.AreEqual("Receive", Present(done, 3));
            Assert.AreEqual("Idle", Present(done, 22));
        }

        [Test]
        public void LostSightRemoteObjectivesAndAmbiguousSitesStayQuiet()
        {
            var open = Board();
            Assert.AreEqual("Idle", Present(Board(duplicate: true), 21));
            Assert.AreEqual("Idle", Present(open, 21, twin: true));
            Assert.AreEqual("Idle", Present(open, 21, x: 301));
            Assert.AreEqual("Idle", Present(open, 21, quiet: true));
            Sight = false;
            Assert.AreEqual("Idle", Present(open, 21));
            Sight = true;
            Assert.AreEqual("Idle", Present(Board(ready: true, remote: true), 21));
            Assert.AreEqual("Idle", Present(null, 2));
            Assert.AreEqual("Idle", Present(Board(received: true), 21));
            Assert.AreEqual("Offer", Present(open, 12));
            Assert.AreEqual("Idle", Present(null, 2));
        }
    }
}
