using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedTitlesTests
    {
        static readonly string[] Titles =
        {
            "title-rookie", "title-wanderer", "title-gladiator", "title-unbroken",
            "title-bloodied", "title-slayer", "title-reaper", "title-bounty-hunter",
            "title-victor", "title-champion", "title-warlord", "title-rampage",
            "title-veteran", "title-glorious", "title-cycle-breaker", "title-pyre-lord",
            "title-the-judge", "title-rat-king", "title-ice-wall", "title-demon-blood"
        };

        [Test]
        public void EveryKnownTitleHasDistinctAuthoredPaths()
        {
            var field = typeof(WardrobeTitleInk).GetField("Strokes", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(field);
            var paths = (string[])field.GetValue(null);
            var accents = (string[])typeof(WardrobeTitleInk).GetField("Gleams", BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(null);
            Assert.AreEqual(paths.Length, accents.Length);
            var seen = new HashSet<int>();
            var unique = new HashSet<string>();
            foreach (string title in Titles)
            {
                int index = WardrobeTitleInk.IndexOf(title);
                Assert.That(index, Is.InRange(0, paths.Length - 1), title);
                Assert.IsTrue(seen.Add(index), title);
                Assert.IsTrue(unique.Add(paths[index]), title);
                foreach (string stroke in (paths[index] + "|" + accents[index]).Split('|'))
                {
                    Assert.That(stroke.Length, Is.GreaterThanOrEqualTo(4), title);
                    Assert.AreEqual(0, stroke.Length % 2, title);
                    foreach (char c in stroke) Assert.IsTrue(Uri.IsHexDigit(c), title);
                }
            }
            Assert.AreEqual(Titles.Length, paths.Length);
            Assert.AreEqual(-1, WardrobeTitleInk.IndexOf(null));
            Assert.AreEqual(-1, WardrobeTitleInk.IndexOf("title-unlisted"));
            Assert.AreEqual(-1, WardrobeTitleInk.IndexOf("skin-crimson"));
        }

        [Test]
        public void ActionAndStateKeepSeparateBoxesAndTheOriginalWords()
        {
            var card = (RectTransform)new GameObject("title", typeof(RectTransform)).transform;
            try
            {
                card.sizeDelta = new Vector2(312, 187);
                var state = MythicUi.Text(card, "ItemState", "Owned · ready to equip", Vector2.zero, Vector2.one, 14);
                var action = MythicUi.Button(card, "Equip", "EQUIP  ·  TITLE", Vector2.zero, Vector2.one, null);
                var fit = typeof(WardrobeTitleInk).GetMethod("SetType", BindingFlags.Static | BindingFlags.NonPublic);
                Assert.NotNull(fit);
                fit.Invoke(null, new object[] { card, action });
                var button = (RectTransform)action.transform;
                Assert.Less(state.rectTransform.anchorMax.x, button.anchorMin.x);
                Assert.GreaterOrEqual(button.rect.height, 44);
                Assert.AreEqual("Owned · ready to equip", state.text);
                Assert.AreEqual("EQUIP  ·  TITLE", action.GetComponentInChildren<TMPro.TMP_Text>().text);
                Assert.IsTrue(action.GetComponentInChildren<MythicTextScale>().FitBox);
                Assert.IsTrue(state.GetComponent<MythicTextScale>().FitBox);
                Assert.IsTrue(action.interactable);
            }
            finally { UnityEngine.Object.DestroyImmediate(card.gameObject); }
        }

        [Test]
        public void EmblemsArePassiveAndProduceBoundedGeometry()
        {
            var parent = new GameObject("title test", typeof(RectTransform));
            var rect = parent.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(320, 150);
            var add = typeof(WardrobeTitleInk).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic);
            var populate = typeof(WardrobeTitleInk).GetMethod("OnPopulateMesh", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(VertexHelper) }, null);
            try
            {
                Assert.NotNull(add);
                Assert.NotNull(populate);
                Assert.IsFalse((bool)add.Invoke(null, new object[] { rect, "title-unlisted" }));
                foreach (string title in Titles)
                {
                    Assert.IsTrue((bool)add.Invoke(null, new object[] { rect, title }));
                    var art = parent.transform.GetChild(parent.transform.childCount - 1).GetComponent<WardrobeTitleInk>();
                    Assert.NotNull(art);
                    Assert.IsFalse(art.raycastTarget, title);
                    using (var vh = new VertexHelper())
                    {
                        populate.Invoke(art, new object[] { vh });
                        Assert.That(vh.currentVertCount, Is.InRange(40, 1800), title);
                        var vertex = new UIVertex();
                        for (int i = 0; i < vh.currentVertCount; i++)
                        {
                            vh.PopulateUIVertex(ref vertex, i);
                            Assert.IsFalse(float.IsNaN(vertex.position.x) || float.IsNaN(vertex.position.y), title);
                        }
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(parent); }
        }
    }
}
