using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public abstract class ObservedPaint
    {
        protected const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        protected SpriteActorPresenter Actors;
        protected float Now;
        GameObject _host;
        Func<float> _previous;

        [SetUp]
        public void StartObservation()
        {
            _previous = SpriteActorPresenter.FadeClock;
            Now = 100;
            SpriteActorPresenter.FadeClock = () => Now;
            _host = new GameObject("Observed ink");
            Actors = new SpriteActorPresenter(_host.transform, null);
            Actors.EnableSculpture();
        }

        [TearDown]
        public void EndObservation()
        {
            SpriteActorPresenter.FadeClock = _previous;
            Actors.DisposeSculpture();
            Object.DestroyImmediate(_host);
        }

        protected static object Field(object obj, string name) => obj.GetType().GetField(name, Flags).GetValue(obj);
        protected static Renderer Body(object figure) => ((BrushFighter)Field(figure, "_hero")).body;
        protected static Vector4 Read(Renderer surface, string key)
        {
            var block = new MaterialPropertyBlock();
            surface.GetPropertyBlock(block);
            return block.GetVector(key);
        }

        protected object Frame(float x = 120, MobTypeId? creature = null)
        {
            Actors.Begin();
            bool player = !creature.HasValue;
            Actors.Present(1, x, 96, 1.57f, 72, player ? FactionId.Sentenced : FactionId.Fire, ActorStatus.Alive,
                WeaponId.Sword, player ? ActorKind.Player : ActorKind.RegionalMob, creature, 0, 0, player);
            Actors.End();
            Actors.StepFades();
            object figure = Field(((IDictionary)Field(Actors, "_active"))[1u], "Figure");
            Assert.That(figure, Is.Not.Null);
            return figure;
        }
    }

    public sealed class ImpactTimingTests : ObservedPaint
    {
        [TestCase(true, false)]
        [TestCase(false, false)]
        [TestCase(true, true)]
        public void OnlyStrongHitsCanInvertAndOnlyBriefly(bool strong, bool reduced)
        {
            object actor = Frame();
            var present = actor.GetType().GetMethod("Present", Flags);
            var cue = actor.GetType().GetMethod("Cue", Flags);
            cue.Invoke(actor, new object[] { InkMove.Hit, 0f, 0f, Now, strong });
            Vector4 Response(float age)
            {
                // Reflection supplies the default observed hands from the presentation assembly.
                present.Invoke(actor, new object[] { Now + age, 1.57f, WeaponId.Sword, false, false, reduced,
                    10, 1f, 1f, Color.white, 0f, -1f, null });
                return Read(Body(actor), "_Response");
            }
            Assert.That(Response(-.001f).x, Is.Zero);
            float inverted = strong && !reduced ? 1f : 0f;
            Assert.That(Response(0).x, Is.EqualTo(inverted));
            Assert.That(Response(.025f).x, Is.EqualTo(inverted));
            var burst = Response(.052f);
            Assert.That(burst.x, Is.Zero);
            Assert.That(burst.y > 0, Is.EqualTo(!reduced));
            Assert.That(Response(.17f).y, Is.Zero);
        }

        [TestCase(MobTypeId.EmberImp, false)]
        [TestCase(MobTypeId.AshDrake, true)]
        public void CollapseAndFlecksHaveDistinctBoundedWindows(MobTypeId creature, bool boss)
        {
            object mark = Field(Frame(creature: creature), "_residue");
            Assert.That(mark, Is.Not.Null);
            bool Visible(float age, bool calm = false, bool defeat = true)
            {
                mark.GetType().GetMethod("Place", Flags).Invoke(mark, new object[] { defeat, age, calm, 0f, 17, .6f });
                var renderer = (Renderer)Field(mark, "_surface");
                if (!renderer || !renderer.gameObject.activeSelf) return false;
                var properties = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(properties);
                Assert.That(properties.GetFloat("_Coverage"), Is.InRange(.0001f, .601f));
                return true;
            }
            Assert.That(Visible(.02f), Is.False);
            Assert.That(Visible(.2f), Is.EqualTo(!boss));
            Assert.That(Visible(.74f), Is.True);
            Assert.That(Visible(.78f, calm: true), Is.EqualTo(boss));
            Assert.That(Visible(.81f), Is.True);
            Assert.That(Visible(.83f, defeat: false), Is.False);
            Assert.That(Visible(1.10f), Is.EqualTo(boss));
            Assert.That(Visible(1.5f), Is.False);
        }
    }
}
