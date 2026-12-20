using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedRegisterTests
    {
        [TestCase(640, 400, true)]
        [TestCase(800, 600, true)]
        [TestCase(960, 600, true)]
        [TestCase(1280, 800, true)]
        [TestCase(1536, 864, true)]
        [TestCase(1920, 1080, true)]
        [TestCase(1280, 800, false)]
        public void LoadingAndResettingDoNotDriftAndTheCoinStaysPassive(int w, int h, bool sculpture)
        {
            var flag = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            var previous = flag.GetValue(null);
            GameObject canvas = null, owner = null;
            try
            {
                flag.SetValue(null, sculpture);
                canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var menu = (RectTransform)new GameObject("Menu", typeof(RectTransform)).transform;
                menu.SetParent(canvas.transform, false);
                menu.anchorMin = Vector2.zero; menu.anchorMax = Vector2.one;
                menu.offsetMin = menu.offsetMax = Vector2.zero;
                owner = new GameObject("Launch");
                var view = owner.AddComponent<LaunchScreenView>();
                view.Build(menu);
                view.StageScaler.Apply(w, h, HudLayout.CanvasScalerFactor(w, h));
                var profile = (RectTransform)view.Profile.transform;
                var credits = (RectTransform)view.Credits.transform;
                var load = (RectTransform)view.Load.transform;
                var coin = menu.GetComponentInChildren<VictoryCoin>(true);
                var card = (RectTransform)view.Panel.Find("RecordCard");
                var profileBase = profile.anchoredPosition;
                var creditBase = credits.anchoredPosition;
                var loadBase = load.anchoredPosition;
                var panelBase = view.Panel.sizeDelta;
                var panelScale = view.Panel.localScale;
                view.SetRecordEmpty("Choose a callsign");
                if (!sculpture)
                {
                    Assert.That(coin, Is.Null);
                    view.SetRecord("20", "Runs 3");
                    view.RefreshRecordFit(1.5f);
                    Assert.That(view.Panel.sizeDelta, Is.EqualTo(panelBase));
                    Assert.That(profile.anchoredPosition, Is.EqualTo(profileBase));
                    return;
                }
                Assert.That(coin, Is.Not.Null);
                Assert.That(coin.gameObject.activeSelf, Is.False);
                Assert.That(coin.GetComponent<CanvasRenderer>(), Is.Not.Null);
                Assert.That(coin.raycastTarget, Is.False);
                int invoked = 0;
                view.ProfileRequested = () => invoked++;
                foreach (float scale in new[] { 1f, 1.5f, 1.15f, .85f, 1.5f })
                {
                    MythicUi.ApplyTextScale(view.Stage, scale);
                    view.RefreshRecordFit(scale);
                    const string detail = "Lifetime 123,456,789\nRuns 28888 · Wins 4210 · Kills 173099";
                    view.SetRecord("123,456,789", detail);
                    var delta = new Vector2(0, scale > 1.15f ? 50f : 28f);
                    Assert.That(card.sizeDelta.y, Is.EqualTo(56f + delta.y));
                    Assert.That(coin.gameObject.activeSelf, Is.True);
                    Assert.That(coin.raycastTarget, Is.False);
                    view.RefreshRecordFit(scale);
                    view.SetRecord("12,345", detail);
                    Assert.That(profile.anchoredPosition, Is.EqualTo(profileBase - delta));
                    Assert.That(credits.anchoredPosition, Is.EqualTo(creditBase - delta));
                    Assert.That(load.anchoredPosition, Is.EqualTo(loadBase));
                    Assert.That(view.Panel.sizeDelta, Is.EqualTo(panelBase + delta));
                    view.Profile.onClick.Invoke();
                    view.SetRecordEmpty("Choose a callsign");
                    Assert.That(coin.gameObject.activeSelf, Is.False);
                    Assert.That(card.sizeDelta.y, Is.EqualTo(56f));
                    Assert.That(view.Panel.sizeDelta, Is.EqualTo(panelBase));
                    Assert.That(view.Panel.localScale, Is.EqualTo(panelScale));
                    Assert.That(profile.anchoredPosition, Is.EqualTo(profileBase));
                    Assert.That(credits.anchoredPosition, Is.EqualTo(creditBase));
                }
                Assert.That(invoked, Is.EqualTo(5));
            }
            finally
            {
                if (owner != null) Object.DestroyImmediate(owner);
                if (canvas != null) Object.DestroyImmediate(canvas);
                flag.SetValue(null, previous);
            }
        }
    }
}
