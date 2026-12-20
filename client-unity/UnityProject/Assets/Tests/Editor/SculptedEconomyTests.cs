using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Client;
using Roguehalla.Net;
using Roguehalla.Net.Ui;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedEconomyTests
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        GameObject _root;
        SpriteActorPresenter _actors;
        Func<float> _oldClock;
        float _now;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Actor cost regression");
            _actors = new SpriteActorPresenter(_root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            _oldClock = SpriteActorPresenter.FadeClock;
            _now = 100f;
            SpriteActorPresenter.FadeClock = () => _now;
        }

        [TearDown]
        public void TearDown()
        {
            SpriteActorPresenter.FadeClock = _oldClock;
            _actors?.DisposeSculpture();
            if (_root) Object.DestroyImmediate(_root);
        }

        object Art(uint id)
        {
            var field = typeof(SpriteActorPresenter).GetField("_active", Fields);
            return ((IDictionary)field.GetValue(_actors))[id];
        }

        static object Read(object obj, string field) => obj.GetType().GetField(field, Fields).GetValue(obj);
        static SpriteRenderer Child(GameObject root, string name)
        {
            foreach (var r in root.GetComponentsInChildren<SpriteRenderer>(true))
                if (r.name == name) return r;
            Assert.Fail("Missing renderer: " + name);
            return null;
        }

        void Present(uint id, float x, ushort effects, float barrier, byte step, bool local)
        {
            _actors.Begin();
            _actors.Present(id, x, 640f, 0, 70, FactionId.Frost, ActorStatus.Alive, WeaponId.Sword,
                ActorKind.Player, null, effects, 0, local, barrier, step);
            _actors.PresentIndicators(id, 0, false, WeaponId.Fists, false);
            _actors.End(1f / 60f);
            _actors.StepFades();
        }

        [Test]
        public void RealStatusAndBarrierSurviveRepeatedPresentationAndPoolReuse()
        {
            Present(1, 640, Indicators.Stunned | Indicators.Rooted, 60, 5, true);
            var art = Art(1);
            var root = (GameObject)Read(art, "Root");
            var stun = Child(root, "Status stun");
            var bubble = Child(root, "Barrier bubble");
            var ticks = (SpriteRenderer[])Read(art, "BarrierRing");
            var icons = (SpriteRenderer[])Read(art, "StatusIcons");
            for (int i = 0; i < 4; i++)
            {
                _now += 1f / 60f;
                Present(1, 640 + i, Indicators.Stunned | Indicators.Rooted, 60, 5, true);
                Assert.IsTrue(stun.enabled);
                Assert.IsTrue(bubble.enabled);
                foreach (var r in ticks) Assert.IsFalse(r.enabled);
                foreach (var r in icons) Assert.IsFalse(r.enabled);
            }
            _actors.Retain(new HashSet<uint>());
            Assert.IsFalse(root.activeSelf);
            Present(2, 640, 0, 0, 0, true);
            Assert.AreSame(art, Art(2), "The sole pooled art is reused");
            Assert.IsTrue(root.activeSelf);
            Assert.IsFalse(stun.enabled);
            Assert.IsFalse(bubble.enabled);
            foreach (var r in ticks) Assert.IsFalse(r.enabled);
            foreach (var r in icons) Assert.IsFalse(r.enabled);
        }

        [Test]
        public void EntryHiddenAndReentryKeepTheSameVisibilityContract()
        {
            Present(3, 640, Indicators.Stunned, 60, 5, false);
            Assert.IsTrue(_actors.TryOpacity(3, out var opacity));
            Assert.That(opacity, Is.LessThan(.1f));
            _now += 1f;
            Present(3, 640, Indicators.Stunned, 60, 5, false);
            Assert.IsTrue(_actors.TryOpacity(3, out opacity));
            Assert.That(opacity, Is.EqualTo(1f).Within(.01f));
            var root = (GameObject)Read(Art(3), "Root");
            Present(3, 640, Indicators.Hidden | Indicators.Stunned, 60, 5, false);
            Assert.IsFalse(root.activeSelf, "Remote hidden actor must not be drawn");
            Present(3, 640, Indicators.Stunned, 60, 5, false);
            Assert.IsTrue(root.activeSelf);
            Assert.IsTrue(Child(root, "Status stun").enabled);
            Assert.IsTrue(Child(root, "Barrier bubble").enabled);
        }

        [Test]
        public void OffscreenFigureCullingDoesNotRemoveMembershipOrBreakReturn()
        {
            _actors.EnableSculpture();
            var setView = typeof(SpriteActorPresenter).GetMethod("SculptureViewport", Fields);
            Assert.NotNull(setView);
            setView.Invoke(_actors, new object[] { true, Roguehalla.Client.ArenaView.WorldPoint(640, 640), new Vector2(3, 3) });
            Present(4, 640, Indicators.Stunned, 60, 5, false);
            var art = Art(4);
            Assert.NotNull(Read(art, "Figure"), "Requires installed sculpture banks");
            Present(4, 50000, Indicators.Stunned, 60, 5, false);
            Assert.IsTrue(_actors.Contains(4));
            Assert.IsNull(Read(art, "Figure"), "Remote figure is outside the padded view");
            Present(4, 640, Indicators.Stunned, 60, 5, false);
            Assert.NotNull(Read(art, "Figure"));
            Assert.IsTrue(Child((GameObject)Read(art, "Root"), "Status stun").enabled);
        }
    }
}
