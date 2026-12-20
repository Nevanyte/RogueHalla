using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    /// <summary>Read the live HUD, reused notice and guide controls through their public display paths.</summary>
    public sealed class SculptedBrushworkTests
    {
        const BindingFlags Inside = BindingFlags.NonPublic | BindingFlags.Instance;
        static PropertyInfo Mode => typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
        GameObject _screen;
        bool _prior;

        [SetUp]
        public void Open()
        {
            _prior = (bool)Mode.GetValue(null);
            Mode.SetValue(null, true);
            _screen = new GameObject("Reading room", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _screen.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [TearDown]
        public void Close()
        {
            Object.DestroyImmediate(_screen);
            Mode.SetValue(null, _prior);
        }

        [Test]
        public void OnlyAnObservedIceWallGetsTheNewMarkAsContentAndWishesChange()
        {
            var hud = _screen.AddComponent<MatchHud>();
            var type = typeof(MatchHud);
            type.GetField("_root", Inside).SetValue(hud, (RectTransform)_screen.transform);
            type.GetMethod("CreateCombatHud", Inside).Invoke(hud, null);
            type.GetMethod("InitializeQuestRewardHud", Inside).Invoke(hud, null);
            var tile = (AbilityTile)type.GetField("_wishAbilityTile", Inside).GetValue(hud);
            var refresh = type.GetMethod("RefreshWishTile", Inside);
            Sprite Paint(int? term, AbilityId ability = AbilityId.Freeze)
            {
                hud.HudContent = !term.HasValue ? null : new WireHudContent
                {
                    Terms = new[] { new WireHudTerm { Code = (byte)HudTerm.FrostWish, Value = term.Value } }
                };
                var wish = new WishView { Ability = ability, ReadyAt = 1500, RechargeMs = 1000, MaxCharges = 2 };
                refresh.Invoke(hud, new object[] { wish, 1000d, UiTheme.Current });
                Assert.That(tile.Root.Find("Seconds/InkClock").GetComponent<CanvasRenderer>(), Is.Not.Null);
                Assert.That(tile.Root.Find("Key/InkShortcut").GetComponent<CanvasRenderer>(), Is.Not.Null);
                Assert.That(tile.Icon.raycastTarget, Is.False);
                Assert.That(tile.Icon.color.a, Is.EqualTo(.3f).Within(.001f));
                Assert.That(tile.Sweep.fillAmount, Is.EqualTo(.5f).Within(.002f));
                Assert.That(tile.SecondsLabel.text, Is.EqualTo("1"));
                return tile.Icon.sprite;
            }
            var ice = Paint(null);
            var wall = Paint(1);
            Assert.That(wall, Is.Not.SameAs(ice));
            Assert.That(wall.name, Is.EqualTo("Frost Wall"));
            Assert.That(wall.texture.width, Is.EqualTo(64));
            Assert.That(Paint(0), Is.SameAs(ice));
            Assert.That(Paint(2), Is.SameAs(ice));
            foreach (var id in new[] { AbilityId.Blaze, AbilityId.Trial, AbilityId.Swarm, AbilityId.LastStand })
                Assert.That(Paint(1, id), Is.SameAs(Paint(0, id)));
            Assert.That(Paint(1), Is.SameAs(wall));
        }

        [Test]
        public void NoticeInkReusesTheSamePassiveSlotAcrossAllFourTones()
        {
            var lane = new ToastLane((RectTransform)_screen.transform, "Alerts", true, 3);
            var data = new ToastLaneModel(3);
            var nib = lane.Root.Find("Toast0/Tone/InkNoticeNib").GetComponent<Graphic>();
            Assert.That(nib.GetComponent<CanvasRenderer>(), Is.Not.Null);
            Assert.That(nib.raycastTarget, Is.False);
            var shapes = new HashSet<string>();
            for (int i = 0; i < 4; i++)
            {
                data.Clear();
                data.Push("Message", (NoticeTone)i);
                data.Tick(.17f, true, true);
                lane.Present(data, 1280, 70, 0);
                Assert.That(nib.isActiveAndEnabled, Is.True);
                Assert.That(nib.color, Is.EqualTo(nib.transform.parent.GetComponent<Image>().color));
                shapes.Add(nib.GetType().GetField("_shape", Inside).GetValue(nib).ToString());
            }
            Assert.That(shapes, Has.Count.EqualTo(4));
            lane.SetVisible(false);
            Assert.That(nib.isActiveAndEnabled, Is.False);
        }

        [TestCase(640, 400, 1.5f)]
        [TestCase(960, 600, 1f)]
        [TestCase(1280, 800, 1.5f)]
        public void TheWholeMatchupFitsAtEntryEvenWithLargeText(int width, int height, float scale)
        {
            _screen.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var stage = (RectTransform)_screen.transform;
            float unit = HudLayout.CanvasScalerFactor(width, height);
            stage.sizeDelta = new Vector2(width, height) / unit;
            var menu = new GameObject("Menu", typeof(RectTransform)).GetComponent<RectTransform>();
            menu.SetParent(stage, false);
            menu.anchorMin = Vector2.zero; menu.anchorMax = Vector2.one;
            menu.offsetMin = menu.offsetMax = Vector2.zero;
            var launch = _screen.AddComponent<LaunchScreenView>();
            launch.Build(menu);
            launch.StageScaler.Apply(width, height, unit);
            var guide = _screen.AddComponent<HubGuideView>();
            guide.Initialize(stage, _ => { });
            guide.ApplyViewport(launch.StageScaler.Viewport);
            guide.ShowTab(HubGuideView.GuideTab.Counters);
            guide.ApplyViewport(launch.StageScaler.Viewport);
            guide.RefreshScale(scale);
            Canvas.ForceUpdateCanvases();
            var clip = (RectTransform)guide.Content.parent;
            var art = guide.Content.Find("WeaponCounterWheel/SquareWheelArt");
            var corners = new Vector3[4];
            foreach (var id in WeaponCounterGuide.RingOrder)
            {
                var node = (RectTransform)art.Find("Weapon_" + id);
                Assert.That(node.rect.width, Is.EqualTo(84).Within(.01f));
                Assert.That(node.rect.height, Is.EqualTo(64).Within(.01f));
                node.GetWorldCorners(corners);
                foreach (var corner in corners)
                    Assert.That(clip.rect.Contains(clip.InverseTransformPoint(corner)), Is.True, id);
            }
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        public void OnlyThePaintedGuideHasInkAndAllFiveButtonsStaySelectable(bool sculpted, bool guide)
        {
            Mode.SetValue(null, sculpted);
            string picked = null;
            var wheel = new WeaponCounterGuide(_screen.transform, "sword", id => picked = id, guide);
            try
            {
                var surface = _screen.transform.Find("WeaponCounterWheel/SquareWheelArt");
                var links = surface.GetComponent<Graphic>();
                Assert.That(links.GetType().Name, Is.EqualTo(sculpted && guide ? "CounterGuideInk" : "RawImage"));
                Assert.That(links.GetComponent<CanvasRenderer>(), Is.Not.Null);
                Assert.That(links.raycastTarget, Is.False);
                foreach (string key in WeaponCounterGuide.RingOrder)
                {
                    var node = surface.Find("Weapon_" + key).GetComponent<Button>();
                    node.onClick.Invoke();
                    Assert.That(picked, Is.EqualTo(key));
                }
            }
            finally { wheel.Destroy(); }
        }
    }
}
