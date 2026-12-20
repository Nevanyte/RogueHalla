using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Ink behind the fitted minimap must remain a passive, separate layer.</summary>
    public sealed class SculptedMapfitOracleTests
    {
        [Test]
        public void MiniatureLeavesItsCanvasToTheMapAndFramesOnlyTheUnusedMargins()
        {
            var use = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.NonPublic | BindingFlags.Static);
            var saved = use.GetValue(null);
            var ui = new GameObject("Tactical frame", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            var match = new GameObject("Disconnected test client");
            var owner = new GameObject("Tactical map");
            try
            {
                use.SetValue(null, true);
                var client = match.AddComponent<MatchClient>();
                client.enabled = false;
                client.Url = "ws://localhost/map-fit";
                client.Profile = "fixture";
                var map = owner.AddComponent<TacticalMapController>();
                map.Initialize(client, ui.transform);
                var mini = ui.transform.Find("Minimap");
                var ink = mini.Find("Minimap paper margins");
                Assert.IsNotNull(ink, "Give rectangular maps a painted surround in the unused part of the frame.");
                var layer = ink.GetComponent<Graphic>();
                Assert.IsNotNull(layer);
                Assert.IsFalse(layer.raycastTarget);
                var terrain = mini.Find("TerrainFrame");
                Assert.Less(ink.GetSiblingIndex(), terrain.GetSiblingIndex());
                Assert.IsTrue(terrain.GetComponent<RawImage>().raycastTarget);
            }
            finally
            {
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(ui);
                Object.DestroyImmediate(match);
                use.SetValue(null, saved);
            }
        }
    }
}
