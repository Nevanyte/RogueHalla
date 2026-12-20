using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    /// <summary>Compact painted map chrome, without changes to the public projection or map input plane.</summary>
    public sealed class CompactMapReadabilityEditModeTests
    {
        [TestCase(800f, 500f, 1f, 150f)]
        [TestCase(1200f, 750f, 1f, 200f)]
        [TestCase(1280f, 800f, 1f, 270f)]
        [TestCase(800f, 500f, 1.25f, 188f)]
        public void PaintedMinimapUsesCompactSizeAndHonoursUserScale(float w, float h, float scale, float side)
        {
            Assert.That(HudLayout.SculptedMinimapSize(w, h, scale), Is.EqualTo(side).Within(1f));
        }

        [TestCase(204f, 1f)]
        [TestCase(234f, 1f)]
        [TestCase(150f, 1.5f)]
        [TestCase(280f, 1f)]
        [TestCase(280f, 1.5f)]
        public void LegendCellsStayInsideTheirScrollContentWithoutOverprinting(float width, float scale)
        {
            var first = CompactMapKeyLayout.Cell(0, width, scale);
            Assert.That(first.Y, Is.EqualTo(0f), "Next step must be visible at the top");
            float height = CompactMapKeyLayout.Height(width, scale);
            for (int i = 0; i < CompactMapKeyLayout.Count; i++)
            {
                var cell = CompactMapKeyLayout.Cell(i, width, scale);
                Assert.That(cell.W, Is.GreaterThan(0f));
                Assert.That(cell.H, Is.GreaterThanOrEqualTo(26f));
                Assert.That(cell.Within(width, height), Is.True, "cell " + i);
                for (int j = 0; j < i; j++)
                    Assert.That(cell.Overlaps(CompactMapKeyLayout.Cell(j, width, scale)), Is.False, i + " / " + j);
            }
        }

        [TestCase(640, 400, 120f)]
        [TestCase(960, 600, 160f)]
        public void RealControllerShowsNextStepAndRetainsPublicMapPlane(int w, int h, float miniPixels)
        {
            var sculpture = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(sculpture, Is.Not.Null);
            bool saved = (bool)sculpture.GetValue(null);
            var root = new GameObject("compact map oracle", typeof(RectTransform), typeof(Canvas));
            try
            {
                sculpture.SetValue(null, true);
                var stageObject = new GameObject("stage", typeof(RectTransform), typeof(HudStage));
                stageObject.transform.SetParent(root.transform, false);
                var stage = stageObject.GetComponent<HudStage>();
                stage.Apply(w, h, 1f);
                var host = new GameObject("map controller");
                host.transform.SetParent(root.transform, false);
                var controller = host.AddComponent<TacticalMapController>();
                controller.Initialize(null, stage.transform, null, stage.transform);
                controller.ApplyViewport(stage.Viewport, 1f);
                Assert.That(controller.MinimapRoot.sizeDelta.x * stage.Viewport.Scale, Is.EqualTo(miniPixels).Within(1f));
                var panel = stage.transform.Find("TacticalMap");
                var scroll = panel.Find("TacticalInformation/ContactsPage/CompactMapKeyScroll");
                Assert.That(scroll, Is.Not.Null);
                Assert.That(scroll.gameObject.activeSelf, Is.True);
                var label = scroll.Find("Viewport/Content/Legend0/Text").GetComponent<TMP_Text>();
                Assert.That(label.text, Is.EqualTo("Next step"));
                Assert.That(scroll.Find("Viewport/Content/Legend0/QuestPin"), Is.Not.Null);
                Assert.That(scroll.GetComponent<ScrollRect>().content, Is.Not.Null);

                var layout = MapScreenLayout.Compute(stage.Viewport.UiWidth, stage.Viewport.UiHeight, MapScreenMode.Tab);
                var plane = (RectTransform)panel.Find("MapFrame/PublicMap");
                Assert.That(plane.sizeDelta.x, Is.EqualTo(layout.Map.W).Within(.01f));
                Assert.That(plane.sizeDelta.y, Is.EqualTo(layout.Map.H).Within(.01f));

                // A grown window restores the full-size key and original contact hierarchy.
                stage.Apply(1280, 800, 1f);
                controller.ApplyViewport(stage.Viewport, 1f);
                Assert.That(scroll.gameObject.activeSelf, Is.False);
                Assert.That(panel.Find("TacticalInformation/ContactsPage/DeliveredContacts").gameObject.activeSelf, Is.True);
                stage.Apply(w, h, 1f);
                controller.ApplyViewport(stage.Viewport, 1f);
                Assert.That(scroll.gameObject.activeSelf, Is.True, "shrinking restores the compact guide");
            }
            finally
            {
                Object.DestroyImmediate(root);
                sculpture.SetValue(null, saved);
            }
        }
    }
}
