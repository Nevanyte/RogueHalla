using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Reference points measured in the authored local torso surfaces of six differently sized rigs.</summary>
    public sealed class SculptedResponsesOracleTests
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const uint Id = 81;

        [TestCase("AvalancheTroll", "Hunched troll mass", -0.00259f, 0.5858f, 0.04358f)]
        [TestCase("FrostWisp", "Dark blue flame", 0.00286f, 0.02279f, 0.02227f)]
        [TestCase("Gaoler", "Iron torso", 0.06587f, 0.51134f, 0.01942f)]
        [TestCase("MagmaBrute", "Basalt mass", -0.0019f, 0.29367f, 0.1152f)]
        [TestCase("PlagueRat", "Fur surfaces", 0.00183f, 0.60466f, 0.07438f)]
        [TestCase("SeraphShard", "Floating eye", -0.00076f, 0.01211f, 0.10399f)]
        public void ADeliveredKeyStaysOnTheVisibleMovingMass(string creature, string part, float a, float b, float c)
        {
            var root = new GameObject("Projected height under a moving recipient");
            var actors = new SpriteActorPresenter(root.transform, null);
            var before = SpriteActorPresenter.FadeClock;
            var mob = (MobTypeId)Enum.Parse(typeof(MobTypeId), creature);
            using var ink = new InkCanvas(root.transform, false, 1530);
            try
            {
                float clock = 12f;
                SpriteActorPresenter.FadeClock = () => clock;
                actors.EnableSculpture();
                var paint = actors.GetType().GetMethod("PaintResponse", Flags);
                Assert.NotNull(paint, "A fitted recipient must supply its posed centre to the contact drawing");
                for (int k = 0; k < 8; k++)
                {
                    clock += .05f;
                    float x = 512 + 2 * k, y = 704 - 3 * k;
                    actors.Begin();
                    actors.Present(Id, x, y, k * .785398f, 82, FactionId.Fire, ActorStatus.Alive, WeaponId.Axe,
                        ActorKind.RegionalMob, mob, 0, 0, false);
                    actors.End(.05f);
                    var feet = ArenaView.WorldPoint(x, y);
                    var torso = Array.Find(root.GetComponentsInChildren<Transform>(), t => t.name == part);
                    Assert.NotNull(torso, creature);
                    var expected = torso.TransformPoint(a, b, c);
                    expected.z = feet.z;
                    foreach (float width in new[] { .91f, .72f })
                    {
                        ink.Begin(false, width < .8f);
                        Assert.IsTrue((bool)paint.Invoke(actors, new object[] {
                            ink, Id, InkMove.Critical, (byte)0, feet, -.17f, 0f, width, 2, 104u }));
                        Assert.Greater(ink.Used, 0);
                        var pivot = (Vector3)typeof(InkCanvas).GetField("_origin", Flags).GetValue(ink);
                        Assert.Less((pivot - expected).magnitude, .0001f, creature + " at " + k);
                        float ground = (float)typeof(InkCanvas).GetProperty("BackRow", Flags).GetValue(ink);
                        Assert.AreEqual(feet.y, ground, .00001f);
                    }
                }
            }
            finally
            {
                SpriteActorPresenter.FadeClock = before;
                actors.DisposeSculpture();
                Object.DestroyImmediate(root);
            }
        }
    }
}
