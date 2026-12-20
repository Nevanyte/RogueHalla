using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedReadoutsOracleTests
    {
        [Test]
        public void AllEventPillsHaveAPassivePaintedRimOnTheThreeDimensionalClient()
        {
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            var prior = mode.GetValue(null);
            var canvas = new GameObject("Stage", typeof(RectTransform), typeof(Canvas));
            try
            {
                mode.SetValue(null, true);
                var lane = new ToastLane((RectTransform)canvas.transform, "Event", true, 3);
                Assert.AreEqual(4, lane.Root.childCount);
                foreach (Transform pill in lane.Root)
                {
                    var rim = pill.Find("__UrgencyRim");
                    Assert.IsNotNull(rim, pill.name + " needs a brush edge");
                    var paint = rim.GetComponent<Image>();
                    Assert.IsNotNull(paint.sprite);
                    Assert.IsFalse(paint.raycastTarget);
                    Assert.IsFalse(pill.GetComponent<CanvasGroup>().blocksRaycasts);
                }
            }
            finally
            {
                Object.DestroyImmediate(canvas);
                mode.SetValue(null, prior);
            }
        }
    }
}
