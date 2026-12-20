using System.Reflection;
using NUnit.Framework;
using Roguehalla.Client;
using UnityEngine;
using UnityEngine.UI;

public sealed class SculptedPipsOracleTests
{
    [Test]
    public void FiveBrushMarksCanShareTheOriginalTextWithoutTakingOverInput()
    {
        var field = typeof(MatchHud).GetField("_readoutPipInk", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field, "the readout strip still uses bare punctuation as marks");
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public;
        var mode = typeof(Bootstrap).GetProperty("UseSculpture", flags);
        bool saved = (bool)mode.GetValue(null);
        var host = new GameObject("Text", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
        try
        {
            mode.SetValue(null, true);
            var text = host.GetComponent<TMPro.TMP_Text>();
            text.text = "Pathfinder 2/5  ##...";
            var ink = field.FieldType.GetMethod("Attach", flags).Invoke(null, new object[] { text });
            Assert.NotNull(ink);
            var marks = System.Array.Find(host.GetComponentsInChildren<Graphic>(true),
                g => g.GetType().Name == "ReadoutPipGraphic");
            Assert.NotNull(marks);
            Assert.IsFalse(marks.raycastTarget);
            Assert.AreEqual("Pathfinder 2/5  ##...", text.text);
        }
        finally
        {
            mode.SetValue(null, saved);
            Object.DestroyImmediate(host);
        }
    }
}
