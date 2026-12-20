// Use the actual training prop, actor transform and health renderer.
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Roguehalla.Net;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedCrownOracleTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void TrainingTrackBelongsToItsShortFigure(bool shield)
        {
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            const uint id = 44;
            var root = new GameObject("Training height");
            var actors = new SpriteActorPresenter(root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            var prior = SpriteActorPresenter.FadeClock;
            float time = 15f;
            try
            {
                SpriteActorPresenter.FadeClock = () => time;
                actors.EnableSculpture();
                for (int i = 0; i < 5; ++i)
                {
                    time += .05f;
                    actors.Begin();
                    actors.Present(id, 282, 314, i * .5f, 72, null, ActorStatus.Alive,
                        shield ? WeaponId.Shield : (WeaponId?)null, ActorKind.TrainingDummy, null, 0, 0, false);
                    actors.PresentIndicators(id, 0, false, WeaponId.Fists, false);
                    actors.End(.05f);
                }
                object Get(object o, string key) => o.GetType().GetField(key, fields).GetValue(o);
                var members = (IDictionary)Get(actors, "_active");
                var art = members[id];
                var body = (GameObject)Get(art, "Root");
                var figure = Get(art, "Figure");
                Assert.AreEqual(shield ? "TrainingDummy_Shield" : "TrainingDummy", Get(figure, "Key"));
                var track = (SpriteRenderer)Get(art, "HpBack");
                Assert.IsTrue(track.enabled);
                Assert.That(track.transform.position.y - body.transform.position.y, Is.InRange(1.18f, 1.50f),
                    "Keep the label close to the visible crown at the real dummy scale.");
            }
            finally
            {
                SpriteActorPresenter.FadeClock = prior;
                actors.DisposeSculpture();
                Object.DestroyImmediate(root);
            }
        }
    }
}
