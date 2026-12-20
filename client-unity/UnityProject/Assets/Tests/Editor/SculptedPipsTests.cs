using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Client;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SculptedPipsTests
{
    [TestCase(false)]
    [TestCase(true)]
    public void TheCounterClearsItsWashAndClassicKeepsTheOriginalText(bool painted)
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        var mode = typeof(Bootstrap).GetProperty("UseSculpture", flags);
        bool before = (bool)mode.GetValue(null);
        var canvas = new GameObject("Counter", typeof(RectTransform), typeof(Canvas));
        try
        {
            mode.SetValue(null, painted);
            var go = new GameObject("Viewer marks", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(canvas.transform, false);
            var t = go.GetComponent<TMP_Text>();
            t.font = UiTheme.Current.Font(UiFontRole.Body);
            t.fontSize = 13f;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.rectTransform.sizeDelta = new Vector2(190, 75);
            const string row = "Pathfinder 2/5  ##...";
            t.text = row;
            var type = typeof(MatchHud).Assembly.GetType("Roguehalla.Client.ReadoutPipInk");
            var ink = type.GetMethod("Attach", flags).Invoke(null, new object[] { t });
            Assert.AreEqual(painted, ink != null);
            Assert.AreEqual(row, t.text);
            if (!painted)
            {
                Assert.AreEqual(1, canvas.transform.childCount);
                return;
            }

            const BindingFlags per = BindingFlags.Instance | BindingFlags.NonPublic;
            void Call(string name, params object[] args) => type.GetMethod(name, per).Invoke(ink, args);
            Call("Begin");
            for (int i = row.Length - 5; i < row.Length; ++i) Call("Mark", i, row[i] == '#');
            Call("Commit");
            t.ForceMeshUpdate(true);
            Call("LateUpdate");
            var visible = (IList)type.GetField("visible", per).GetValue(ink);
            Assert.AreEqual(5, visible.Count);
            var paper = (Image)type.GetField("wash", per).GetValue(ink);
            Assert.IsTrue(paper.enabled);
            Assert.IsFalse(paper.raycastTarget);
            Assert.That(paper.rectTransform.rect.width, Is.InRange(40f, 200f));
            Assert.That(paper.rectTransform.rect.height, Is.InRange(8f, 42f));
            Assert.Less(paper.transform.GetSiblingIndex(), t.transform.GetSiblingIndex());
            Assert.AreEqual(row, t.text);
            go.SetActive(false);
            Assert.IsFalse(paper.enabled);
            go.SetActive(true);
            Call("Begin");
            t.text = "";
            Call("Commit");
            Call("LateUpdate");
            Assert.IsFalse(paper.enabled);
            Assert.IsEmpty(visible);
        }
        finally
        {
            mode.SetValue(null, before);
            Object.DestroyImmediate(canvas);
        }
    }
}
