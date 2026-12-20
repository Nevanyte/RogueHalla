using System.Linq;
using System.Collections.Generic;
using Roguehalla.Net;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedHubTests
    {
        GameObject _host;
        RectTransform _root;
        PropertyInfo _mode;
        object _saved;
        LaunchScreenView _view;
        [SetUp]
        public void Prepare()
        {
            _mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            _saved = _mode.GetValue(null);
            _mode.SetValue(null, true);
            _host = new GameObject("Studio", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _root = (RectTransform)_host.transform;
            // A world-space canvas keeps the same measured rectangle in headless EditMode.
            float unit = HudLayout.CanvasScalerFactor(960, 600);
            _root.sizeDelta = new Vector2(960 / unit, 600 / unit);
        }

        [TearDown]
        public void Reset()
        {
            Object.DestroyImmediate(_host);
            _mode.SetValue(null, _saved);
        }

        void Open()
        {
            var menu = new GameObject("Menu", typeof(RectTransform)).GetComponent<RectTransform>();
            menu.SetParent(_root, false);
            menu.anchorMin = Vector2.zero; menu.anchorMax = Vector2.one;
            menu.offsetMin = menu.offsetMax = Vector2.zero;
            _view = _host.AddComponent<LaunchScreenView>();
            _view.Build(menu);
            _view.StageScaler.Apply(960, 600, HudLayout.CanvasScalerFactor(960, 600));
        }

        void CheckDecorations()
        {
            var marks = _host.GetComponentsInChildren<Image>(true).Where(m => m.name.StartsWith("__Hub") ||
                m.name == "WeaponPaint" || m.name == "__AchievementPaint").ToArray();
            Assert.IsNotEmpty(marks);
            foreach (var mark in marks)
            {
                Assert.IsFalse(mark.raycastTarget, mark.name);
                Assert.IsNull(mark.GetComponent<Selectable>(), mark.name);
            }
        }

        [Test]
        public void StampMovesAcrossTheFiveOriginalHouseButtonsWithoutAccumulating()
        {
            Open();
            int choice = -1, picks = 0;
            _view.FactionChosen = i => { choice = i; ++picks; };
            for (int i = 0; i < 10; i++)
            {
                int next = i % 5;
                _view.Houses[next].onClick.Invoke();
                Assert.AreEqual(i + 1, picks);
                Assert.AreEqual(next, choice);
                Assert.AreEqual(next, _view.Faction);
                Assert.IsTrue(_view.Houses[next].transform.Find("__HubSeal").gameObject.activeSelf);
                Assert.AreEqual(2, _view.Panel.GetComponentsInChildren<Image>().Count(m => m.name == "__HubSeal"));
            }
            Assert.AreEqual(6, _view.Panel.GetComponentsInChildren<Image>(true).Count(m => m.name == "__HubSeal"));
            CheckDecorations();
        }

        [Test]
        public void PlayTrainingAndCancelRetainTheirOriginalCallbacksAndDisabledStates()
        {
            Open();
            int starts = 0, training = 0, cancels = 0;
            _view.PlayRequested = () => starts++;
            _view.TrainingRequested = () => training++;
            _view.CancelRequested = () => cancels++;
            _view.SetPlay("START RUN", true, false);
            _view.Play.onClick.Invoke();
            _view.Training.onClick.Invoke();
            _view.SetPlay("JOINING…", true, true);
            Assert.IsFalse(_view.Play.IsInteractable());
            Assert.AreEqual("CANCEL", _view.TrainingLabel.text);
            _view.Training.onClick.Invoke();
            _view.SetPlay("START RUN", false, false, false);
            Assert.IsFalse(_view.Play.IsInteractable());
            Assert.IsFalse(_view.Training.gameObject.activeSelf);
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, new[] { starts, training, cancels });
        }

        HubGuideView Guide(HubGuideView.GuideTab tab)
        {
            Open();
            var guide = _host.AddComponent<HubGuideView>();
            guide.Initialize(_root, _view.SetFaction);
            guide.ApplyViewport(_view.StageScaler.Viewport);
            guide.ShowTab(tab);
            guide.RefreshScale(1.5f);
            Canvas.ForceUpdateCanvases();
            return guide;
        }

        [Test]
        public void GuidePortraitSelectsTheCorrectHouseAndKeepsItsDescriptionFirst()
        {
            var guide = Guide(HubGuideView.GuideTab.Champions);
            var buttons = guide.Content.Find("FactionChoices").GetComponentsInChildren<Button>();
            Assert.AreEqual(5, buttons.Length);
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].onClick.Invoke();
                Assert.AreEqual(i, _view.Faction);
                Assert.AreEqual(i, guide.SelectedFaction);
                Assert.AreEqual("Card_" + i, guide.Content.GetChild(2).name);
            }
            Assert.IsTrue(guide.HandleEscape());
            Assert.IsFalse(guide.HandleEscape());
        }

        [Test]
        public void EveryWeaponAndFistsKeepTheirOwnButtonAndDescriptionAtLargeText()
        {
            var guide = Guide(HubGuideView.GuideTab.Weapons);
            foreach (var id in new[] { "sword", "bow", "wand", "shield", "axe", "fists" })
            {
                var choice = guide.Content.Find("WeaponChoices/Weapon_" + id);
                Assert.IsNotNull(choice.Find("WeaponPaint"));
                choice.GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual(id, guide.SelectedWeapon);
                var card = (RectTransform)guide.Content.Find("WeaponCard_" + id);
                var title = (RectTransform)card.Find("Title");
                var body = (RectTransform)card.Find("Description");
                Assert.GreaterOrEqual(card.rect.height, title.rect.height + body.rect.height + 20, id);
                Assert.Greater(body.rect.height, 40f, id);
            }
            var scroll = guide.Content.GetComponentInParent<ScrollRect>();
            Assert.Less(scroll.verticalNormalizedPosition, .01f);
            CheckDecorations();
        }

        [Test]
        public void WheelHasFiveOriginalTargetsAndSpaceForEveryArrowTip()
        {
            var guide = Guide(HubGuideView.GuideTab.Counters);
            var art = (RectTransform)guide.Content.Find("WeaponCounterWheel/SquareWheelArt");
            Assert.AreEqual(5, art.GetComponentsInChildren<Button>().Length);
            Assert.IsNull(art.Find("Weapon_fists"));
            foreach (var edge in WeaponCounterGuide.Edges)
            {
                var a = (RectTransform)art.Find("Weapon_" + edge.Winner);
                var b = (RectTransform)art.Find("Weapon_" + edge.Loser);
                var tip = (a.anchorMin - b.anchorMin).normalized * (art.rect.width * 40f / 512f);
                Assert.IsFalse(b.rect.Contains(tip), edge.Winner + " to " + edge.Loser);
                b.GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual(edge.Loser, guide.SelectedWeapon);
            }
            CheckDecorations();
        }

        [Test]
        public void WardrobeAndShopReuseTheSameWashAcrossTabsWithoutAnAccount()
        {
            Open();
            var shop = _host.AddComponent<HubCosmeticsView>();
            shop.Initialize(_root, null);
            shop.ApplyViewport(_view.StageScaler.Viewport);
            foreach (var tab in new[] { HubCosmeticsTab.Shop, HubCosmeticsTab.Wardrobe, HubCosmeticsTab.Titles })
            {
                shop.Show(tab);
                shop.RefreshScale(1.5f);
                Assert.AreEqual(tab, shop.CurrentTab);
                Assert.AreEqual(1, shop.Root.GetComponentsInChildren<Image>().Count(m => m.name == "__HubPaint"));
                StringAssert.EndsWith(tab.ToString().ToLowerInvariant(),
                    shop.Root.Find("__HubPaint").GetComponent<Image>().sprite.name);
            }
            Assert.IsTrue(shop.HandleEscape());
            Assert.IsFalse(shop.IsVisible);
            CheckDecorations();
        }

        [Test]
        public void KnownAchievementsHaveArtAndRowsHaveHeightEvenWithAnUnknownServerRecord()
        {
            Open();
            var progress = _host.AddComponent<HubProgressView>();
            progress.Initialize(_root, null);
            progress.ApplyViewport(_view.StageScaler.Viewport);
            progress.Show(HubProgressTab.Achievements);
            progress.SetVisible(true);
            var profile = new AccountFullProfile("Cloud", 500, 1000, new Dictionary<string, long>(),
                new AccountFullStats(0, 0, 0, 0, 0),
                new AccountFullCosmetics(new string[0], new Dictionary<string, string>()),
                new Dictionary<string, long> { ["first_blood"] = 123, ["future_award"] = 456 },
                new AccountFullProgress(0, 0, 0, new Dictionary<string, long>(), new Dictionary<string, long>()));
            void Call(string name, object arg) =>
                typeof(HubProgressView).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(progress, new[] { arg });
            Call("RenderAchievements", profile);
            var content = (RectTransform)progress.Root.Find("HubProgressCard/ProgressScroll1/Viewport/Content");
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            var names = new HashSet<string>();
            foreach (RectTransform row in content)
            {
                if (!row.gameObject.activeSelf) continue;
                Assert.That(row.rect.height, Is.GreaterThanOrEqualTo(58), row.name);
                var text = row.Find("Value").GetComponent<TMPro.TMP_Text>();
                Assert.That(text.rectTransform.rect.height, Is.GreaterThan(15), row.name);
                var mark = row.Find("__AchievementPaint");
                if (text.text.Contains("future_award")) { Assert.IsNull(mark); continue; }
                Assert.IsNotNull(mark, text.text);
                Assert.IsTrue(names.Add(mark.GetComponent<Image>().sprite.name));
            }
            Assert.AreEqual(26, names.Count);
            Assert.AreEqual(names.Count + 1, content.childCount);
            Call("RenderUnavailable", "Offline");
            Assert.AreEqual(0, content.GetComponentsInChildren<Image>().Count(m => m.name == "__AchievementPaint"));
            CheckDecorations();
        }

        [Test]
        public void ShortWindowsKeepTheFinalActionRowsOnScreenAndRevertOnResize()
        {
            Open();
            foreach (var size in new[] { new Vector2(768, 480), new Vector2(800, 450), new Vector2(1280, 800) })
            {
                var view = HudLayout.Viewport(size.x, size.y);
                _view.StageScaler.Apply(size.x, size.y, HudLayout.CanvasScalerFactor(size.x, size.y));
                var corners = new Vector3[4];
                _view.Credits.GetComponent<RectTransform>().GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    var p = _view.Stage.InverseTransformPoint(corner);
                    Assert.IsTrue(_view.Stage.rect.Contains(new Vector2(p.x, p.y)));
                    Assert.That(_view.Stage.rect.yMax - p.y, Is.LessThan(view.UiHeight));
                }
            }
            Assert.AreEqual(Vector3.one, _view.Panel.localScale);
            Assert.AreEqual(Vector3.one, _view.HeroBlock.localScale);
        }

        [Test]
        public void ClassicLaunchAndGuideDoNotInstallNewPaintOrAButtonGrid()
        {
            _mode.SetValue(null, false);
            var guide = Guide(HubGuideView.GuideTab.Weapons);
            Assert.IsNull(_view.Panel.Find("__HubPaint"));
            Assert.IsNull(guide.FocusRoot.Find("__HubPaint"));
            Assert.IsNull(guide.Content.Find("WeaponChoices").GetComponent<GridLayoutGroup>());
            Assert.IsNotNull(guide.Content.Find("WeaponChoices").GetComponent<HorizontalLayoutGroup>());
        }
    }
}
