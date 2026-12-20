using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    /// <summary>Draw the architecture in depth. The public lobby mark must not swallow a click.</summary>
    public sealed class SculptedLanternsOracleTests
    {
        [Test] public void TheWalkableRoomIncludesThePaintedColonnadeAndPracticeFitting()
        {
            var root = new GameObject("Lantern test", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            try
            {
                var view = root.AddComponent<HubAtriumView>();
                view.Initialize(root.transform, _ => { });
                view.ApplyArea(12, 12, 1220, 788);
                view.SetVisible(true);
                var chamber = view.Room.GetComponentInChildren<RawImage>().GetComponent("HallStage");
                var studio = (GameObject)chamber.GetType().GetField("_root",
                    BindingFlags.NonPublic | BindingFlags.Instance).GetValue(chamber);
                var roof = studio.transform.Find("Lantern arcade");
                var gate = studio.transform.Find("Practice lintel");
                Assert.NotNull(roof, "The approach needs a modeled roof and enamel");
                Assert.NotNull(gate, "Training ornament must obey the same visibility as the door");
                foreach (var part in new[] { roof, gate })
                {
                    Assert.NotNull(part.GetComponent<MeshFilter>().sharedMesh);
                    Assert.AreEqual("RogueHalla/Guild Hall/Lacquer", part.GetComponent<MeshRenderer>().sharedMaterial.shader.name);
                    Assert.IsNull(part.GetComponent<Collider>());
                }
                Assert.AreEqual(13, view.Room.GetComponentsInChildren<Button>(true).Length);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test] public void ThePlayerActivityStrokeIsSeparateFromThePublicTextAndHasNoInput()
        {
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            var previous = mode.GetValue(null);
            var root = new GameObject("Notice strip", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            try
            {
                mode.SetValue(null, true);
                var board = root.AddComponent<HubLobbyActivityView>();
                board.Initialize(root.transform, null);
                board.SetHub(true, true);
                var stroke = root.transform.Find("HubLobbyActivityPanel/__HubPaint/OpeningStroke");
                Assert.NotNull(stroke, "A separate short sweep introduces public presence");
                Assert.IsFalse(stroke.GetComponent<Image>().raycastTarget);
                Assert.IsNull(stroke.GetComponent<Selectable>());
                Assert.IsTrue(board.IsVisible);
            }
            finally { Object.DestroyImmediate(root); mode.SetValue(null, previous); }
        }
    }
}
