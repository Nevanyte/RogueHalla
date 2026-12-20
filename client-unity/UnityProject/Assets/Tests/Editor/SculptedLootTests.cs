using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Native chest and turn-in controls with the live painting enabled, disabled and missing.</summary>
    public sealed class SculptedLootTests
    {
        const BindingFlags Instance = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
        const BindingFlags Static = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public;
        readonly PropertyInfo _mode = typeof(Bootstrap).GetProperty("UseSculpture", Static);
        bool _previous;
        GameObject _go;
        ShowcaseSettings _settings;
        MatchHud _hud;
        T Read<T>(string key) => (T)typeof(MatchHud).GetField(key, Instance).GetValue(_hud);
        void Invoke(string method, params object[] args) => typeof(MatchHud).GetMethod(method, Instance).Invoke(_hud, args);

        [SetUp]
        public void Create()
        {
            _previous = (bool)_mode.GetValue(null);
            _mode.SetValue(null, true);
            _go = new GameObject("Delivered loot", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _settings = _go.AddComponent<ShowcaseSettings>();
            _hud = _go.AddComponent<MatchHud>();
            typeof(MatchHud).GetField("_root", Instance).SetValue(_hud, _go.transform);
            typeof(MatchHud).GetField("_showcaseSettings", Instance).SetValue(_hud, _settings);
            typeof(ShowcaseSettings).GetField("_textScale", Instance).SetValue(_settings, 1f);
            _settings.Changed += () => Invoke("ApplyTextScale");
        }

        void Build()
        {
            Invoke("CreateCombatHud");
            Invoke("CreateChestPanel");
            Invoke("InitializeQuestRewardHud");
            Read<RectTransform>("_stage").gameObject.SetActive(true);
            Read<RectTransform>("_rewards").gameObject.SetActive(true);
            Read<HudStage>("_stageScaler").Apply(960, 600, 1f);
        }

        [TearDown]
        public void Finish()
        {
            Object.DestroyImmediate(_go);
            _mode.SetValue(null, _previous);
        }

        [Test]
        public void EveryBoostAndTrophyMatchesTheGainsColourAndIdentity()
        {
            Build();
            var icon = Read<Image[]>("_offerPaint")[0];
            void Check(Sprite shape, Color hue)
            {
                Assert.IsTrue(icon.enabled);
                Assert.IsFalse(icon.raycastTarget);
                Assert.AreSame(shape, icon.sprite);
                Assert.AreEqual(hue, icon.color);
                Assert.AreEqual("Assets/Resources/InkHud/Stats.png", AssetDatabase.GetAssetPath(icon.sprite.texture));
            }
            foreach (BoostId boost in Enum.GetValues(typeof(BoostId)))
            {
                Invoke("FillChestCard", 0, new RewardOptionView { Boost = boost }, true);
                Check(PaperHallArt.Boost(boost), UiTheme.Current.StatColor((int)boost));
            }
            var palette = new[] { 0, 1, -1, 4, 5, 2, 3, 6, 7 };
            foreach (TrophyStatKey key in Enum.GetValues(typeof(TrophyStatKey)))
            {
                Invoke("FillChestCard", 0, new RewardOptionView { KillKey = key, KillGain = .063 }, true);
                int tone = palette[(int)key];
                Check(PaperHallArt.Trophy(key), tone < 0 ? UiTheme.Current.Danger : UiTheme.Current.StatColor(tone));
            }
        }

        [Test]
        public void EachCardKeepsItsCatalogDescriptionAndItsShortcutFollowsEligibility()
        {
            Build();
            var key = Read<RectTransform[]>("_optKeys")[0];
            for (int i = 0; i < CardDisplayCatalog.Count; ++i)
            {
                var option = new RewardOptionView { Card = (CardId)i };
                Invoke("FillChestCard", 0, option, true);
                Assert.AreEqual(CardDisplayCatalog.Get(i).Description, Read<TMP_Text[]>("_optText")[0].text);
                Assert.AreEqual(ChestOptionText.Describe(option).Tags, Read<TMP_Text[]>("_optTags")[0].text);
                Assert.IsTrue(key.gameObject.activeSelf);
                Assert.IsFalse(key.GetComponent<Image>().raycastTarget);
            }
            Invoke("FillChestCard", 0, new RewardOptionView { Card = (CardId)37 }, false);
            Assert.IsFalse(key.gameObject.activeSelf);
            Assert.AreEqual("Unavailable", Read<TMP_Text[]>("_optState")[0].text);
            Invoke("FillChestCard", 0, new RewardOptionView { Boost = BoostId.MaxHp, Taken = true }, false);
            Assert.IsFalse(key.gameObject.activeSelf);
            Assert.Less(Read<Image[]>("_offerPaint")[0].color.a, .5f);
        }

        [Test]
        public void LargeTextCanStillFitTheLongestDescriptionWhenSettingsChange()
        {
            Build();
            var panel = Read<RectTransform>("_rewards");
            var label = Read<TMP_Text[]>("_optText")[0];
            Invoke("FillChestCard", 0, new RewardOptionView { Card = (CardId)37 }, true);
            typeof(ShowcaseSettings).GetField("_textScale", Instance).SetValue(_settings, 1.5f);
            typeof(ShowcaseSettings).GetMethod("RaiseAudioChanged", Instance).Invoke(_settings, null);
            Assert.IsTrue(label.enableAutoSizing);
            Assert.AreEqual(15f, label.fontSizeMax);
            Assert.LessOrEqual(label.fontSizeMin, 8.5f);
            Assert.IsTrue(label.transform.IsChildOf(panel));
            Assert.GreaterOrEqual(label.rectTransform.anchorMax.y - label.rectTransform.anchorMin.y, .47f);
        }

        [Test]
        public void ButtonsKeepNativeHitAreasAndFocusControls()
        {
            Build();
            var buttons = Read<Button[]>("_options");
            for (int i = 0; i < 3; ++i)
            {
                var area = (RectTransform)buttons[i].transform;
                Assert.IsTrue(buttons[i].targetGraphic.raycastTarget);
                Assert.AreEqual(.045f, area.anchorMin.x, .0001f);
                Assert.AreEqual(.955f, area.anchorMax.x, .0001f);
                Assert.AreEqual(.885f - i * .24f, area.anchorMax.y, .0001f);
                Assert.AreEqual(.228f, area.anchorMax.y - area.anchorMin.y, .0001f);
            }
            foreach (bool selected in new[] { true, false })
            {
                typeof(MatchHud).GetField("_chestFocus", Instance).SetValue(_hud, selected);
                Invoke("RefreshChestHint", selected);
                Assert.AreEqual(selected, Read<Image>("_chestFocusRing").gameObject.activeSelf);
                Assert.AreEqual(selected, Read<Button>("_chestNext").gameObject.activeSelf);
                StringAssert.Contains(selected ? "Esc" : "Press C", Read<TMP_Text>("_chestHint").text);
            }
        }

        [Test]
        public void RebindingNearbyActionsDoesNotStackPaintOrAddRaycasts()
        {
            Build();
            var handle = new QuestHandle(71);
            var state = new QuestsState { Available = true, View = new WireQuestView
            {
                Rows = new[] { new WireQuestRow { Handle = handle, Name = "Stay A While", State = QuestRowState.Open } },
                Actions = new[] { new WireQuestAction { Quest = handle, Action = 3, Label = "Take the parcel" } }
            } };
            var view = (QuestView)Activator.CreateInstance(typeof(QuestView), Instance, null, new object[] { state }, null);
            for (int i = 0; i < 3; ++i) Invoke("BindQuestRewardActions", null, 32u, view);
            var nearby = Read<List<Button>>("_nearbyQuestButtons");
            Assert.AreEqual(1, nearby.Count);
            var choices = new List<Button>(Read<Button[]>("_questChoiceButtons")) { nearby[0], Read<Button>("_questActionLauncher") };
            foreach (var button in choices)
            {
                int paints = 0;
                foreach (Transform child in button.transform)
                    if (child.name == "Loot ink edge") { ++paints; Assert.IsFalse(child.GetComponent<Image>().raycastTarget); }
                Assert.AreEqual(1, paints, button.name);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void MissingSealOrClassicUsesOriginalLabels(bool missing)
        {
            var art = typeof(MatchHud).Assembly.GetType("Roguehalla.Client.LootInkArt");
            var tried = art.GetField("_tried", Static);
            var seal = art.GetField("_seal", Static);
            var old = tried.GetValue(null);
            var stamp = seal.GetValue(null);
            try
            {
                _mode.SetValue(null, missing);
                if (missing) { tried.SetValue(null, true); seal.SetValue(null, null); }
                Build();
                Assert.IsNull(Read<RectTransform>("_rewards").Find("Loot seal"));
                Invoke("FillChestCard", 0, new RewardOptionView { Boost = BoostId.Ad }, true);
                Assert.AreEqual("Press 1 or click to take", Read<TMP_Text[]>("_optState")[0].text);
            }
            finally { seal.SetValue(null, stamp); tried.SetValue(null, old); }
        }
    }
}
