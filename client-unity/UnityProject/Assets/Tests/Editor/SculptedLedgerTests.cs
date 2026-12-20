using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedLedgerTests
    {
        const BindingFlags Static = BindingFlags.NonPublic | BindingFlags.Static;
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        PropertyInfo _mode;
        object _prior;
        GameObject _host;
        RectTransform _canvas;
        Session _session;

        [SetUp]
        public void SetUp()
        {
            _mode = typeof(Bootstrap).GetProperty("UseSculpture", Static);
            _prior = _mode.GetValue(null);
            _mode.SetValue(null, true);
            _host = new GameObject("Ledger", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _host.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            _canvas = (RectTransform)_host.transform;
            _canvas.sizeDelta = new Vector2(1920, 1080);
        }

        [TearDown]
        public void TearDown()
        {
            _session?.Leave();
            _session = null;
            UnityEngine.Object.DestroyImmediate(_host);
            _mode.SetValue(null, _prior);
        }

        static void Set(object obj, string name, object value)
            => obj.GetType().GetProperty(name, Members).SetValue(obj, value);

        BuildDrawer Drawer()
        {
            var drawer = _host.AddComponent<BuildDrawer>();
            drawer.Initialize(_canvas);
            drawer.SetVisible(true);
            return drawer;
        }

        static void Layout(BuildDrawer drawer)
        {
            Canvas.ForceUpdateCanvases();
            typeof(BuildDrawer).GetMethod("LateUpdate", Members).Invoke(drawer, null);
            LayoutRebuilder.ForceRebuildLayoutImmediate(drawer.Content);
            Canvas.ForceUpdateCanvases();
        }

        [Test]
        public void WaitingForOwnerIsDistinctFromZeroAndResetsAfterLiveData()
        {
            var drawer = Drawer();
            var stack = drawer.Content.Find("Card00/OwnedCount").GetComponent<TMP_Text>();
            var boost = _canvas.Find("BuildDrawer/BoostStrip/Boost0").GetComponent<TMP_Text>();
            var waiting = new CollectionsView();
            Set(waiting, "Cards", Array.Empty<byte>());
            Set(waiting, "Boosts", Array.Empty<byte>());
            drawer.Refresh(waiting, null);
            Assert.AreEqual("—", stack.text);
            Assert.AreEqual("AD\n—", boost.text);
            var live = new CollectionsView();
            Set(live, "HasBuild", true);
            Set(live, "Cards", new byte[80]);
            Set(live, "Boosts", new byte[] { 3, 1, 2, 1, 4, 0, 2, 1 });
            var me = new SelfView { Id = 3, Hp = 60, MaxHp = 90, Barrier = 7, Status = ActorStatus.Alive };
            drawer.Refresh(live, me);
            Assert.AreEqual("×0", stack.text);
            Assert.AreEqual("AD\n3", boost.text);
            var health = _canvas.Find("BuildDrawer/OwnerSummary/Vitals").GetComponent<TMP_Text>();
            StringAssert.Contains("Barrier 7", health.text);
            drawer.Refresh(waiting, null);
            Assert.AreEqual("—", stack.text);
            Assert.AreEqual("AD\n—", boost.text);
            StringAssert.DoesNotContain("Barrier 7", health.text);
        }

        [Test]
        public void EveryCardKeepsCatalogCopyAndOnlySelectionReceivesTheGoldFrame()
        {
            var drawer = Drawer();
            drawer.Refresh(null, null, 1.5f);
            Layout(drawer);
            var cards = drawer.Content.GetComponentsInChildren<Button>(true);
            Assert.AreEqual(CardDisplayCatalog.Count, cards.Length);
            Assert.AreEqual(2, _canvas.GetComponentsInChildren<KeyboardScrollPane>(true).Length);
            var unique = new HashSet<string>();
            for (int i = 0; i < cards.Length; ++i)
            {
                var card = cards[i];
                var entry = CardDisplayCatalog.Get(i);
                Assert.IsTrue(unique.Add(entry.Id));
                Assert.IsNotNull(card.GetComponent<LedgerInkFocus>());
                Assert.IsNotNull(card.GetComponent<UiFocusHalo>());
                Assert.AreEqual(entry.Title, card.transform.Find("CardTitle").GetComponent<TMP_Text>().text);
                Assert.AreEqual(entry.Description, card.transform.Find("CardDescription").GetComponent<TMP_Text>().text);
                Assert.IsNotNull(card.transform.Find("CardGlyph").GetComponent<Image>().sprite);
                card.onClick.Invoke();
                Assert.AreEqual(i, drawer.SelectedIndex);
                var frame = card.transform.Find("Ledger brush edge").GetComponent<Image>();
                Assert.IsFalse(frame.raycastTarget);
            }
            Assert.AreEqual(1, drawer.Content.GetComponentsInChildren<Image>().Count(m => m.name == "Ledger brush edge"));
        }

        [Test]
        public void NarrowWindowAndLargeTypeUseOneColumnWithoutLosingSelectionOrPaging()
        {
            var drawer = Drawer();
            Layout(drawer);
            var grid = drawer.Content.GetComponent<GridLayoutGroup>();
            Assert.AreEqual(2, grid.constraintCount);
            var cards = drawer.Content.GetComponentsInChildren<Button>();
            cards[37].onClick.Invoke();
            drawer.Refresh(null, null, 1.5f);
            Layout(drawer);
            Assert.AreEqual(1, grid.constraintCount);
            Assert.AreEqual(390, grid.cellSize.y);
            _canvas.sizeDelta = new Vector2(960, 600);
            drawer.Refresh(null, null, 1);
            Layout(drawer);
            Assert.AreEqual(1, grid.constraintCount);
            Assert.AreEqual(37, drawer.SelectedIndex);
            var scroll = drawer.Scroll;
            scroll.verticalNormalizedPosition = 1;
            scroll.GetComponent<KeyboardScrollPane>().Page(false);
            Assert.Less(scroll.verticalNormalizedPosition, 1);
            cards[79].GetComponent<LedgerInkFocus>().OnSelect(null);
            Assert.Less(scroll.verticalNormalizedPosition, .02f);
            cards[0].GetComponent<LedgerInkFocus>().OnSelect(null);
            Assert.Greater(scroll.verticalNormalizedPosition, .98f);
            Assert.AreEqual(37, drawer.SelectedIndex);
        }

        [Test]
        public void BoostAndExchangeUseDistinctNumericOrdersAndTheSameArt()
        {
            var type = typeof(BuildDrawer).Assembly.GetType("Roguehalla.Client.LedgerInk", true);
            Sprite Read(string name, object key) => (Sprite)type.GetMethod(name, Static).Invoke(null, new[] { key });
            var seen = new HashSet<Sprite>();
            foreach (BoostId id in Enum.GetValues(typeof(BoostId)))
            {
                var art = Read("Boost", id);
                Assert.IsNotNull(art);
                Assert.IsTrue(seen.Add(art), id.ToString());
                if (id == BoostId.Lifesteal) continue;
                var trade = (TradeStat)Enum.Parse(typeof(TradeStat), id.ToString());
                Assert.AreSame(art, Read("Stat", trade));
            }
            Assert.AreEqual(8, seen.Count);
            Assert.IsNull(Read("Stat", (TradeStat)255));
            Assert.IsNull(Read("Boost", (BoostId)255));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TraderKeepsOfferOrderAndHonorsUsedStateWithoutSubmittingDuringPaint(bool used)
        {
            var transport = new TraderRowsRealOrderEditModeTests.TestTransport();
            _session = new Session(transport, new SessionOptions { Url = "ws://fixture/ws", Profile = "tester", Now = () => 1000 });
            _session.Connect();
            transport.Deliver(new ServerMsg.Welcome { Protocol = Wire.ProtocolVersion, MatchId = new byte[16],
                Session = new byte[16], PlayerId = 1, TickRate = 20, Map = new MapBlob(4, 4, new byte[16]) });
            var view = _host.AddComponent<TraderDialogView>();
            view.Initialize(_canvas);
            view.Bind(_session);
            var data = TraderRowsRealOrderEditModeTests.Trade(true, 0);
            data.TradeUsed = used;
            transport.Sent.Clear();
            transport.Deliver(new ServerMsg.State { Tick = 1, Items = new StateItem[] { new TradeState { Available = true, Value = data } } });
            view.SetVisible(true);
            view.Refresh();
            Assert.IsTrue(view.SelectMerchant(0));
            Assert.AreEqual(3, view.ChoiceCount);
            var row = view.Root.Find("OfferPanel/ChoiceScroll/Viewport/Content/Choice_2");
            Assert.AreEqual(!used, row.GetComponent<Button>().interactable);
            Assert.AreEqual(data.Offers[2].Label, row.GetComponentInChildren<TMP_Text>().text);
            var marks = row.GetComponentsInChildren<Image>(true).Where(x => x.name == "Ledger stat").ToArray();
            Assert.AreEqual(2, marks.Length);
            Assert.AreNotSame(marks[0].sprite, marks[1].sprite);
            Assert.IsTrue(marks.All(a => !a.raycastTarget));
            Assert.IsTrue(view.SelectMerchant(1));
            Assert.AreEqual(3, view.ChoiceCount);
            Assert.IsEmpty(transport.Sent);
        }

        [TestCase(false, true, 1, 1, "")]
        [TestCase(false, false, 1, 2, " · unavailable")]
        [TestCase(true, false, 1, 1, " · chosen")]
        [TestCase(true, false, 1, 2, " · skipped")]
        [TestCase(true, false, 1, -1, " · skipped")]
        [TestCase(true, false, -1, 2, " · closed")]
        [TestCase(true, false, 1, -2, " · closed")]
        public void ReceiptUsesOnlyViewerAndConfirmedServerState(bool picked, bool canChoose, int viewer, int taker, string expected)
        {
            var chest = new RewardChestView();
            Set(chest, "CanChoose", canChoose);
            Set(chest, "Picked", picked);
            var option = new RewardOptionView { Taken = true, TakenBy = taker < 0 ? (uint?)null : (uint)taker };
            Set(chest, "Options", taker == -2 ? Array.Empty<RewardOptionView>() : new[] { new RewardOptionView(), option });
            var receipt = typeof(MatchHud).GetMethod("Receipt", Static)
                .Invoke(null, new object[] { chest, viewer < 0 ? (uint?)null : (uint)viewer });
            var text = typeof(MatchHud).GetMethod("ReceiptLabel", Static).Invoke(null, new[] { receipt });
            Assert.AreEqual(expected, text);
        }

        [Test]
        public void ComparisonModeDoesNotInstallLedgerChrome()
        {
            _mode.SetValue(null, false);
            var drawer = Drawer();
            var trade = _host.AddComponent<TraderDialogView>();
            trade.Initialize(_canvas);
            Assert.IsNull(_canvas.Find("BuildDrawer/Ledger brush edge"));
            Assert.IsNull(trade.Root.Find("Ledger brush edge"));
            Assert.AreEqual(0, drawer.Content.GetComponentsInChildren<LedgerInkFocus>(true).Length);
        }
    }
}
