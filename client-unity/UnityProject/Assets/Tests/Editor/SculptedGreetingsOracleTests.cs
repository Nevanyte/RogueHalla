using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Use new observation handles under a continuing public quest, like the live client.</summary>
    public sealed class SculptedGreetingsOracleTests : ObservedField
    {
        static readonly BindingFlags Members = Hidden | BindingFlags.Public;
        SpriteActorPresenter _actors;
        Func<float> _prior;
        float _now;
        readonly object _welcome = new object();
        uint _actor;
        readonly QuestHandle _quest = new QuestHandle(10);
        static object ReadField(object o, string key) => o.GetType().GetField(key, Members).GetValue(o);

        [SetUp]
        public void Clock()
        {
            _prior = SpriteActorPresenter.FadeClock;
            _now = 21;
            _actor = 500;
            SpriteActorPresenter.FadeClock = () => _now;
            Draw();
            _actors = (SpriteActorPresenter)Get("_actors");
        }

        [TearDown]
        public void Restore() => SpriteActorPresenter.FadeClock = _prior;

        QuestView Board(bool apothecary, bool ready = false)
        {
            var row = new WireQuestRow {
                Handle = _quest, GiverX = 290, GiverY = 304, State = QuestRowState.Open,
                Def = apothecary ? "bloom-plague" : "feed_or_hunt",
                GiverLabel = apothecary ? "Apothecary Nyx" : "Warren quest giver",
                OwnerAccepted = ready, OwnerReady = ready
            };
            return Read<QuestView>(new QuestsState { Available = true, View = new WireQuestView
            {
                Rows = new[] { row },
                Objectives = new[] { new WireQuestObjective { Quest = _quest, X = 290, Y = 304 } }
            } });
        }

        string Present(QuestView board, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                _now += .05f;
                _actor += 1024;
                _actors.Begin();
                _actors.Present(_actor, 290, 304, 1, 100, null, ActorStatus.Alive, null,
                    ActorKind.QuestGiver, null, 0, 0, false);
                _actors.End();
                Func<float, float, bool> sight = (x, y) => Sight;
                _actors.GetType().GetMethod("SeeGivers", Members)
                    .Invoke(_actors, new object[] { board, _welcome, 2u, sight, false });
            }
            var active = (IDictionary)ReadField(_actors, "_active");
            Assert.AreEqual(1, active.Count);
            Assert.IsFalse(active.Contains(_actor - 1024));
            var figure = ReadField(active[_actor], "Figure");
            Assert.AreEqual(board.Rows[0].Def == "bloom-plague", (string)ReadField(figure, "Key") == "Apothecary");
            return (string)figure.GetType().GetProperty("Pose", Members).GetValue(figure);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OfferUsesThePublicQuestClockAndNeverRetainsAPastActor(bool named)
        {
            var open = Board(named);
            Assert.AreEqual("Idle", Present(open, 2));
            Assert.AreEqual("Offer", Present(open, 12));
            Assert.AreEqual("Idle", Present(open, 32));
            Assert.AreEqual("Return", Present(Board(named, true), 3));
            Assert.AreEqual("Idle", Present(Board(named, true), 32));
        }
    }
}
