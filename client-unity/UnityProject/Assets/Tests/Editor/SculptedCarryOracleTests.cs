using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedCarryOracleTests
    {
        const BindingFlags Inside = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        static object Get(object o, string name) => o.GetType().GetField(name, Inside).GetValue(o);

        GameObject _root;
        SpriteActorPresenter _actors;
        Func<float> _old;
        float _clock;

        [SetUp]
        public void Setup()
        {
            _root = new GameObject("Carry change and established guard");
            _actors = new SpriteActorPresenter(_root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            _old = SpriteActorPresenter.FadeClock;
            _clock = 12;
            SpriteActorPresenter.FadeClock = () => _clock;
            _actors.EnableSculpture();
        }

        [TearDown]
        public void Cleanup()
        {
            SpriteActorPresenter.FadeClock = _old;
            _actors.DisposeSculpture();
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void ReplacingASwordWithAnAxeSettlesThroughTheChestBeforeMatchingTheHeldGuard()
        {
            Transform Chest(uint key)
            {
                var actor = Get(((IDictionary)Get(_actors, "_active"))[key], "Figure");
                var hero = (BrushFighter)Get(actor, "_hero");
                return hero.joints.First(j => j.name == "Chest");
            }

            float Frame(float step, WeaponId first)
            {
                _clock += step;
                _actors.Begin();
                for (uint key = 1; key <= 2; key++)
                    _actors.Present(key, 500, 430, .97f, 100, (FactionId)0, ActorStatus.Alive,
                        key == 1 ? first : WeaponId.Axe, ActorKind.Player, null, 0, 0, true);
                _actors.End(step);
                return Quaternion.Angle(Chest(1).localRotation, Chest(2).localRotation);
            }

            for (int frame = 0; frame < 12; frame++) Frame(1f / 30, WeaponId.Sword);
            Frame(.03f, WeaponId.Axe);
            float settling = Frame(.09f, WeaponId.Axe);
            Assert.That(settling, Is.GreaterThan(2f), "The visible change of weapon needs its own weight.");
            Assert.That(settling, Is.LessThan(9f));
            Assert.That(Frame(.11f, WeaponId.Axe), Is.LessThan(.15f));
        }
    }
}
