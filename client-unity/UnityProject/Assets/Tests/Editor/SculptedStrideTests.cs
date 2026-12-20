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
    public sealed class SculptedStrideTests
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
            _root = new GameObject("Travel at speed boundaries");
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

        static Vector3[] Positions(Transform[] joints) => joints.Select(j => j.position).ToArray();

        static void Compare(Transform[] joints, Vector3[] expected, float limit, string info)
        {
            float worst = 0;
            for (int i = 0; i < joints.Length; i++)
                worst = Mathf.Max(worst, (joints[i].position - expected[i]).magnitude);
            Assert.LessOrEqual(worst, limit, info);
        }

        [Test]
        public void EachMovingRigKeepsItsFeetUnderItAtBothEndsOfTheBlend()
        {
            for (int id = 0; id < 35; id++)
            {
                var a = Draw(id);
                bool hero = id < 5;
                var root = (Transform)Get(a, "Root");
                var start = root.position;
                var joints = hero ? ((BrushFighter)Get(a, "_hero")).joints : (Transform[])Get(a, "_joints");
                var walk = a.GetType().GetMethod("Walk", Inside);
                var feet = a.GetType().GetMethod("Feet", Inside);
                void Sample(float speed, float heading, bool reduced)
                {
                    Put(a, "_velocity", new Vector3(Mathf.Cos(heading), 0, Mathf.Sin(heading)) * speed);
                    walk.Invoke(a, new object[] { .97f, reduced, _clock });
                    if (!hero) feet.Invoke(a, new object[] { _clock, false, reduced, false });
                }
                Put(a, "_clock", .47f);
                Put(a, "_phase", .31f);
                foreach (float edge in hero ? new[] { .1f, .75f, 3.3f, 3.9f, 4.5f } : new[] { .13f, .85f })
                {
                    for (int d = 0; d < 8; d++)
                    {
                        Sample(edge - .0001f, d * Mathf.PI / 4, false);
                        var p = Positions(joints);
                        Sample(edge + .0001f, d * Mathf.PI / 4, false);
                        Compare(joints, p, .004f, id + " at " + edge);
                    }
                }
                Sample(.01f, .34f, true);
                var still = Positions(joints);
                Sample(5, -1.5f, true);
                Compare(joints, still, .0001f, "Reduced motion " + id);
                Assert.AreEqual(start, root.position);
            }
        }

        [TestCase("Hit")]
        [TestCase("Channel")]
        public void APlantedActionEasesIntoMotion(string key)
        {
            for (int role = 0; role < 5; role++)
            {
                var a = Draw(role);
                var hero = (BrushFighter)Get(a, "_hero");
                var act = a.GetType().GetMethod("Act", Inside);
                var clip = hero.Find(key);
                var args = new object[] { clip, .09f, false, key == "Hit" };
                Put(a, "_clock", .31f);
                foreach (float edge in new[] { .1f, .75f, 3.9f })
                {
                    Put(a, "_velocity", Vector3.left * (edge - .0001f));
                    act.Invoke(a, args);
                    var p = Positions(hero.joints);
                    Put(a, "_velocity", Vector3.left * (edge + .0001f));
                    act.Invoke(a, args);
                    Compare(hero.joints, p, .002f, key + " at " + edge);
                }
            }
        }

        [Test]
        public void EveryWeaponKeepsTheReceivedAngleWhenRunningAcrossItsAim()
        {
            float x = 500, y = 430;
            for (int role = 0; role < 5; role++)
            for (int slot = 0; slot < 6; slot++)
            for (int sector = 0; sector < 8; sector++)
            {
                float aim = sector * Mathf.PI / 4;
                _clock += .66f;
                Draw(role, x, y, (WeaponId)slot);
                float speed = sector % 2 == 0 ? 3.899f : 3.901f;
                x -= Mathf.Sin(aim) * speed * 1.6f;
                y += Mathf.Cos(aim) * speed * 1.6f;
                _clock += .05f;
                var a = Draw(role, x, y, (WeaponId)slot);
                a.GetType().GetMethod("Cue", Inside).Invoke(a, new object[]
                    { (InkMove)((int)InkMove.Sword + slot), aim, 0f, _clock, false });
                var seen = Draw(role, x, y, (WeaponId)slot);
                Assert.AreSame(a, seen);
                Assert.IsTrue((bool)Get(a, "_released"));
                var actual = (float)a.GetType().GetProperty("Heading", Inside).GetValue(a);
                Assert.That(actual, Is.EqualTo(aim).Within(.0001f));
                float drift = Vector3.Distance(((Transform)Get(a, "Root")).position, ArenaView.WorldPoint(x, y));
                Assert.Less(drift, .0001f);
            }
        }
    }
}
