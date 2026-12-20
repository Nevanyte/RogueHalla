using System;
using System.Collections;
using System.Collections.Generic;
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
    public sealed class SculptedAttackinkTests
    {
        const BindingFlags Access = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        GameObject _root;
        InkCanvas _ink;
        SpriteActorPresenter _actors;
        Func<float> _clock;
        float _now;

        static object Invoke(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Access).Invoke(target, args);
        static T Read<T>(object target, string field) =>
            (T)target.GetType().GetField(field, Access).GetValue(target);
        Vector3[] Points() => Read<Vector3[]>(_ink, "_position").Take(_ink.Used).ToArray();

        [SetUp]
        public void StartScene()
        {
            _root = new GameObject("Painted release");
            _ink = new InkCanvas(_root.transform, false, 1530);
            _actors = new SpriteActorPresenter(_root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            _actors.EnableSculpture();
            _clock = SpriteActorPresenter.FadeClock;
            SpriteActorPresenter.FadeClock = () => _now;
            _now = 10;
        }

        [TearDown]
        public void EndScene()
        {
            _actors.DisposeSculpture();
            _ink.Dispose();
            SpriteActorPresenter.FadeClock = _clock;
            Object.DestroyImmediate(_root);
        }

        void Actor(int hero, bool local, uint start, float angle, WeaponId item = WeaponId.Bow)
        {
            _now += .05f;
            _actors.Begin();
            _actors.Present(4, 130, 212 + _now, angle, 92, (FactionId)hero, ActorStatus.Alive, item,
                ActorKind.Player, null, 0, 0, local, drawStartedAt: start, sampleTickMs: 3200);
            _actors.End(.05f);
        }

        Vector3[] StringInk(bool reduced = false)
        {
            _ink.Begin(reduced, false);
            Invoke(_actors, "PaintDrawnBow", _ink, 4u);
            Assert.Zero(_ink.Dropped);
            return Points();
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void ThePrivateDrawTurnsWithTheNockAndClearsWithoutTriggeringRelease(int hero)
        {
            Actor(hero, true, 0, .2f);
            Assert.IsEmpty(StringInk());
            Actor(hero, true, 3000, .2f);
            var side = StringInk();
            Assert.IsNotEmpty(side);
            Assert.IsEmpty(StringInk(true));
            Actor(hero, true, 3000, 2.71f);
            var back = StringInk();
            Assert.IsNotEmpty(back);
            Assert.AreNotEqual(side[0], back[0]);
            Actor(hero, true, 0, 2.71f);
            Assert.IsEmpty(StringInk());
            var figure = Read<object>(Read<IDictionary>(_actors, "_active")[4u], "Figure");
            Assert.AreEqual(0, Read<int>(figure, "_next"));
            Assert.IsFalse((bool)Invoke(_actors, "IsFinishingStroke", 4u));
            Actor(hero, true, 3000, .2f);
            Actor(hero, true, 3000, .2f, WeaponId.Axe);
            Assert.IsEmpty(StringInk());
        }

        [Test]
        public void ARemoteOrMissingArcherNeverPaintsThePrivateDraw()
        {
            Assert.IsEmpty(StringInk());
            Actor(1, false, 3000, .25f);
            Assert.IsEmpty(StringInk());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TwoStrandsLoopBehindAnOrbAndDropAsAWholeWhenCrowded(bool economical)
        {
            void Orb(float phase) => Invoke(_ink, "Wake", false, Vector3.zero, 0f, phase, 2, 11u);
            Vector3[] Capture(float p, bool calm)
            {
                _ink.Begin(calm, economical);
                Orb(p);
                return Points();
            }
            var full = Capture(.07f, false);
            Assert.NotZero(full.Length);
            Assert.That(full.Max(v => v.x), Is.LessThan(-.12f));
            CollectionAssert.AreNotEqual(full, Capture(.39f, false));
            CollectionAssert.AreEqual(Capture(.21f, true), Capture(.61f, true));
            Assert.IsEmpty(Capture(float.NaN, false));
            _ink.Begin(false, economical);
            for (int i = 0; i <= InkCanvas.VertexLimit / full.Length; i++) Orb(.07f);
            Assert.Greater(_ink.Dropped, 0);
            Assert.AreEqual(0, _ink.Used % full.Length);
        }

        Vector3[] Contact(int hero, float phase, bool reduced = false)
        {
            _ink.Begin(reduced, false);
            Assert.IsTrue((bool)Invoke(_ink, "Recipient", InkMove.Critical, (byte)0, Vector3.down,
                Vector3.zero, .12f, phase, 1f, hero, 139u));
            Assert.Zero(_ink.Dropped);
            return Points();
        }

        [Test]
        public void OneHeldKeyGivesWayToFiveDistinctColourBurstsWithAQuietOption()
        {
            var white = Contact(0, 0);
            var strokes = new List<Vector3[]>();
            foreach (int faction in Enumerable.Range(0, 5))
            {
                CollectionAssert.AreEqual(white, Contact(faction, .043f / MoveBook.Seconds(InkMove.Critical)));
                var open = Contact(faction, .047f / MoveBook.Seconds(InkMove.Critical));
                Assert.IsNotEmpty(open);
                Assert.That(open.Length, Is.LessThan(1100));
                foreach (var other in strokes) CollectionAssert.AreNotEqual(other, open);
                strokes.Add(open);
                var calm = Contact(faction, .01f, true);
                CollectionAssert.AreEqual(calm, Contact(faction, .71f, true));
                Assert.Less(calm.Length, white.Length);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WindupSplitsLightAndDarkAndLeavesNoInkOnTheSwing(bool reduced)
        {
            const BindingFlags access = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", access);
            var prior = mode.GetValue(null);
            var table = typeof(WeaponShapes).GetField("Rows", access);
            var keep = ((Dictionary<byte, WeaponShape>)table.GetValue(null)).Values.ToArray();
            try
            {
                mode.SetValue(null, true);
                WeaponShapes.Set(new[] { new WeaponShape { Weapon = 3, Kind = 1, Reach = 96, HalfArc = Mathf.PI / 3 } });
                var zone = new HitZonePresenter(_root.transform, id => id == 7, "");
                zone.Position = (uint id, out float x, out float y) => { x = 112; y = 116; return true; };
                Assert.IsTrue(zone.Windup(7, 3, -.8f, 330, 1));
                zone.Tick(1.13f, reduced);
                var mesh = _root.GetComponentsInChildren<MeshFilter>().Single(f =>
                    f.sharedMesh != null && f.sharedMesh.vertexCount == 270).sharedMesh;
                Color32[] Wash() => mesh.colors32.Skip(192).Where(c => c.a != 0).ToArray();
                var pigment = Wash();
                Assert.True(pigment.Any(c => c.r < 32 && c.g < 32 && c.b < 55));
                Assert.True(pigment.Any(c => c.r > 240 && c.g > 225 && c.b > 200));
                Assert.True(zone.Swing(7, 3, 112, 116, -.8f, 1.33f));
                zone.Tick(1.34f, reduced);
                foreach (var mf in _root.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh && mf.sharedMesh.vertexCount == 270)
                        Assert.False(mf.sharedMesh.colors32.Skip(192).Any(c => c.a != 0));
            }
            finally
            {
                WeaponShapes.Set(keep);
                mode.SetValue(null, prior);
            }
        }

        [Test]
        public void EvenDiagonalInversionLeavesRoomAtTheBodyAnchor()
        {
            for (int direction = 0; direction < 16; direction++)
            {
                _ink.Begin(false, false);
                Invoke(_ink, "Recipient", InkMove.Critical, (byte)0, Vector3.down, Vector3.zero,
                    direction * Mathf.PI / 8, 0f, 1f, 2, (uint)(114 + direction));
                var points = Points();
                var indices = Read<int[]>(_ink, "_indices");
                var end = Read<int>(_ink, "_i");
                Assert.Positive(end);
                for (int j = 0; j < end; j += 3)
                {
                    var a = points[indices[j]];
                    var b = points[indices[j + 1]];
                    var c = points[indices[j + 2]];
                    var axis = (a + b + c).normalized;
                    float distance = Mathf.Min(Vector3.Dot(axis, a), Mathf.Min(Vector3.Dot(axis, b), Vector3.Dot(axis, c)));
                    if (distance < .24f)
                        Assert.Fail("An impact triangle touches the victim centre at angle " + direction);
                }
            }
        }
    }
}
