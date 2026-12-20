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
    public sealed class SculptedGreetingsTests : ObservedField
    {
        static readonly BindingFlags Members = Hidden | BindingFlags.Public;
        SpriteActorPresenter _actors;
        Func<float> _prior;
        float _now;
        object _welcome;
        uint _viewer;
        uint _actor;
        bool _priorLabels;
        static object ReadField(object o, string key) => o.GetType().GetField(key, Members).GetValue(o);

        [SetUp]
        public void Clock()
        {
            _prior = SpriteActorPresenter.FadeClock;
            _now = 21;
            _actor = 500;
            _priorLabels = WorldLabelVisibility.Hidden;
            WorldLabelVisibility.Hidden = false;
            _welcome = new object();
            _viewer = 2;
            SpriteActorPresenter.FadeClock = () => _now;
            Draw();
            _actors = (SpriteActorPresenter)Get("_actors");
        }

        [TearDown]
        public void Restore()
        {
            SpriteActorPresenter.FadeClock = _prior;
            WorldLabelVisibility.Hidden = _priorLabels;
        }

        static WireQuestRow Offer(uint id, int x, string def = "feed_or_hunt", string label = "Warren quest giver")
        {
            return new WireQuestRow { Handle = new QuestHandle(id), GiverX = x, GiverY = 304, State = QuestRowState.Open,
                GiverLabel = label, Def = def };
        }

        QuestView Board(params WireQuestRow[] rows)
        {
            return Read<QuestView>(new QuestsState { Available = true, View = new WireQuestView { Rows = rows,
                Objectives = Array.Empty<WireQuestObjective>() } });
        }

        string Step(QuestView view, int frames, bool calm = false, int x = 290, bool second = false,
            bool absent = false, bool observe = true)
        {
            for (int i = 0; i < frames; i++)
            {
                _now += .05f;
                _actor += 1024;
                _actors.Begin();
                void Add(uint id, int at) => _actors.Present(id, at, 304, 1, 100, null, ActorStatus.Alive, null,
                    ActorKind.QuestGiver, null, 0, 0, false);
                if (!absent) Add(_actor, x);
                if (second) Add(_actor + 1, 370);
                _actors.End();
                if (!observe) continue;
                Func<float, float, bool> sight = (east, south) => Sight;
                _actors.GetType().GetMethod("SeeGivers", Members)
                    .Invoke(_actors, new object[] { view, _welcome, _viewer, sight, calm });
            }
            if (absent) return "absent";
            var figure = ReadField(((IDictionary)ReadField(_actors, "_active"))[_actor], "Figure");
            return (string)figure.GetType().GetProperty("Pose", Members).GetValue(figure);
        }

        [TestCase("viewer")]
        [TestCase("session")]
        [TestCase("row")]
        [TestCase("definition")]
        [TestCase("label")]
        [TestCase("moved")]
        [TestCase("absent")]
        [TestCase("sight")]
        [TestCase("labels")]
        [TestCase("reduced")]
        [TestCase("gap")]
        [TestCase("missed")]
        [TestCase("duplicate")]
        [TestCase("missing")]
        public void AVisitCannotBridgeALossOrUnrelatedOffer(string cause)
        {
            var open = Board(Offer(8, 290));
            Assert.AreEqual("Offer", Step(open, 12));
            if (cause == "viewer") _viewer = 3;
            if (cause == "session") _welcome = new object();
            if (cause == "row") open = Board(Offer(9, 290));
            if (cause == "definition") open = Board(Offer(8, 290, "the_bargain"));
            if (cause == "label") open = Board(Offer(8, 290, label: "Another site"));
            if (cause == "moved") Step(Board(Offer(8, 293)), 1, x: 293);
            if (cause == "absent") Step(open, 1, absent: true);
            if (cause == "sight") { Sight = false; Step(open, 1); Sight = true; }
            if (cause == "labels")
            {
                WorldLabelVisibility.Hidden = true;
                Step(open, 1);
                WorldLabelVisibility.Hidden = false;
            }
            if (cause == "reduced") Step(open, 1, calm: true);
            if (cause == "gap") _now += .26f;
            if (cause == "missed") Step(open, 1, observe: false);
            if (cause == "duplicate") Step(Board(Offer(8, 290), Offer(8, 370)), 1, second: true);
            if (cause == "missing") Step(null, 1);
            Assert.AreEqual("Idle", Step(open, 2));
            Assert.AreEqual("Offer", Step(open, 10));
        }

        [Test]
        public void ReorderedRowsAreIndependentAndASecondVisitDoesNotRestartTheFirst()
        {
            var near = Offer(8, 290);
            var far = Offer(9, 370, "the_bargain");
            Assert.AreEqual("Offer", Step(Board(near), 12));
            Assert.AreEqual("Offer", Step(Board(far, near), 3, second: true));
            Assert.AreEqual("Idle", Step(Board(near, far), 25, second: true));
            Assert.AreEqual("Idle", Step(Board(far, near), 15, second: true));
        }
    }
}
