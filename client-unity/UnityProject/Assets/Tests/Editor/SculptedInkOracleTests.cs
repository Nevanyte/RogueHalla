using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedInkOracleTests
    {
        const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void TheExecutionersDropAndTheInquisitorsCutHaveDifferentBrushSilhouettes()
        {
            Bounds drop = Sword(MobTypeId.Executioner);
            Bounds cut = Sword(MobTypeId.Inquisitor);
            float delta = (drop.min - cut.min).magnitude + (drop.max - cut.max).magnitude;
            Assert.Greater(delta, .12f, "Distinct sword paths must leave visibly different painted shapes.");
        }

        static Bounds Sword(MobTypeId mob)
        {
            const uint id = 8;
            var scene = new GameObject("Brush proof");
            var arena = scene.AddComponent<ArenaView>();
            var clock = SpriteActorPresenter.FadeClock;
            float time = 10;
            SpriteActorPresenter.FadeClock = () => time;
            object Read(string name) => typeof(ArenaView).GetField(name, All).GetValue(arena);
            void Call(string name, params object[] args) => typeof(ArenaView).GetMethod(name, All).Invoke(arena, args);
            try
            {
                Call("Awake");
                var actors = (SpriteActorPresenter)Read("_actors");
                actors.EnableSculpture();
                void Show(float x)
                {
                    actors.Begin();
                    actors.Present(id, x, 442, .31f, 72, (FactionId)1, ActorStatus.Alive, WeaponId.Sword,
                        ActorKind.RegionalMob, mob, 0, 0, false);
                    actors.End();
                }
                Show(400);
                Call("StartStroke", id, InkMove.Sword, 1, -.31f, 0f, false, false);
                time += .07f;
                Show(393);
                var strokes = (Array)Read("_strokes");
                var cue = strokes.GetValue(0);
                cue.GetType().GetField("Start", All).SetValue(cue, Time.unscaledTime - .07f);
                strokes.SetValue(cue, 0);
                Call("DrawStrokes", false);
                var brush = (InkCanvas)Read("_actions");
                Assert.Greater(brush.Used, 0);
                Assert.Zero(brush.Dropped);
                var bounds = (Bounds)typeof(InkCanvas).GetProperty("Envelope", All).GetValue(brush);
                Assert.Less(Vector2.Distance(bounds.center, ArenaView.WorldPoint(393, 442)), 4f);
                return bounds;
            }
            finally
            {
                SpriteActorPresenter.FadeClock = clock;
                arena.ReleasePresentation();
                Object.DestroyImmediate(scene);
            }
        }
    }
}
