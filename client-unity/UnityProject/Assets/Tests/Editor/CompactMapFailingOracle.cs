using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Runs on Draft01 or the candidate. Draft01 fails the compact size and visible guide expectations.</summary>
    public sealed class CompactMapFailingOracle
    {
        [Test]
        public void PaintedMinimapLeavesRoomAtCompactWindowSizes()
        {
            var sculpture = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(sculpture, Is.Not.Null);
            bool saved = (bool)sculpture.GetValue(null);
            try
            {
                sculpture.SetValue(null, true);
                foreach (var window in new[] { new Vector2(640, 400), new Vector2(960, 600) })
                {
                    var v = HudLayout.Viewport(window.x, window.y);
                    float pixels = HudLayout.MinimapSize(v.UiWidth, v.UiHeight) * v.Scale;
                    Assert.That(pixels, Is.EqualTo(window.x == 640 ? 120f : 160f).Within(1f), window.ToString());
                }
            }
            finally { sculpture.SetValue(null, saved); }
        }

        [Test]
        public void CompactTabMapShowsTheExistingNextStepSymbolInItsKey()
        {
            var sculpture = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(sculpture, Is.Not.Null);
            bool saved = (bool)sculpture.GetValue(null);
            var root = new GameObject("compact key oracle", typeof(RectTransform), typeof(Canvas));
            try
            {
                sculpture.SetValue(null, true);
                var stageObject = new GameObject("stage", typeof(RectTransform), typeof(HudStage));
                stageObject.transform.SetParent(root.transform, false);
                var stage = stageObject.GetComponent<HudStage>();
                stage.Apply(640, 400, 1f);
                var host = new GameObject("controller");
                host.transform.SetParent(root.transform, false);
                var controller = host.AddComponent<TacticalMapController>();
                controller.Initialize(null, stage.transform, null, stage.transform);
                controller.ApplyViewport(stage.Viewport, 1f);
                var key = stage.transform.Find("TacticalMap/TacticalInformation/ContactsPage/CompactMapKeyScroll");
                Assert.That(key, Is.Not.Null, "A compact key must be available without opening a different screen.");
                Assert.That(key.gameObject.activeSelf, Is.True);
                var next = key.Find("Viewport/Content/Legend0");
                Assert.That(next, Is.Not.Null);
                Assert.That(next.Find("Text").GetComponent<TMP_Text>().text, Is.EqualTo("Next step"));
                Assert.That(next.Find("QuestPin"), Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(root);
                sculpture.SetValue(null, saved);
            }
        }
    }
}
