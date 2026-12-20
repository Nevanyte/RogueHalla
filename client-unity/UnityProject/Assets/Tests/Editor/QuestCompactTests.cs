using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class QuestCompactTests
    {
        [Test]
        public void TheJournalHasRoomToReadAtFourHundredPixelsAndRestoresItsLargeScreenBounds()
        {
            var method = typeof(QuestJournalView).Assembly.GetType("Roguehalla.Client.QuestInkType")
                .GetMethod("FitViewport", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, "The short window still uses a scaled-down desktop journal.");
            var parent = new GameObject("Canvas", typeof(RectTransform)).GetComponent<RectTransform>();
            try
            {
                parent.sizeDelta = new Vector2(1280, 800);
                var card = MythicUi.Rect(parent, "QuestJournal", new Vector2(.12f, .12f), new Vector2(.88f, .915f));
                void Fit(float width, float height) => method.Invoke(null, new object[] { card, width, height });
                Fit(640, 400);
                Assert.That(card.localScale.x, Is.InRange(1.3f, 1.55f));
                Assert.AreEqual(card.localScale.x, card.localScale.y);
                var corners = new Vector3[4];
                card.GetWorldCorners(corners);
                Assert.That(corners[0].x, Is.InRange(-632f, -560f));
                Assert.That(corners[0].y, Is.InRange(-396f, -342f));
                Assert.That(corners[2].x, Is.InRange(560f, 632f));
                Assert.That(corners[2].y, Is.InRange(342f, 396f));
                Fit(1440, 900);
                Assert.AreEqual(Vector3.one, card.localScale);
                Assert.AreEqual(new Vector2(.12f, .12f), card.anchorMin);
                Assert.AreEqual(new Vector2(.88f, .915f), card.anchorMax);
            }
            finally { Object.DestroyImmediate(parent.gameObject); }
        }
    }
}
