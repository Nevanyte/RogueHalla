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
    public sealed class SculptedCastingTests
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

        static void Facing(object figure, float angle) =>
            figure.GetType().GetMethod("Face", Inside).Invoke(figure, new object[] { angle });

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void WandStillPointsDownTheAttackAfterGroundProjection(int id)
        {
            var figure = Draw(id, held: WeaponId.Wand);
            var fighter = (BrushFighter)Get(figure, "_hero");
            var strike = new WeaponPose(fighter);
            for (int k = 0; k < 3; k++)
            {
                strike.Select("Wand", k, Vector3.left);
                fighter.Show(strike.Clip, strike.Clip.Release);
                float largest = 0;
                for (int h = 0; h < 64; h++)
                {
                    float aim = h * Mathf.PI / 32;
                    Facing(figure, aim);
                    Vector3 line = strike.Tip - fighter.right.position;
                    var seen = new Vector2(line.x, -line.y / ArenaView.GroundSquash);
                    var forward = new Vector2(Mathf.Cos(aim), Mathf.Sin(aim));
                    largest = Mathf.Max(largest, Vector2.Angle(seen, forward));
                }
                Assert.Less(largest, 7, strike.Clip.name);
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void MovingBowTurnsOnlyAfterLooseAndKeepsItsReachBetweenHands(int id)
        {
            var figure = Draw(id, held: WeaponId.Bow);
            var hero = (BrushFighter)Get(figure, "_hero");
            var strike = new WeaponPose(hero);
            var state = Get(figure, "_bowTravel");
            var apply = state.GetType().GetMethod("Apply", Inside);
            for (int k = 0; k < 3; k++)
            {
                strike.Select("Bow", k, Vector3.left);
                var clip = strike.Clip;
                for (int side = -1; side <= 1; side++)
                {
                    float peak = 0;
                    for (int f = clip.mark; f <= clip.n; f++)
                    {
                        float t = f / 30f;
                        hero.Show(clip, t);
                        float reach = Vector3.Distance(hero.right.position, hero.left.position);
                        var look = strike.head.rotation;
                        var load = strike.chest.rotation;
                        var tip = strike.Tip;
                        var hips = strike.pelvis.position;
                        apply.Invoke(state, new object[] { strike, t + 10, 10f, t, clip.Release, clip.Duration,
                            Vector3.right * (4 * side) });
                        float bend = Quaternion.Angle(load, strike.chest.rotation);
                        peak = Mathf.Max(peak, bend);
                        Assert.Less(Quaternion.Angle(look, strike.head.rotation), .1f);
                        Assert.Less(Vector3.Distance(hips, strike.pelvis.position), .0001f);
                        Assert.AreEqual(reach, Vector3.Distance(hero.right.position, hero.left.position), .0002f);
                        if (side == 0 || f <= clip.mark + 2 || f == clip.n)
                            Assert.Less(Vector3.Distance(tip, strike.Tip), .0001f);
                    }
                    if (side != 0) Assert.That(peak, Is.InRange(2f, 10.01f));
                }
            }
        }
    }
}
