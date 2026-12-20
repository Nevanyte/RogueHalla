using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Delivered states on the native Wish tile and reward panel.</summary>
    public sealed class SculptedReceiptsTests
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
            _oldMotion = UiMotion.ReducedOverride;
            UiMotion.ReducedOverride = false;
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
            _hud.HudLocalMs = () => _time;
            Read<RectTransform>("_stage").gameObject.SetActive(true);
            Read<RectTransform>("_rewards").gameObject.SetActive(true);
            Read<HudStage>("_stageScaler").Apply(960, 600, 1f);
        }

        [TearDown]
        public void Finish()
        {
            Object.DestroyImmediate(_go);
            _mode.SetValue(null, _previous);
            UiMotion.ReducedOverride = _oldMotion;
        }

        bool? _oldMotion;
        double _time = 1000;
        Session _session;
        RewardChestView _chest;
        RewardOptionView[] _items;
        Image Ready => Read<Image>("_wishReadyInk");
        Image Deal(int row) => Read<Image[]>("_dealInk")[row];
        Image Seal(int row) => Read<Image[]>("_receiptInk")[row];
        Image Skip => Read<Image>("_skipInk");

        sealed class Offline : ITransport
        {
            public event Action Opened { add { } remove { } }
            public event Action<byte[]> Received { add { } remove { } }
            public event Action<string> Closed { add { } remove { } }
            public void Connect(string url) { }
            public void Close() { }
            public void Send(byte[] frame) { }
            public void Poll() { }
        }

        static void Assign(object obj, string property, object value) =>
            obj.GetType().GetProperty(property, Instance).SetValue(obj, value);

        void Offer()
        {
            Build();
            var result = new GameObject("Results", typeof(RectTransform));
            result.transform.SetParent(_go.transform, false);
            result.SetActive(false);
            typeof(MatchHud).GetField("_results", Instance).SetValue(_hud, result.transform);
            _session = new Session(new Offline(), new SessionOptions { Url = "ws://fixture/ws", Profile = "fixture", Now = () => 1000 });
            Assign(_session, "State", SessionState.InMatch);
            Assign(_session, "Latest", new ServerMsg.Snapshot { Tick = 20 });
            Assign(_session, "Welcome", new ServerMsg.Welcome { PlayerId = 19, TickRate = 20 });
            typeof(MatchHud).GetField("_session", Instance).SetValue(_hud, _session);
            _chest = new RewardChestView();
            Assign(_chest, "Handle", new RewardChestHandle(77));
            Assign(_chest, "CanChoose", true);
            Assign(_chest, "ExpiresAt", 16000d);
            _items = new[] {
                new RewardOptionView { Boost = BoostId.MaxHp },
                new RewardOptionView { Boost = BoostId.MoveSpeed },
                new RewardOptionView { Boost = BoostId.AttackSpeed }
            };
            Assign(_chest, "Options", _items);
            Assign(_session.Collections, "RewardChests", new[] { _chest });
            Invoke("RefreshRewards");
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void ReadyBrushBelongsToOneVisibleTile(int change)
        {
            Build();
            var w = new WishView { Ability = AbilityId.Blaze, ReadyAt = 2100, Charges = 1, MaxCharges = 2 };
            Invoke("RefreshWishTile", w, 2000d, UiTheme.Current);
            Assert.IsFalse(Ready.enabled);
            _time += 100;
            Invoke("RefreshWishTile", w, 2100d, UiTheme.Current);
            _time += 140;
            Invoke("TickWishTileMotion");
            Assert.IsTrue(Ready.enabled);
            Assert.IsNotNull(Ready.sprite);
            var tile = Read<RectTransform>("_wishTile");
            Assert.AreSame(tile, Ready.transform.parent);
            Assert.Less(Ready.rectTransform.anchorMax.x * tile.rect.width, tile.rect.width - 22);
            if (change == 0)
            {
                w.Ability = AbilityId.LastStand;
                Invoke("RefreshWishTile", w, 2240d, UiTheme.Current);
            }
            else if (change == 1)
            {
                w.Charges = 0;
                Invoke("RefreshWishTile", w, 2240d, UiTheme.Current);
            }
            else Invoke("ClearWishTile");
            Assert.IsFalse(Ready.enabled);
            Assert.AreEqual(change == 1, Read<Image>("_wishGlow").enabled);
        }

        [Test] public void ReducedMotionKeepsTheStampStillAndExpiresOnTime()
        {
            UiMotion.ReducedOverride = true;
            Offer();
            for (int i = 0; i < 3; i++) Assert.IsTrue(Deal(i).enabled);
            var w = new WishView { Ability = AbilityId.Blaze, ReadyAt = 2000, Charges = 1, MaxCharges = 2 };
            Invoke("RefreshWishTile", w, 1900d, UiTheme.Current);
            _time += 100;
            Invoke("RefreshWishTile", w, 2000d, UiTheme.Current);
            _time += 60;
            Invoke("TickWishTileMotion");
            var first = Ready.color;
            var paper = Deal(1).color;
            Assert.IsTrue(Ready.enabled);
            _time += 120;
            Invoke("TickWishTileMotion");
            Invoke("TickDealInk");
            Assert.AreEqual(first, Ready.color);
            Assert.AreEqual(paper, Deal(1).color);
            Assert.AreEqual(Vector3.one, Ready.transform.parent.localScale);
            Assert.IsFalse(Read<Image>("_wishGlow").enabled);
            _time += 980;
            Invoke("TickWishTileMotion");
            Invoke("TickDealInk");
            Assert.IsFalse(Ready.enabled);
            for (int i = 0; i < 3; i++) Assert.IsFalse(Deal(i).enabled);
        }

        [Test] public void DealStaggersOnceAndIgnoresClockAndOpponentChanges()
        {
            Offer();
            Assert.IsTrue(Deal(0).enabled);
            Assert.IsFalse(Deal(1).enabled);
            _time += 65;
            Invoke("TickDealInk");
            Assert.IsTrue(Deal(1).enabled);
            Assert.IsFalse(Deal(2).enabled);
            _items[1].Taken = true;
            _items[1].TakenBy = 48;
            Invoke("RefreshRewards");
            Assert.IsFalse(Deal(1).enabled);
            Assert.IsFalse(Seal(1).enabled);
            Assert.IsFalse(Skip.enabled);
            _time += 550;
            Assign(_chest, "ExpiresAt", 13000d);
            Invoke("RefreshRewards");
            for (int i = 0; i < 3; i++) Assert.IsFalse(Deal(i).enabled);
            Invoke("HideChestInk");
            Invoke("RefreshRewards");
            Assert.IsFalse(Deal(0).enabled);
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void SealFollowsTheActualClaimEvenWhenOnlyOwnershipChanges(int row)
        {
            Offer();
            Assign(_chest, "Picked", true);
            foreach (int index in new[] { 0, 1, 2 }) { _items[index].Taken = true; _items[index].TakenBy = 48; }
            _items[row].TakenBy = 19;
            Invoke("RefreshRewards");
            var names = Read<TMPro.TMP_Text[]>("_optNames");
            var buttons = Read<Button[]>("_options");
            for (int i = 0; i < 3; ++i)
            {
                Assert.AreEqual(row == i, Seal(i).enabled);
                Assert.IsFalse(Deal(i).enabled);
                Assert.IsFalse(buttons[i].interactable);
                Assert.IsTrue(buttons[i].targetGraphic.raycastTarget);
                Assert.IsFalse(Seal(i).raycastTarget);
            }
            Assert.LessOrEqual(names[row].rectTransform.anchorMax.x, Seal(row).rectTransform.anchorMin.x);
            int revised = (row + 1) % 3;
            _items[row].TakenBy = 48;
            _items[revised].TakenBy = 19;
            Invoke("RefreshRewards");
            Assert.IsFalse(Seal(row).enabled);
            Assert.IsTrue(Seal(revised).enabled);
            Assert.LessOrEqual(names[revised].rectTransform.anchorMax.x, Seal(revised).rectTransform.anchorMin.x);
            Assert.IsFalse(Skip.enabled);
        }

        [Test] public void SkipNeedsTheViewersPickedFlagAndIsClearedOnMissingOrNewChest()
        {
            Offer();
            _items[0].Taken = true;
            _items[0].TakenBy = 88;
            Invoke("RefreshRewards");
            Assert.IsFalse(Skip.enabled);
            Assign(_chest, "Picked", true);
            Invoke("RefreshRewards");
            Assert.IsTrue(Skip.enabled);
            Assert.IsFalse(Seal(0).enabled);
            Assert.IsFalse(Read<Button>("_skip").interactable);
            Assign(_session, "Welcome", null);
            Invoke("RefreshRewards");
            Assert.IsFalse(Skip.enabled);
            Assign(_session, "Welcome", new ServerMsg.Welcome { PlayerId = 19, TickRate = 20 });
            Assign(_chest, "Handle", new RewardChestHandle(78));
            Assign(_chest, "Picked", false);
            _items[0].Taken = false;
            _items[0].TakenBy = null;
            Invoke("RefreshRewards");
            Assert.IsFalse(Skip.enabled);
            Assert.IsTrue(Deal(0).enabled);
            Assign(_session.Collections, "RewardChests", Array.Empty<RewardChestView>());
            Invoke("RefreshRewards");
            Assert.IsFalse(Deal(0).enabled);
            Assert.IsFalse(Read<RectTransform>("_rewards").gameObject.activeSelf);
        }

        [Test] public void RebindAndClockResetReleaseAllPaper()
        {
            Offer();
            Assert.IsTrue(Deal(0).enabled);
            Invoke("ResetActionClock");
            Assert.IsFalse(Deal(0).enabled);
            Invoke("RefreshRewards");
            Assert.IsTrue(Deal(0).enabled);
            Assign(_chest, "CanChoose", false);
            Invoke("RefreshRewards");
            Assert.IsFalse(Deal(0).enabled);
            Assert.IsFalse(Skip.enabled);
        }

        [Test] public void ClassicModeIntroducesNoMarksAndRetainsTheKeyboardRegions()
        {
            _mode.SetValue(null, false);
            Offer();
            Assert.IsNull(Ready);
            Assert.IsNull(Skip);
            Assert.IsNull(Deal(0));
            Assert.IsTrue(Read<Button[]>("_options")[0].interactable);
            Assert.IsTrue(Read<Button>("_skip").targetGraphic.raycastTarget);
        }
    }
}
