using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedFramingOracleTests
    {
        [Test]
        public void MapBrushEdgesLeaveTheTacticalSurfacesInControl()
        {
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            var prior = mode.GetValue(null);
            var host = new GameObject("Map", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            var controller = new GameObject("Controls");
            try
            {
                mode.SetValue(null, true);
                var root = (RectTransform)host.transform;
                root.sizeDelta = new Vector2(1280, 800);
                var map = controller.AddComponent<TacticalMapController>();
                map.Initialize(controller.AddComponent<MatchClient>(), root);
                var frame = root.Find("TacticalMap/MapFrame");
                Assert.IsNotNull(frame);
                foreach (var surface in new[] { map.MinimapRoot, frame })
                {
                    var edge = surface.Find("Map ink chrome");
                    Assert.IsNotNull(edge, surface.name + " needs its brush edge");
                    Assert.IsFalse(edge.GetComponent<Graphic>().raycastTarget);
                    Assert.IsNotNull(surface.GetComponentInChildren<TacticalMapSurface>(true));
                }
            }
            finally
            {
                Object.DestroyImmediate(controller);
                Object.DestroyImmediate(host);
                mode.SetValue(null, prior);
            }
        }
    }
}
