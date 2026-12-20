using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    /// <summary>The walkable hub must have real scene depth and keep its input controls.</summary>
    public sealed class SculptedAtriumOracleTests
    {
        [Test]
        public void WalkableHallHasDepthBeneathTheStations()
        {
            var root = new GameObject("Walkable room", typeof(RectTransform), typeof(Canvas));
            try
            {
                var view = root.AddComponent<HubAtriumView>();
                view.Initialize(root.transform, _ => { });
                view.ApplyArea(0, 0, 1100, 720);
                view.SetVisible(true);
                view.SetFaction(3);
                var station = view.Room.Find("Station_Arena");
                Assert.That(station, Is.Not.Null);
                var image = view.Room.GetComponentInChildren<RawImage>();
                Assert.That(image, Is.Not.Null, "Only a flat painting is present in the walkable hub");
                Assert.IsFalse(image.raycastTarget);
                Assert.AreSame(view.Room, image.transform.parent);
                Assert.Less(image.transform.GetSiblingIndex(), station.GetSiblingIndex());
                var room = image.texture as RenderTexture;
                Assert.That(room, Is.Not.Null);
                Assert.GreaterOrEqual(room.depth, 16);
                Assert.That((float)room.width / room.height, Is.EqualTo(896f / 576f).Within(.01f));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
