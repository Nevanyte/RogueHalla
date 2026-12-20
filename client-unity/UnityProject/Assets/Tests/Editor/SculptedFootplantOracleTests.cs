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
    public sealed class SculptedFootplantOracleTests
    {
        const BindingFlags Inside = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        static object Get(object o, string name) => o.GetType().GetField(name, Inside).GetValue(o);
        static void Put(object o, string name, object value) => o.GetType().GetField(name, Inside).SetValue(o, value);


        GameObject _root;
        SpriteActorPresenter _actors;
        Func<float> _old;
        float _clock;

        [SetUp]
        public void Setup()
        {
            _root = new GameObject("Foot support at the sampled pose");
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

        object Draw(int id, float x = 500, float y = 430, WeaponId? held = null)
        {
            bool hero = id < 5;
            uint key = (uint)(5 + id);
            _actors.Begin();
            _actors.Present(key, x, y, .97f, 100, hero ? (FactionId?)id : null, ActorStatus.Alive, held,
                hero ? ActorKind.Player : ActorKind.RegionalMob, hero ? null : (MobTypeId?)(id - 5), 0, 0, hero);
            _actors.End();
            return Get(((IDictionary)Get(_actors, "_active"))[key], "Figure");
        }

        [Test]
        public void AHeroExposesTheFootContactOfThisPoseOnly()
        {
            var actor = Draw(0);
            var contacts = actor.GetType().GetMethod("ContactsAt", Inside);
            Assert.NotNull(contacts, "Project the visible sole after posing the actual hero.");
            for (int frame = 1; frame <= 48; frame++)
            {
                _clock += 1f / 30;
                actor = Draw(0, 500 + frame * 3, 430);
            }
            object Find(float time) => contacts.Invoke(actor, new object[] { time });
            Assert.NotNull(Find(_clock));
            Assert.IsNull(Find(_clock - .05f), "Stale contacts cannot be reused.");
            Assert.IsNull(Find(_clock + .05f));
        }
    }
}

