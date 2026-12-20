using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Ui;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Exercise the public frame path, including the join between a name, fill, barrier and visible body.</summary>
    public sealed class SculptedCrownTests
    {
        const BindingFlags Fields = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        GameObject _stage;
        SpriteActorPresenter _actors;
        Func<float> _prior;
        float _time;
        bool _hidden;

        [SetUp]
        public void Setup()
        {
            _time = 12f;
            _prior = SpriteActorPresenter.FadeClock;
            SpriteActorPresenter.FadeClock = () => _time;
            _hidden = WorldLabelVisibility.Hidden;
            WorldLabelVisibility.Hidden = false;
            _stage = new GameObject("Height study");
            _actors = new SpriteActorPresenter(_stage.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
        }

        [TearDown]
        public void Cleanup()
        {
            _actors.DisposeSculpture();
            Object.DestroyImmediate(_stage);
            WorldLabelVisibility.Hidden = _hidden;
            SpriteActorPresenter.FadeClock = _prior;
        }

        static object Field(object target, string key) => target.GetType().GetField(key, Fields).GetValue(target);
        object Actor(uint id) => ((IDictionary)Field(_actors, "_active"))[id];
        SpriteRenderer Bar(uint id, string name = "HpBack") => (SpriteRenderer)Field(Actor(id), name);
        Vector3 Position(uint id) => ((GameObject)Field(Actor(id), "Root")).transform.position;

        void Draw(bool neighbour, ActorStatus state = ActorStatus.Alive)
        {
            for (int frame = 0; frame < 5; frame++)
            {
                _time += 1f / 30f;
                _actors.Begin();
                _actors.Present(1, 422, 379, 1.57f, 72, FactionId.Fire, state,
                    WeaponId.Sword, ActorKind.Player, null, 0, 0, true, 17);
                var marks = new OverheadIndicators.Marks { Name = "Eldra" };
                _actors.PresentMarks(1, in marks);
                _actors.PresentIndicators(1, 0, false, WeaponId.Fists, false);
                if (neighbour)
                {
                    _actors.Present(2, 422, 306, 1.57f, 86, null, ActorStatus.Alive,
                        WeaponId.Shield, ActorKind.TrainingDummy, null, 0, 0, false);
                    _actors.PresentIndicators(2, 0, false, WeaponId.Fists, false);
                }
                _actors.End(1f / 30f);
            }
        }

        [Test]
        public void ASecondBodyCanMoveTheLabelWithoutMovingTheFighterOrChangingFill()
        {
            _actors.EnableSculpture();
            Draw(false);
            Vector3 foot = Position(1);
            Vector3 initial = Bar(1).transform.position;
            var red = Bar(1, "Hp");
            var jade = Bar(1, "Barrier");
            var fill = red.bounds.size;
            var shield = jade.bounds.size;
            var d = red.transform.position - initial;
            var s = jade.transform.position - initial;
            Assert.IsTrue(red.enabled && jade.enabled);
            Draw(true);
            Assert.AreEqual(foot, Position(1));
            var live = Bar(1).transform.position;
            Assert.That(Vector3.Distance(live, initial), Is.InRange(.1f, 1.2f));
            Assert.That(Mathf.Abs(live.y - initial.y), Is.LessThan(.35f));
            Assert.AreEqual(fill, red.bounds.size);
            Assert.AreEqual(shield, jade.bounds.size);
            Assert.Less(Vector3.Distance(d, red.transform.position - live), .00001f);
            Assert.Less(Vector3.Distance(s, jade.transform.position - live), .00001f);
            var ind = (OverheadIndicators)Field(Actor(1), "Ind");
            var label = ind.NameDrawnBounds;
            Assert.That(Mathf.Abs(label.center.x - live.x), Is.LessThan(.08f));
            Assert.IsFalse(label.Contains(Position(2)));
            Assert.Greater(label.min.y, Bar(1).bounds.max.y);
            Assert.IsTrue(_actors.NameShown(1));
            _actors.End(.033f);
            Assert.AreEqual(live, Bar(1).transform.position, "A second layout of the same stamp must not accumulate a shift");
        }

        [Test]
        public void PassingAShortTargetKeepsTheLabelAndJadeTrackTogether()
        {
            _actors.EnableSculpture();
            Vector3 last = default;
            for (int frame = 0; frame < 40; ++frame)
            {
                _time += 1f / 30f;
                float dx = Mathf.Sin(frame * Mathf.PI / 20f) * 24f;
                _actors.Begin();
                _actors.Present(1, 422f + dx, 379f, frame * .25f, 72, FactionId.Fire, ActorStatus.Alive,
                    WeaponId.Sword, ActorKind.Player, null, 0, 0, true, 17);
                var marks = new OverheadIndicators.Marks { Name = "Eldra" };
                _actors.PresentMarks(1, in marks);
                _actors.PresentIndicators(1, 0, false, WeaponId.Fists, false);
                _actors.Present(2, 422f, 306f, 1.57f, 86, null, ActorStatus.Alive,
                    WeaponId.Shield, ActorKind.TrainingDummy, null, 0, 0, false);
                _actors.PresentIndicators(2, 0, false, WeaponId.Fists, false);
                _actors.End(1f / 30f);
                var track = Bar(1).bounds;
                var label = ((OverheadIndicators)Field(Actor(1), "Ind")).NameDrawnBounds;
                Assert.AreEqual(track.center.x, label.center.x, .08f);
                Assert.AreEqual(track.center.y, Bar(1, "Barrier").bounds.center.y, .01f);
                var offset = track.center - Position(1);
                if (frame > 1) Assert.Less((offset - last).magnitude, .80f, "Track jumped on frame " + frame);
                last = offset;
            }
        }

        [Test]
        public void CrossingBetweenTwinsKeepsEachDummyNameByItsOwnTrack()
        {
            _actors.EnableSculpture();
            for (int frame = 0; frame < 66; ++frame)
            {
                _time += 1f / 30f;
                _actors.Begin();
                _actors.Present(1, 422f - 105f * Mathf.Cos(frame * .045f), 379f, -1.57f, 72,
                    FactionId.Fire, ActorStatus.Alive, WeaponId.Sword, ActorKind.Player, null, 0, 0, true, 17);
                var marks = new OverheadIndicators.Marks { Name = "Eldra" };
                _actors.PresentMarks(1, in marks);
                _actors.PresentIndicators(1, 0, false, WeaponId.Fists, false);
                _actors.Present(2, 353, 379, 1.57f, 86, null, ActorStatus.Alive,
                    null, ActorKind.TrainingDummy, null, 0, 0, false);
                _actors.Present(3, 422, 306, 1.57f, 86, null, ActorStatus.Alive,
                    WeaponId.Shield, ActorKind.TrainingDummy, null, 0, 0, false);
                _actors.PresentIndicators(2, 0, false, WeaponId.Fists, false);
                _actors.PresentIndicators(3, 0, false, WeaponId.Fists, false);
                _actors.End(1f / 30f);
                for (uint id = 2; id < 4; ++id)
                {
                    var name = ((OverheadIndicators)Field(Actor(id), "Ind")).NameDrawnBounds;
                    Assert.IsTrue(_actors.NameShown(id));
                    float track = Bar(id).bounds.center.x;
                    Assert.AreEqual(track, name.center.x, .08f);
                    Assert.Less(Mathf.Abs(track - Position(id).x), 1.35f);
                }
            }
            Assert.AreEqual(Position(2).x, Bar(2).bounds.center.x, .04f);
        }

        [Test]
        public void ALongLocalNameWithTwoSealsAndAReadyWishFitsBelowTheTarget()
        {
            _actors.EnableSculpture();
            for (int frame = 0; frame < 12; frame++)
            {
                _time += 1f / 30f;
                _actors.Begin();
                _actors.Present(1, 422, 390, -1.57f, 72, FactionId.Fire, ActorStatus.Alive,
                    WeaponId.Fists, ActorKind.Player, null, 0, 0, true, 17);
                var marks = new OverheadIndicators.Marks { Name = "p02afc6e6953", Top1 = 2, Top2 = 7 };
                _actors.PresentMarks(1, in marks);
                _actors.PresentIndicators(1, 0, false, WeaponId.Fists, false, wishState: 1);
                _actors.Present(2, 422, 294, 1.57f, 86, null, ActorStatus.Alive,
                    WeaponId.Shield, ActorKind.TrainingDummy, null, 0, 0, false);
                _actors.PresentIndicators(2, 0, false, WeaponId.Fists, false);
                _actors.End(1f / 30f);
            }
            var label = ((OverheadIndicators)Field(Actor(1), "Ind")).NameDrawnBounds;
            Assert.AreEqual(Position(1).x, Bar(1).bounds.center.x, .01f);
            Assert.Less(label.max.y, Position(2).y);
            Assert.Greater(label.min.y, Bar(1).bounds.max.y);
        }

        [Test]
        public void ABodyStatusDoesNotRideTheHeldWeapon()
        {
            _actors.EnableSculpture();
            float localY = 0;
            float barY = 0;
            foreach (var weapon in new[] { WeaponId.Fists, WeaponId.Axe })
            {
                _time += 1f / 30f;
                _actors.Begin();
                _actors.Present(1, 422, 390, 1.57f, 72, FactionId.Fire, ActorStatus.Alive,
                    weapon, ActorKind.Player, null, Indicators.Silenced, 0, true);
                _actors.PresentMarks(1, new OverheadIndicators.Marks { Name = "Eldra" });
                _actors.PresentIndicators(1, 0, false, WeaponId.Fists, false);
                _actors.End(1f / 30f);
                var glyphs = (SpriteRenderer[])Field(Field(Actor(1), "Ind"), "_glyphs");
                var silence = glyphs[(int)StatusKind.Silence];
                Assert.IsTrue(silence.enabled);
                if (weapon == WeaponId.Fists)
                {
                    localY = silence.transform.localPosition.y;
                    barY = Bar(1).bounds.center.y;
                }
                else
                {
                    Assert.AreEqual(localY, silence.transform.localPosition.y, .001f);
                    Assert.Greater(Bar(1).bounds.center.y, barY + .15f);
                }
            }
        }

        [Test]
        public void ClassicActorsRetainTheirOwnAnchors()
        {
            Draw(false);
            Assert.AreEqual(0f, (float)Field(Actor(1), "ReadoutCrown"));
            Assert.IsNull(Field(Actor(1), "Figure"));
            Assert.AreEqual(0, Bar(1).transform.position.x - Position(1).x, .001);
        }

        [Test]
        public void NoNameOrTrackOnTheMapOrAfterDefeat()
        {
            _actors.EnableSculpture();
            Draw(true);
            Assert.IsTrue(Bar(1).enabled);
            WorldLabelVisibility.Hidden = true;
            Draw(true);
            Assert.IsFalse(Bar(1).enabled);
            Assert.IsFalse(Bar(2).enabled);
            WorldLabelVisibility.Hidden = false;
            Draw(false, ActorStatus.Dead);
            Assert.IsFalse(Bar(1).enabled);
            Assert.IsFalse(_actors.NameShown(1));
            Assert.AreEqual(0f, (float)Field(Actor(1), "ReadoutCrown"));
        }

        [Test]
        public void UnknownModelsHaveNoInventedHeight()
        {
            Type table = typeof(SpriteActorPresenter).Assembly.GetType("Roguehalla.Client.SculptedReadoutCrown", true);
            var get = table.GetMethod("TryGet", BindingFlags.Static | BindingFlags.NonPublic);
            var args = new object[] { "Unknown", 1f };
            Assert.IsFalse((bool)get.Invoke(null, args));
            Assert.AreEqual(0f, args[1]);
        }
    }
}
