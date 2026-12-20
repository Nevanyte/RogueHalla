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
    public sealed class SculptedCastingOracleTests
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
            _root = new GameObject("Hero move alignment");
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

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void WandAtReleaseStaysWithinSixDegreesOfCommittedForwardOnAllThreeShots(int id)
        {
            var hero = (BrushFighter)Get(Draw(id, held: WeaponId.Wand), "_hero");
            var pose = new WeaponPose(hero);
            for (int i = 0; i < 3; i++)
            {
                pose.Select("Wand", i, Vector3.right);
                hero.Show(pose.Clip, pose.Clip.Release);
                var direction = hero.transform.InverseTransformDirection(pose.Tip - hero.right.position);
                float angle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                Assert.Greater(direction.z, .72f);
                Assert.That(Mathf.Abs(angle), Is.LessThan(6f), pose.Clip.name);
            }
        }
    }
}
