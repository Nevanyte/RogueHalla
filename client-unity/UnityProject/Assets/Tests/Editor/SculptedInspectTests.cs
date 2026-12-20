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

public sealed class SculptedInspectTests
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
    public void PaintedRowsUseOnlyModelLinesAndStayInsideMeasuredCard()
    {
        Assert.That(Ink, Is.Not.Null);
        var host = new GameObject("Inspector probe", typeof(RectTransform));
        try
        {
            var root = (RectTransform)host.transform;
            root.sizeDelta = new Vector2(330, 300);
            var card = Activator.CreateInstance(Ink, BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object[] { root }, null);
            var row = Row();
            var lines = new List<string>();
            Assert.That(InspectorCard.Build(row, 1, lines), Is.True);
            Assert.That((bool)Method(Ink, "Set").Invoke(card, new object[] { row, lines }), Is.True,
                "the staged ink HUD and match art resources must be present");
            foreach (float width in new[] { 230f, 330f })
            foreach (float size in new[] { 11.9f, 14f, 21f })
            {
                float height = (float)Method(Ink, "Arrange").Invoke(card, new object[] { width, size });
                root.sizeDelta = new Vector2(width, height);
                var labels = host.GetComponentsInChildren<TMP_Text>(true);
                Assert.That(labels.Length, Is.EqualTo(4));
                for (int i = 0; i < labels.Length; i++)
                {
                    Assert.That(labels[i].text, Is.EqualTo(lines[i]));
                    Assert.That(labels[i].fontSize, Is.EqualTo(size).Within(.01f));
                    var need = labels[i].GetPreferredValues(labels[i].text, labels[i].rectTransform.rect.width, 0f);
                    Assert.That(need.y, Is.LessThanOrEqualTo(labels[i].rectTransform.rect.height + 1f));
                }
                foreach (var g in host.GetComponentsInChildren<Graphic>(true))
                    Assert.That(g.raycastTarget, Is.False, g.name);
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(host); }
    }

    [Test]
    public void ChangedLocalIdentityCannotLeaveAnOldCardVisible()
    {
        var host = new GameObject("Inspector visibility probe", typeof(RectTransform));
        try
        {
            var view = new InspectorCardView(host.transform);
            var rows = new List<InterpActor> { Row() };
            view.Show(rows, 7, 0, 1);
            Assert.That(view.Visible, Is.True);
            view.Show(rows, 7, 0, 7);
            Assert.That(view.Visible, Is.False);
            var row = rows[0]; row.Effects = 256; rows[0] = row;
            view.Show(rows, 7, 0, 1);
            Assert.That(view.Visible, Is.False);
            row.Effects = 128; rows[0] = row;
            view.Show(rows, 7, 0, 1);
            Assert.That(view.Visible, Is.False);
        }
        finally { UnityEngine.Object.DestroyImmediate(host); }
    }
}
#endif
