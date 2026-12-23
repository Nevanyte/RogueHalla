using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    /// <summary>
    /// P-UI-SMALL-1: Committed locks the second weapon slot (legacy interactions.ts swapAllowed: a swap to slot 1 is refused; a swap back
    /// to slot 0 is not). The action row offers a swap only where the server would take it. Both facts are delivered to the owner: the
    /// card counts (State key 5) and the inventory (State key 1).
    /// </summary>
    public sealed class LockedSwapEditModeTests
    {
        const byte Committed = 43;
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        GameObject _canvas, _owner;
        MatchHud _hud;
        UiTheme _theme;

        [SetUp]
        public void SetUp()
        {
            _theme = UiTheme.Current;
            UiTheme.Current = UiTheme.Placeholder();
            _canvas = new GameObject("Swap canvas", typeof(RectTransform), typeof(Canvas));
            _owner = new GameObject("Swap HUD");
            _hud = _owner.AddComponent<MatchHud>();
            typeof(MatchHud).GetField("_root", Any).SetValue(_hud, _canvas.GetComponent<RectTransform>());
            foreach (string step in new[] { "EnsureStage", "CreateTopAndToastPills", "CreateLegacyChrome", "CreateCombatHud" })
                typeof(MatchHud).GetMethod(step, Any).Invoke(_hud, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_owner);
            Object.DestroyImmediate(_canvas);
            UiTheme.Current = _theme;
        }

        void Deliver(byte hand, bool committed, uint tick)
        {
            var cards = new byte[80];
            Assert.That(CardDisplayCatalog.Title(Committed), Is.EqualTo("Committed"), "premise: the card's wire id");
            if (committed) cards[Committed] = 1;
            var state = new ServerMsg.State
            {
                Tick = tick,
                Items = new StateItem[]
                {
                    new InventoryState { Value = new WireInventory { ActiveSlot = hand, Slot0 = (byte)WeaponId.Sword, Slot1 = (byte)WeaponId.Bow } },
                    new BuildState { Value = new WireBuild { Cards = cards, Boosts = new byte[8] } },
                }
            };
            var view = new CollectionsView();
            typeof(CollectionsView).GetMethod("Apply", Any).Invoke(view, new object[] { state });
            typeof(MatchHud).GetMethod("RefreshCollections", Any).Invoke(_hud, new object[] { view });
        }

        Button Chip => (Button)typeof(MatchHud).GetField("_swapChip", Any).GetValue(_hud);
        Button[] Slots => (Button[])typeof(MatchHud).GetField("_slots", Any).GetValue(_hud);

        bool SwapOffered => Chip.gameObject.activeInHierarchy && Chip.interactable;
        bool SaysSwap
        {
            get
            {
                if (!Chip.gameObject.activeInHierarchy) return false;
                foreach (var label in Chip.GetComponentsInChildren<TMP_Text>(false))
                    if (label.enabled && label.text == "SWAP") return true;
                return false;
            }
        }

        [Test]
        public void ACommittedOwnerHoldingTheFirstWeaponIsNotOfferedASwap()
        {
            Deliver(0, false, 1);
            Assert.That(SwapOffered && SaysSwap, Is.True, "premise: an unlocked owner is offered the swap");
            Deliver(0, true, 2);
            Assert.That(SwapOffered, Is.False, "the swap control cannot be pressed: the server refuses slot 2");
            Assert.That(SaysSwap, Is.False, "and it does not read SWAP");
            Assert.That(Slots[1].interactable, Is.False, "nor can the second slot be picked");
        }

        [Test]
        public void ACommittedOwnerStillHoldingTheSecondWeaponMaySwapBack()
        {
            Deliver(1, true, 1);
            Assert.That(SwapOffered && SaysSwap, Is.True, "swapping to the first slot is still legal");
            Assert.That(Slots[0].interactable, Is.True);
        }

        [Test]
        public void TheSwapReturnsWhenTheLockIsGone()
        {
            Deliver(0, true, 1);
            Deliver(0, false, 2);
            Assert.That(SwapOffered && SaysSwap, Is.True);
            Assert.That(Slots[1].interactable, Is.True);
        }
    }
}
