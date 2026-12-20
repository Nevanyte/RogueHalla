using System.Reflection;
using NUnit.Framework;
using Roguehalla.Client;
using UnityEngine;
using UnityEngine.UI;

public sealed class SculptedCountersOracleTests
{
    [Test]
    public void TacticalWheelHasANoninteractiveInkLayerAndFiveButtons()
    {
        var host = new GameObject("Tactical wheel", typeof(RectTransform));
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public;
        var mode = typeof(Bootstrap).GetProperty("UseSculpture", flags);
        bool saved = (bool)mode.GetValue(null);
        WeaponCounterGuide wheel = null;
        try
        {
            mode.SetValue(null, true);
            var ctor = typeof(WeaponCounterGuide).GetConstructor(new[] { typeof(Transform), typeof(string),
                typeof(System.Action<string>), typeof(bool), typeof(bool) });
            Assert.NotNull(ctor, "the tactical guide has no compact painted variant");
            wheel = (WeaponCounterGuide)ctor.Invoke(new object[] { host.transform, "wand", null, false, true });
            Assert.IsNull(wheel.Texture);
            Assert.AreEqual(5, wheel.WheelRoot.GetComponentsInChildren<Button>(true).Length);
            var layer = System.Array.Find(wheel.WheelRoot.GetComponentsInChildren<Graphic>(true),
                g => g.GetType().Name == "CounterGuideInk");
            Assert.NotNull(layer);
            Assert.IsFalse(layer.raycastTarget);
        }
        finally
        {
            if (wheel != null) wheel.Destroy();
            mode.SetValue(null, saved);
            Object.DestroyImmediate(host);
        }
    }
}
