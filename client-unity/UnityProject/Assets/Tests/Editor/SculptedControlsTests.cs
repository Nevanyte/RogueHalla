using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Native hit targets, labels and delivered action states under the sculpted and classic clients.</summary>
    public sealed class SculptedControlsTests
    {
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const string Page = "Assets/Resources/CombatControls/Atlas.png";
        readonly PropertyInfo _mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
        bool _previous;
        GameObject _screen;
        MatchHud _hud;
        object Field(string key) => typeof(MatchHud).GetField(key, Instance).GetValue(_hud);
        void Send(string key, params object[] args) => typeof(MatchHud).GetMethod(key, Instance).Invoke(_hud, args);
        AbilityTile Wish => (AbilityTile)Field("_wishAbilityTile");

        [SetUp]
        public void Start()
        {
            _previous = (bool)_mode.GetValue(null);
            _mode.SetValue(null, true);
            _screen = new GameObject("Controls", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _screen.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        }

        void Show()
        {
            _hud = _screen.AddComponent<MatchHud>();
            typeof(MatchHud).GetField("_root", Instance).SetValue(_hud, _screen.GetComponent<RectTransform>());
            Send("CreateCombatHud");
            Send("InitializeQuestRewardHud");
            foreach (var key in new[] { "_stage", "_hud", "_weaponBar", "_vitalsPanel", "_championHud" })
                ((RectTransform)Field(key)).gameObject.SetActive(true);
        }

        [TearDown]
        public void Finish()
        {
            Object.DestroyImmediate(_screen);
            _mode.SetValue(null, _previous);
        }

        [Test]
        public void FiveWishesKeepTheirOwnArtAndSpendOnlyTheDeliveredTimers()
        {
            Show();
            var views = new HashSet<Rect>();
            foreach (var id in new[] { AbilityId.Blaze, AbilityId.Trial, AbilityId.Swarm, AbilityId.Freeze, AbilityId.LastStand })
            {
                var face = new WishView { Ability = id, ReadyAt = 1500, RechargeMs = 1000,
                    Cast = new WishCastView { Ability = id, StartedAt = 900, LandsAt = 1300 }, Charges = 0, MaxCharges = 2 };
                Send("RefreshWishTile", face, 1000d, UiTheme.Current);
                Assert.AreEqual(Page, AssetDatabase.GetAssetPath(Wish.Icon.sprite.texture));
                Assert.IsTrue(views.Add(Wish.Icon.sprite.rect));
                Assert.IsFalse(Wish.Icon.raycastTarget);
                Assert.AreEqual(.3f, Wish.Icon.color.a, .001f);
                Assert.AreEqual(.5f, Wish.Sweep.fillAmount, .002f);
                Assert.AreEqual(.25f, Wish.CastBar.fillAmount, .002f);
                Assert.AreEqual("0", Wish.BadgeLabel.text);
                Assert.AreEqual("1", Wish.SecondsLabel.text);
                var art = Wish.Icon.sprite;
                face.ReadyAt = 999; face.Cast = null; face.Charges = 1;
                Send("RefreshWishTile", face, 1000d, UiTheme.Current);
                Assert.AreSame(art, Wish.Icon.sprite);
                Assert.AreEqual(Color.white, Wish.Icon.color);
                Assert.IsFalse(Wish.Sweep.enabled);
                Assert.IsFalse(Wish.CastBar.enabled);
                Assert.AreEqual("1", Wish.BadgeLabel.text);
            }
            Send("ClearWishTile");
            Assert.IsFalse(Wish.Button.interactable);
            Assert.IsFalse(Wish.Root.Find("Charges/PaintedBacking").GetComponent<Image>().enabled);
            Assert.AreEqual("CombatControls / icon.Wish", Wish.Icon.sprite.name);
        }

        [Test]
        public void PaintedWeaponSlotsLeaveButtonGraphicsAndEmptyStateInPlace()
        {
            Show();
            var slots = (Button[])Field("_slots");
            var icons = (Image[])Field("_weaponIcons");
            var original = slots[0].targetGraphic;
            var seen = new HashSet<Rect>();
            foreach (var weapon in new[] { WeaponId.Sword, WeaponId.Bow, WeaponId.Wand, WeaponId.Shield, WeaponId.Axe, WeaponId.Fists })
            {
                var view = new CollectionsView();
                typeof(CollectionsView).GetProperty("Inventory").SetValue(view, new InventoryView { Slot0 = weapon, ActiveSlot = 0 });
                Send("RefreshBuildIcons", view);
                Assert.IsTrue(icons[0].enabled);
                Assert.IsFalse(icons[1].enabled);
                Assert.AreSame(original, slots[0].targetGraphic);
                Assert.AreEqual(Page, AssetDatabase.GetAssetPath(icons[0].sprite.texture));
                Assert.IsTrue(seen.Add(icons[0].sprite.rect));
                Assert.AreEqual("CombatControls / plate.selected", slots[0].transform.Find("CombatControlPaint").GetComponent<Image>().sprite.name);
            }
            Send("RefreshBuildIcons", new CollectionsView());
            Assert.IsFalse(icons[0].enabled);
            foreach (var image in ((RectTransform)Field("_weaponBar")).GetComponentsInChildren<Image>(true))
            {
                if (!image.sprite || image.sprite.texture != Wish.Sweep.sprite.texture) continue;
                Assert.IsFalse(image.raycastTarget, image.name);
            }
        }

        [TestCase("Blaze Step")]
        [TestCase("Lantern Ward")]
        [TestCase("Last Stand")]
        public void TwoLineNamesLeaveRoomForTheChargeAtLargeTextScale(string title)
        {
            var tile = new AbilityTile(_screen.transform, "Quest", HudRegions.AbilityElement(4), 34, "Shift", _screen.transform);
            tile.Show(new AbilityFace(AbilityPhase.Ready, 0, 0, 3, -1f), title, "");
            Canvas.ForceUpdateCanvases();
            foreach (var scale in tile.Root.GetComponentsInChildren<MythicTextScale>()) scale.Apply(1.5f);
            foreach (var label in new[] { tile.NameLabel, tile.KeyLabel, tile.BadgeLabel })
            {
                label.ForceMeshUpdate();
                Assert.IsFalse(label.isTextOverflowing, label.text);
                Assert.IsFalse(label.raycastTarget);
            }
            Assert.AreEqual(2, tile.NameLabel.textInfo.lineCount);
            Assert.AreEqual(title, tile.NameLabel.text);
            Assert.AreEqual("Shift", tile.KeyLabel.text);
            Assert.AreEqual("3", tile.BadgeLabel.text);
        }

        [Test]
        public void OnlyTheActivePointerReleasesButtonFeedback()
        {
            Show();
            var swap = (Button)Field("_swapChip");
            var image = swap.transform.Find("CombatControlPaint").GetComponent<Image>();
            var input = new PointerEventData(null) { pointerId = 5, button = PointerEventData.InputButton.Left };
            var fixedColour = image.color;
            var plate = swap.GetComponent("CombatControlPlate");
            ((IPointerDownHandler)plate).OnPointerDown(input);
            Assert.AreNotEqual(fixedColour, image.color);
            input.pointerId++;
            ((IPointerUpHandler)plate).OnPointerUp(input);
            Assert.AreNotEqual(fixedColour, image.color);
            input.pointerId--;
            ((IPointerUpHandler)plate).OnPointerUp(input);
            ((IPointerExitHandler)plate).OnPointerExit(input);
            Assert.AreEqual(fixedColour, image.color);
        }

        [Test]
        public void OpenedGainsDismissTheHintAndTheNextKeyboardFocusRestoresIt()
        {
            Show();
            const string key = UiDisplayPreferences.GainsFoldedKey;
            bool had = PlayerPrefs.HasKey(key);
            int old = PlayerPrefs.GetInt(key);
            try
            {
                Send("ApplyBuildSummary", new WireBuildSummary());
                Send("SetPlateMode", true);
                Send("ApplyFolds", true, true);
                var hint = (HudIconHint)Field("_gainsHint");
                hint.OnSelect(null);
                Assert.IsTrue(hint.IsVisible);
                hint.GetComponent<Button>().onClick.Invoke();
                Assert.IsFalse(hint.IsVisible);
                Assert.IsFalse(_hud.GainsFolded);
                hint.OnDeselect(null);
                hint.OnSelect(null);
                Assert.IsTrue(hint.IsVisible);
            }
            finally
            {
                if (had) PlayerPrefs.SetInt(key, old);
                else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void ClassicTilesUseTheExistingPlateAndDoNotLoadPaintedChildren()
        {
            _mode.SetValue(null, false);
            Show();
            Assert.IsNull(Wish.Root.Find("CombatControlPaint"));
            Assert.IsNull(Wish.Root.Find("Charges/PaintedBacking"));
            Assert.AreNotEqual(Page, AssetDatabase.GetAssetPath(Wish.Sweep.sprite.texture));
        }
    }
}
