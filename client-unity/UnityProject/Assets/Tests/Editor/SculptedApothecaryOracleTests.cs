using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Only the visible giver and one named collection row together can identify Nyx.</summary>
    public sealed class SculptedApothecaryOracleTests : ObservedField
    {
        const BindingFlags Access = Hidden | BindingFlags.Public;
        static object Value(object item, string field) => item.GetType().GetField(field, Access).GetValue(item);
        readonly object _room = new object();
        readonly QuestHandle _id = new QuestHandle(9);
        SpriteActorPresenter _actors;
        float _time;
        Func<float> _prior;
        bool _wasHidden;

        [SetUp]
        public void Observe()
        {
            _wasHidden = WorldLabelVisibility.Hidden;
            WorldLabelVisibility.Hidden = false;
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

        QuestView Offer(string label = "Apothecary Nyx", string def = "bloom-plague", bool duplicate = false,
            bool ready = false, QuestRowState state = QuestRowState.Open)
        {
            var giver = new WireQuestRow {
                Handle = _id, GiverX = 290, GiverY = 304, GiverLabel = label, Def = def, State = state,
                OwnerAccepted = ready, OwnerReady = ready
            };
            return Read<QuestView>(new QuestsState { Available = true, View = new WireQuestView {
                Rows = duplicate ? new[] { giver, giver } : new[] { giver },
                Objectives = new[] { new WireQuestObjective { Quest = _id, X = 290, Y = 304 } }
            } });
        }

        (object model, string key, string pose) Show(QuestView view, int count = 1, bool twin = false, bool calm = false)
        {
            for (int i = 0; i < count; i++)
            {
                _time += .05f;
                _actors.Begin();
                void Add(uint id) => _actors.Present(id, 290, 304, .78f, 100, null, ActorStatus.Alive, null,
                    ActorKind.QuestGiver, null, 0, 0, false);
                Add(8);
                if (twin) Add(9);
                _actors.End();
                Func<float, float, bool> sight = (x, y) => Sight;
                _actors.GetType().GetMethod("SeeGivers", Access)
                    .Invoke(_actors, new object[] { view, _room, 2u, sight, calm });
            }
            var figure = Value(((IDictionary)Value(_actors, "_active"))[8u], "Figure");
            Assert.NotNull(figure);
            return (figure, (string)Value(figure, "Key"), (string)figure.GetType().GetProperty("Pose", Access).GetValue(figure));
        }

        [Test]
        public void TheNamedOfferAndReturnUseOneActorWithoutAReferenceOrPositionJump()
        {
            var offer = Offer();
            var first = Show(offer, 3);
            Assert.AreEqual("Apothecary", first.key);
            var position = ((Transform)Value(first.model, "Root")).position;
            var greeting = Show(offer, 11);
            Assert.AreSame(first.model, greeting.model);
            Assert.AreEqual("Offer", greeting.pose);
            var ready = Show(Offer(ready: true), 3);
            Assert.AreEqual("Return", ready.pose);
            Assert.AreSame(first.model, ready.model);
            Assert.AreEqual(position, ((Transform)Value(ready.model, "Root")).position);
        }

        [Test]
        public void LimitedMotionRetainsIdentityWhileAmbiguityAndLostSightRemoveIt()
        {
            var offer = Offer();
            var idle = Show(offer, 16, calm: true);
            Assert.AreEqual("Apothecary", idle.key);
            Assert.AreEqual("Idle", idle.pose);
            Assert.AreNotEqual("Apothecary", Show(Offer(duplicate: true)).key);
            Assert.AreNotEqual("Apothecary", Show(Offer(def: "letters")).key);
            Assert.AreNotEqual("Apothecary", Show(Offer(label: "Another visitor")).key);
            Assert.AreNotEqual("Apothecary", Show(Offer(state: QuestRowState.Preview)).key);
            Assert.AreEqual("Apothecary", Show(offer).key);
            Sight = false;
            Assert.AreNotEqual("Apothecary", Show(offer).key);
            Sight = true;
            Assert.AreNotEqual("Apothecary", Show(null).key);
            Assert.AreNotEqual("Apothecary", Show(offer, twin: true).key);
        }
    }
}
