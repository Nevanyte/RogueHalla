#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Client;
using UnityEngine;
using UnityEngine.UI;

public sealed class SculptedCountersTests
{
    static bool Sculpted => (bool)typeof(Bootstrap).GetProperty("UseSculpture",
        BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);

    [Test]
    public void CompactGuidePreservesSelectionsAndUsesNoPixelWheelInSculpture()
    {
        var host = new GameObject("Map counter test", typeof(RectTransform));
        WeaponCounterGuide guide = null;
        try
        {
            string selected = null;
            guide = new WeaponCounterGuide(host.transform, "fists", id => selected = id, compactInk: true);
            guide.SetLayout(Vector2.zero, Vector2.one, Vector2.zero, Vector2.one);
            Assert.That(guide.WheelRoot.GetComponentsInChildren<Button>(true).Length, Is.EqualTo(5));
            Assert.That(guide.Texture == null, Is.EqualTo(Sculpted));
            guide.Select("axe");
            Assert.That(selected, Is.EqualTo("axe"));
            Assert.That(guide.ActiveWeapon, Is.EqualTo("axe"));
            guide.SetWeapon("bow");
            Assert.That(selected, Is.EqualTo("axe"), "display updates do not send selection");
            Assert.That(guide.ActiveWeapon, Is.EqualTo("bow"));
            foreach (var g in guide.WheelRoot.GetComponentsInChildren<Graphic>(true))
                if (g.GetType().Name == "CounterGuideInk") Assert.That(g.raycastTarget, Is.False);
        }
        finally { if (guide != null) guide.Destroy(); Object.DestroyImmediate(host); }
    }

    [Test]
    public void ExistingDefaultAndHubRoutesRemainAvailable()
    {
        var host = new GameObject("Counter paths", typeof(RectTransform));
        WeaponCounterGuide classic = null, hub = null;
        try
        {
            classic = new WeaponCounterGuide(host.transform, "sword");
            hub = new WeaponCounterGuide(host.transform, "shield", paintedGuide: true);
            Assert.That(classic.Texture, Is.Not.Null);
            Assert.That(hub.Texture == null, Is.EqualTo(Sculpted));
            Assert.That(WeaponCounterGuide.Edges.Count, Is.EqualTo(10));
        }
        finally
        {
            if (classic != null) classic.Destroy();
            if (hub != null) hub.Destroy();
            Object.DestroyImmediate(host);
        }
    }
    [Test]
    public void MapDiagramStaysInsideTheRailWhenThePanelChangesWidth()
    {
        const BindingFlags bits = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        var mode = typeof(Bootstrap).GetProperty("UseSculpture", bits);
        bool saved = (bool)mode.GetValue(null);
        var host = new GameObject("Tactical square", typeof(RectTransform));
        WeaponCounterGuide wheel = null;
        try
        {
            mode.SetValue(null, true);
            var rect = (RectTransform)host.transform;
            wheel = new WeaponCounterGuide(rect, "axe", compactInk: true);
            wheel.SetLayout(Vector2.zero, Vector2.one, Vector2.zero, Vector2.one);
            var corners = new Vector3[4];
            foreach (float side in new[] { 230f, 150f, 80f, 250f, 180f })
            {
                rect.sizeDelta = new Vector2(side, side + 15);
                Canvas.ForceUpdateCanvases();
                foreach (var node in wheel.WheelRoot.GetComponentsInChildren<Button>(true))
                {
                    var hit = (RectTransform)node.transform;
                    hit.sizeDelta = new Vector2(68f, 26f);
                    hit.GetWorldCorners(corners);
                    foreach (var point in corners) Assert.True(rect.rect.Contains(rect.InverseTransformPoint(point)), node.name);
                    Assert.Greater((corners[3] - corners[0]).magnitude, side * .25f);
                }
            }
        }
        finally
        {
            mode.SetValue(null, saved);
            wheel?.Destroy();
            Object.DestroyImmediate(host);
        }
    }
}
#endif
