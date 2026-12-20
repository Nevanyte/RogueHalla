using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Observe the visitor across discontinuities and reused presentation objects.</summary>
    public sealed class SculptedApothecaryTests : ObservedField
    {
        const BindingFlags Access = Hidden | BindingFlags.Public;
        static object Value(object item, string field) => item.GetType().GetField(field, Access).GetValue(item);
        object _room = new object();
        uint _viewer = 2;
        SpriteActorPresenter _actors;
        float _time;
        Func<float> _prior;
        bool _wasHidden;

        [SetUp]
        public void Observe()
        {
            _wasHidden = WorldLabelVisibility.Hidden;
            WorldLabelVisibility.Hidden = false;
            _room = new object();
            _viewer = 2;
            _time = 3;
            _prior = SpriteActorPresenter.FadeClock;
            SpriteActorPresenter.FadeClock = () => _time;
            Draw();
            _actors = (SpriteActorPresenter)Get("_actors");
        }

        [TearDown]
        public void Restore()
        {
            SpriteActorPresenter.FadeClock = _prior;
            WorldLabelVisibility.Hidden = _wasHidden;
        }

        QuestView Visit(bool ready = false, bool done = false, uint handle = 9,
            bool available = true, int x = 290)
        {
            var key = handle == 0 ? default : new QuestHandle(handle);
            var giver = new WireQuestRow {
                Handle = key, GiverX = x, GiverY = 304, GiverLabel = "Apothecary Nyx", Def = "bloom-plague",
                State = done ? QuestRowState.Done : QuestRowState.Open,
                OwnerAccepted = ready || done, OwnerReady = ready, OwnerCompleted = done
            };
            return Read<QuestView>(new QuestsState { Available = available, View = new WireQuestView {
                Rows = new[] { giver }, Objectives = new[] { new WireQuestObjective { Quest = key, X = x, Y = 304 } }
            } });
        }

        (string key, string pose) Show(QuestView view, int count = 1, bool reduced = false)
        {
            for (int i = 0; i < count; i++)
            {
                _time += .05f;
                _actors.Begin();
                _actors.Present(8, 290, 304, .78f, 100, null, ActorStatus.Alive, null,
                    ActorKind.QuestGiver, null, 0, 0, false);
                _actors.End();
                Func<float, float, bool> sight = (x, y) => Sight;
                _actors.GetType().GetMethod("SeeGivers", Access)
                    .Invoke(_actors, new object[] { view, _room, _viewer, sight, reduced });
            }
            var figure = Value(((IDictionary)Value(_actors, "_active"))[8u], "Figure");
            Assert.NotNull(figure);
            return ((string)Value(figure, "Key"), (string)figure.GetType().GetProperty("Pose", Access).GetValue(figure));
        }

        [Test]
        public void ReceiptCanFinishAnObservedHandoffButCannotStartOrRepeatIt()
        {
            var done = Visit(done: true);
            Assert.AreNotEqual("Apothecary", Show(done, 3).key);
            Show(Visit(), 3);
            Assert.AreNotEqual("Apothecary", Show(done).key);
            Show(Visit(), 2);
            Assert.AreEqual("Return", Show(Visit(ready: true), 3).pose);
            Assert.AreEqual(("Apothecary", "Receive"), Show(done, 3));
            Assert.AreNotEqual("Apothecary", Show(done, 50).key);
        }

        [TestCase("gap")]
        [TestCase("clock")]
        [TestCase("room")]
        [TestCase("viewer")]
        [TestCase("handle")]
        [TestCase("reduced")]
        [TestCase("labels")]
        [TestCase("loss")]
        public void ADiscontinuityCannotBorrowAPreviousReceipt(string interruption)
        {
            Show(Visit(), 3);
            Assert.AreEqual("Return", Show(Visit(ready: true), 3).pose);
            if (interruption == "room") _room = new object();
            if (interruption == "viewer") _viewer++;
            if (interruption == "gap") _time += .25f;
            if (interruption == "clock") _time -= .2f;
            if (interruption == "labels") WorldLabelVisibility.Hidden = true;
            if (interruption == "loss") Show(null);
            var done = Visit(done: true, handle: interruption == "handle" ? 12u : 9u);
            Assert.AreNotEqual("Apothecary", Show(done, reduced: interruption == "reduced").key);
            Assert.AreNotEqual("Receive", Show(done, 3).pose);
        }

        [Test]
        public void InvalidOrUnrelatedObservationsUseTheOriginalRegionalGiver()
        {
            var original = Show(null, 3).key;
            Assert.AreNotEqual("Apothecary", original);
            Assert.AreEqual("Apothecary", Show(Visit()).key);
            Assert.AreEqual(original, Show(Visit(x: 292)).key);
            Assert.AreEqual(original, Show(Visit(handle: 0)).key);
            Assert.AreEqual(original, Show(Visit(available: false)).key);
            _viewer = 0;
            Assert.AreEqual(original, Show(Visit()).key);
            _viewer = 2;
            _room = null;
            Assert.AreEqual(original, Show(Visit()).key);
        }
    }
}
