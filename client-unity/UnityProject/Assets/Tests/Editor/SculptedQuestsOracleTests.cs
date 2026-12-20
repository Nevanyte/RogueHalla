using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Ui;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedQuestsOracleTests
    {
        [Test]
        public void FourQuestSurfacesHavePassiveBrushEdgesAndTheOfferHasAVermilionSeal()
        {
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            var prior = mode.GetValue(null);
            var host = new GameObject("Quests", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            try
            {
                mode.SetValue(null, true);
                var canvas = (RectTransform)host.transform;
                canvas.sizeDelta = new Vector2(1280, 800);
                var offer = new QuestOfferCard(canvas, new QuestAcceptLatch(), () => { }, () => { });
                var tracker = new QuestTrackerView(canvas);
                var journal = host.AddComponent<QuestJournalView>();
                journal.Initialize(canvas);
                var hunt = host.AddComponent<SentencedHuntPanel>();
                hunt.Initialize(canvas);
                foreach (var panel in new[] { offer.Root, tracker.Root, journal.Root, hunt.Root })
                {
                    Assert.IsNotNull(panel);
                    var edge = panel.Find("__QuestEdge");
                    Assert.IsNotNull(edge, panel.name + " needs a quest brush edge");
                    var art = edge.GetComponent<Image>();
                    Assert.IsFalse(art.raycastTarget);
                    Assert.That(AssetDatabase.GetAssetPath(art.sprite.texture), Is.EqualTo("Assets/Resources/QuestInk/Edges.png"));
                }
                var seal = offer.Root.GetComponentsInChildren<Image>(true).Single(x => x.name == "__AcceptSeal");
                Assert.IsFalse(seal.raycastTarget);
                Assert.IsNotNull(seal.GetComponentInParent<Button>(true));
                Assert.That(AssetDatabase.GetAssetPath(seal.sprite.texture), Is.EqualTo("Assets/Resources/QuestInk/Seal.png"));
            }
            finally
            {
                Object.DestroyImmediate(host);
                mode.SetValue(null, prior);
            }
        }
    }
}
