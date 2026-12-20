using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>A short attacking arm must still communicate the extent of the supplied melee sector.</summary>
    public sealed class SculptedContactOracleTests
    {
        [Test]
        public void EmberImpShowsTheOuterPartOfTheObservedAxeLaneAtRelease()
        {
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            const uint id = 104;
            const float length = 112;
            var root = new GameObject("Short implement and long axe reach");
            var actors = new SpriteActorPresenter(root.transform, null);
            var before = SpriteActorPresenter.FadeClock;
            var saved = new List<WeaponShape>();
            var shapes = typeof(WeaponShapes).GetField("Rows", BindingFlags.Static | BindingFlags.NonPublic);
            saved.AddRange(((Dictionary<byte, WeaponShape>)shapes.GetValue(null)).Values);
            using var brush = new InkCanvas(root.transform, false, 1530);
            try
            {
                SpriteActorPresenter.FadeClock = () => 50;
                actors.EnableSculpture();
                WeaponShapes.Set(new[] { new WeaponShape { Weapon = (byte)WeaponId.Axe, Kind = 1,
                    Reach = length, HalfArc = Mathf.PI * .5f } });
                void Draw()
                {
                    actors.Begin();
                    actors.Present(id, 512, 544, 0, 88, FactionId.Fire, ActorStatus.Alive, WeaponId.Axe,
                        ActorKind.RegionalMob, MobTypeId.EmberImp, 0, 0, false);
                    actors.End();
                }
                object Run(string method, params object[] values) =>
                    typeof(SpriteActorPresenter).GetMethod(method, flags).Invoke(actors, values);
                Draw();
                Run("SculptureCue", id, InkMove.Axe, 0f, 0f, false);
                Draw();
                var foot = ArenaView.WorldPoint(512, 544);
                brush.Begin(false, false);
                Assert.IsTrue((bool)Run("PaintFigure", brush, id, InkMove.Axe, foot, 0f, 0f, false, 0, 79u, false));
                var points = (Vector3[])typeof(InkCanvas).GetField("_position", flags).GetValue(brush);
                float far = 0, reach = length * ArenaView.Scale;
                for (int i = 0; i < brush.Used; i++)
                {
                    var v = points[i] - foot;
                    v.y /= ArenaView.GroundSquash;
                    Assert.LessOrEqual(v.magnitude, reach + .0001f);
                    Assert.GreaterOrEqual(v.x, -.0001f);
                    if (Mathf.Abs(v.y) < .2f) far = Mathf.Max(far, v.x);
                }
                Assert.Greater(brush.Used, 0);
                Assert.GreaterOrEqual(far, reach * .8f, "The forward stroke falls short of the attack lane");
            }
            finally
            {
                WeaponShapes.Set(saved);
                SpriteActorPresenter.FadeClock = before;
                actors.DisposeSculpture();
                Object.DestroyImmediate(root);
            }
        }
    }
}
