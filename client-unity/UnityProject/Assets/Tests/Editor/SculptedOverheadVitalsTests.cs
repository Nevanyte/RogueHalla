#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Client;
using UnityEngine;

public sealed class SculptedVitalsTests
{
    static Type Pigment => typeof(SpriteActorPresenter).Assembly.GetType("Roguehalla.Client.ActorVitalPigment");
    static MethodInfo Method(Type type, string name) => type.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);

    [Test]
    public void SwitchingArtKeepsBoundsOrderTintAndFade()
    {
        Assert.That(Pigment, Is.Not.Null);
        var ink = typeof(SpriteActorPresenter).Assembly.GetType("Roguehalla.Client.ActorOverheadInk", true);
        var bars = Method(ink, "Bars");
        var root = new GameObject("Vital pigment probe");
        try
        {
            SpriteRenderer Make(string name, int order, Color color)
            {
                var go = new GameObject(name, typeof(SpriteRenderer));
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(1, 2, 0);
                go.transform.localScale = new Vector3(.6f, .1f, 1);
                var r = go.GetComponent<SpriteRenderer>();
                r.sortingOrder = order; r.color = color;
                return r;
            }
            var track = Make("track", 4, new Color(.1f, .1f, .1f, .37f));
            var hp = Make("health", 5, new Color(.2f, .8f, .3f, .37f));
            var barrier = Make("barrier", 6, new Color(.2f, .8f, .7f, .37f));
            Color hpTint = hp.color, barrierTint = barrier.color;
            bars.Invoke(null, new object[] { track, hp, barrier, true });
            var first = track.sprite;
            Assert.That(first, Is.Not.Null);
            Assert.That(hp.sprite, Is.SameAs(barrier.sprite));
            Assert.That(track.sprite.texture, Is.SameAs(hp.sprite.texture));
            Assert.That(hp.sprite.rect.Overlaps(track.sprite.rect), Is.False);
            Assert.That(hp.sprite.texture.width, Is.EqualTo(2 * hp.sprite.texture.height));
            Assert.That(track.sprite.bounds.size.x, Is.EqualTo(1f).Within(.001f));
            Assert.That(track.sprite.bounds.size.y, Is.EqualTo(1f).Within(.001f));
            Assert.That(track.color.a, Is.EqualTo(.37f).Within(.001f));
            Assert.That(hp.color, Is.EqualTo(hpTint));
            Assert.That(barrier.color, Is.EqualTo(barrierTint));
            bars.Invoke(null, new object[] { track, hp, barrier, true });
            Assert.That(track.sprite, Is.SameAs(first));
            Assert.That(track.sortingOrder, Is.EqualTo(4));
            Assert.That(track.transform.localScale, Is.EqualTo(new Vector3(.6f, .1f, 1)));
            bars.Invoke(null, new object[] { track, hp, barrier, false });
            Assert.That(track.sprite, Is.Not.SameAs(first));
            Assert.That(track.sprite, Is.SameAs(hp.sprite));
            Assert.That(hp.sprite, Is.SameAs(barrier.sprite));
            Assert.That(track.color.a, Is.EqualTo(.37f).Within(.001f));
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
#endif
