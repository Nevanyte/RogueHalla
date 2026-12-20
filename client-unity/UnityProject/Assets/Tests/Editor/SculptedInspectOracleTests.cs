#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Client;
using Roguehalla.Net;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SculptedInspectOracleTests
{
    static Type Ink => typeof(InspectorCardView).Assembly.GetType("Roguehalla.Client.InspectorInkCard");
    static MethodInfo Method(Type t, string name) => t.GetMethod(name,
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic);
    static InterpActor Row() => new InterpActor
    {
        Id = 7, Kind = ActorKind.Player, Status = ActorStatus.Alive,
        Faction = FactionId.Frost, Weapon = WeaponId.Axe, HpPct = 37,
        TopStat1 = StatKey.Mr, TopStat2 = StatKey.Leech
    };

    [Test]
    public void InspectorInkHasAllNineDistinctStatSlots()
    {
        Assert.That(Ink, Is.Not.Null, "the passive inspector still has no ink treatment");
        var index = Method(Ink, "StatIndex");
        int[] expected = { 0, 1, 2, 5, 3, 6, 7, 8, 4 };
        for (int i = 0; i < expected.Length; i++)
            Assert.That((int)index.Invoke(null, new object[] { (StatKey?)(StatKey)(i + 1) }), Is.EqualTo(expected[i]));
        Assert.That((int)index.Invoke(null, new object[] { null }), Is.EqualTo(-1));
        Assert.That((int)index.Invoke(null, new object[] { (StatKey?)((StatKey)255) }), Is.EqualTo(-1));
    }
}
#endif
