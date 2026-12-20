using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    /// <summary>Paint and identity invariants on the existing controls and delivered player state.</summary>
    public sealed class SculptedVitalsTests
    {
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        GameObject _owner, _canvas;
        MatchHud _hud;
        PropertyInfo _mode;
        bool _prior;

        object Read(string name) => typeof(MatchHud).GetField(name, Instance).GetValue(_hud);
        object Send(string name, params object[] args)
            => typeof(MatchHud).GetMethod(name, Instance).Invoke(_hud, args);

        [SetUp]
        public void Start()
        {
            _mode = typeof(Bootstrap).GetProperty("UseSculpture", Static);
            _prior = (bool)_mode.GetValue(null);
            _mode.SetValue(null, true);
            _canvas = new GameObject("Vitals tests", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            _owner = new GameObject("HUD owner");
            _hud = _owner.AddComponent<MatchHud>();
            typeof(MatchHud).GetField("_root", Instance).SetValue(_hud, _canvas.GetComponent<RectTransform>());
            Send("CreateCombatHud");
        }

        [TearDown]
        public void Finish()
        {
            _mode.SetValue(null, _prior);
            Object.DestroyImmediate(_owner);
            Object.DestroyImmediate(_canvas);
        }

        [Test]
        public void FirstUseIsCompactAndEachSavedChoiceWins()
        {
            var fold = typeof(MatchHud).GetMethod("InitialFold", Static);
            foreach (bool sculpted in new[] { true, false })
            foreach (bool hasPreference in new[] { true, false })
            foreach (bool remembered in new[] { true, false })
                Assert.AreEqual(hasPreference ? remembered : sculpted,
                    fold.Invoke(null, new object[] { sculpted, hasPreference, remembered }));
            Send("ApplyFolds", true, true);
            Assert.True(_hud.ChampionFolded && _hud.GainsFolded);
            Send("ApplyFolds", false, true);
            Assert.False(_hud.GainsFolded);
            Assert.True(_hud.ChampionFolded);
        }

        [Test]
        public void BoostAndTrophyKeysResolveByMeaningRatherThanIntegerOrder()
        {
            var cell = (RectTransform[])Read("_buildCells");
            Sprite Icon(int i) => cell[i].Find("StatIcon").GetComponent<Image>().sprite;
            var boost = new[] { BoostId.Ad, BoostId.Ap, BoostId.Armor, BoostId.Shield, BoostId.MaxHp,
                BoostId.AttackSpeed, BoostId.MoveSpeed, BoostId.Lifesteal };
            int[] slot = { 0, 1, 6, 7, 5, 3, 8, 4 };
            for (int i = 0; i < boost.Length; i++)
                Assert.AreSame(Icon(slot[i]), PaperHallArt.Boost(boost[i]), boost[i].ToString());
            var trophy = new[] { TrophyStatKey.Ad, TrophyStatKey.Ap, TrophyStatKey.Damage, TrophyStatKey.AttackSpeed,
                TrophyStatKey.Leech, TrophyStatKey.Health, TrophyStatKey.Armor, TrophyStatKey.Mr, TrophyStatKey.Speed };
            for (int i = 0; i < trophy.Length; i++)
                Assert.AreSame(Icon(i), PaperHallArt.Trophy(trophy[i]), trophy[i].ToString());
            Assert.Null(PaperHallArt.Boost((BoostId)255));
            Assert.Null(PaperHallArt.Trophy((TrophyStatKey)255));
            _mode.SetValue(null, false);
            Assert.AreSame(PaperHallArt.Get("G.icon.stat.shield", true), PaperHallArt.Boost(BoostId.Shield));
        }

        [Test]
        public void ChampionHeadsAndCrestsUseFivePaintedIdentitiesWithoutRaycasts()
        {
            var heads = new HashSet<Sprite>();
            var crests = new HashSet<Sprite>();
            for (int i = 0; i < 5; i++)
            {
                Send("WriteChampionEmblem", i, UiTheme.Current);
                var crest = (Image)Read("_championIcon");
                var portrait = (Image)Read("_inkPortrait");
                Assert.That(portrait.enabled && !portrait.raycastTarget && !crest.raycastTarget);
                Assert.That(AssetDatabase.GetAssetPath(portrait.sprite.texture), Does.EndWith("HubInk/Champions.png"));
                Assert.AreEqual("Hub ink / " + i, portrait.sprite.name);
                Assert.True(heads.Add(portrait.sprite));
                Assert.True(crests.Add(crest.sprite));
            }
            Send("WriteChampionEmblem", 255, UiTheme.Current);
            Assert.IsFalse(((Image)Read("_inkPortrait")).enabled);
        }

        [TestCase(0f, 0f)]
        [TestCase(1f, 0f)]
        [TestCase(17f, 9f)]
        [TestCase(34f, 47f)]
        [TestCase(80f, 65f)]
        [TestCase(100f, 230f)]
        public void InkKeepsExactNativeAnchorsAndDeliveredText(float hp, float barrier)
        {
            var me = new SelfView { Id = 7, Hp = hp, MaxHp = 100, Barrier = barrier, Status = ActorStatus.Alive };
            Send("RefreshLegacyHud", me, 50d);
            Send("SetPlateMode", true);
            var native = (OwnerVitalFills)Send("OwnerVitals");
            native.Deliver(me, true);
            var red = (RectTransform)Read("_healthBarFill");
            var jade = (RectTransform)Read("_barrierBarFill");
            var ink = red.GetComponent<Image>().sprite;
            string key = hp <= 18 ? "Last" : hp <= 35 ? "Hurt" : "Health";
            Assert.AreEqual("Ink HUD / " + key, ink.name);
            Assert.That(((TMP_Text)Read("_hpValue")).text, Does.StartWith(hp.ToString("0") + "/100"));
            OwnerVitalBars.Percent(me, out float h, out float b);
            Assert.AreEqual(h / 100f, red.anchorMax.x, .00001f);
            Assert.AreEqual(red.anchorMax.x, jade.anchorMin.x, .00001f);
            Assert.AreEqual((h + b) / 100f, jade.anchorMax.x, .00001f);
            var trunk = (Image)Read("_hpTrough");
            Assert.Greater(trunk.rectTransform.sizeDelta.x, 240);
            Assert.IsFalse(trunk.raycastTarget);
        }
    }
}
