using System.Reflection;
using NUnit.Framework;
using Roguehalla.Client;
using UnityEngine;
using UnityEngine.UI;

public sealed class SculptedCompactOracleTests
{
    const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    [Test]
    public void SmallTacticalMapKeepsFiveReadableButtonTargets()
    {
        var canvas = new GameObject("Compact map", typeof(RectTransform), typeof(Canvas));
        var stage = new GameObject("HUD", typeof(RectTransform));
        var controllerRoot = new GameObject("Offline");
        controllerRoot.SetActive(false);
        var controller = controllerRoot.AddComponent<TacticalMapController>();
        var art = typeof(Bootstrap).GetProperty("UseSculpture", All);
        bool was = (bool)art.GetValue(null);
        try
        {
            art.SetValue(null, true);
            stage.transform.SetParent(canvas.transform, false);
            stage.AddComponent<HudStage>().Apply(750, 444, 1);
            var client = controllerRoot.AddComponent<MatchClient>();
            controller.Initialize(client, canvas.transform, null, stage.transform);
            controller.SetOpen(true);
            typeof(TacticalMapController).GetMethod("ApplyLayout", All).Invoke(controller, new object[] { true });
            Canvas.ForceUpdateCanvases();
            var guide = (WeaponCounterGuide)typeof(TacticalMapController).GetField("_counterGuide", All).GetValue(controller);
            var nodes = guide.WheelRoot.GetComponentsInChildren<Button>(true);
            Assert.AreEqual(5, nodes.Length);
            foreach (var node in nodes)
            {
                var rect = (RectTransform)node.transform;
                Vector2 scale = rect.lossyScale;
                Assert.GreaterOrEqual(rect.rect.height * scale.y, 23f, node.name);
                Assert.GreaterOrEqual(rect.rect.width * scale.x, 100f, node.name);
            }
        }
        finally
        {
            art.SetValue(null, was);
            Object.DestroyImmediate(controllerRoot);
            Object.DestroyImmediate(canvas);
        }
    }
}
