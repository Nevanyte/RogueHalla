#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Client;
using UnityEngine;

public sealed class SculptedVitalsOracleTests
{
    static Type Pigment => typeof(SpriteActorPresenter).Assembly.GetType("Roguehalla.Client.ActorVitalPigment");
    static MethodInfo Method(Type type, string name) => type.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);

    [Test]
    public void SharedSheetHasDistinctTrackHealthAndBarrierMarks()
    {
        Assert.That(Pigment, Is.Not.Null, "sculpted bars still use the old square pigment");
        var pixel = Method(Pigment, "Pixel");
        Assert.That(pixel, Is.Not.Null);
        Color32 bronze = (Color32)pixel.Invoke(null, new object[] { 0, 20, 125 });
        Assert.That(bronze.r, Is.GreaterThan(bronze.b));
        Color32 lip = (Color32)pixel.Invoke(null, new object[] { 1, 64, 0 });
        Assert.That(lip.a, Is.EqualTo(0));
        Color32 health = (Color32)pixel.Invoke(null, new object[] { 1, 20, 80 });
        Color32 shield = (Color32)pixel.Invoke(null, new object[] { 2, 20, 80 });
        Assert.That(health.a, Is.EqualTo(255));
        Assert.That(shield.a, Is.EqualTo(255));
        Assert.That(health.r, Is.Not.EqualTo(shield.r));
    }
}
#endif
