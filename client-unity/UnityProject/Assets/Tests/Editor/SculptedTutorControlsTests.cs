// The practice view keeps all input on the original controls.
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Roguehalla.Client;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedTutorControlsTests
    {
        [Test]
        public void ConsoleDecorationDoesNotAddInputTargetsOrReplaceControls()
        {
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            var host = new GameObject("Training view");
            try
            {
                var view = host.AddComponent<TrainingConsoleView>();
                view.Initialize(canvas.transform);
                var root = view.Root;
                Assert.That(root, Is.Not.Null);
                var buttons = root.GetComponentsInChildren<Button>(true);
                Assert.That(buttons.Length, Is.EqualTo(14));
                foreach (var button in buttons)
                {
                    Assert.That(button.targetGraphic, Is.Not.Null, button.name);
                    Assert.That(button.GetComponent<TrainingConsolePointerRelease>(), Is.Not.Null, button.name);
                    Assert.That(button.GetComponentInChildren<TrainingInkGraphic>(true), Is.Not.Null, button.name);
                }
                var art = root.GetComponentsInChildren<TrainingInkGraphic>(true);
                Assert.That(art.Length, Is.EqualTo(21));
                foreach (var graphic in art)
                {
                    Assert.That(graphic.raycastTarget, Is.False, graphic.name);
                    Assert.NotNull(graphic.GetComponent<CanvasRenderer>());
                    if (graphic.name == "PracticeSeal") continue;
                    Assert.That(graphic.GetComponent<LayoutElement>().ignoreLayout, Is.True, graphic.name);
                    Assert.That(graphic.GetComponent<Selectable>(), Is.Null, graphic.name);
                }
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
