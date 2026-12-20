using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;

namespace Roguehalla.Client.Tests
{
    /// <summary>Chest identity and the same-ability transition that paints the Wish tile.</summary>
    public sealed class SculptedReceiptsFlowTests
    {
        static void SetProperty(object target, string property, object value)
        {
            var p = target.GetType().GetProperty(property);
            Assert.That(p, Is.Not.Null, property);
            p.SetValue(target, value);
        }

        static string Receipt(RewardChestView chest, uint? viewer)
        {
            var method = typeof(MatchHud).GetMethod("Receipt", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(method, Is.Not.Null);
            return method.Invoke(null, new object[] { chest, viewer }).ToString();
        }

        [Test]
        public void ChestReceiptRequiresDeliveredPickAndViewerClaim()
        {
            var chest = new RewardChestView();
            SetProperty(chest, "CanChoose", true);
            SetProperty(chest, "Options", new[] { new RewardOptionView { Taken = true, TakenBy = 7u } });
            Assert.That(Receipt(chest, 7u), Is.EqualTo("Open"), "An unpicked chest has no receipt yet");
            SetProperty(chest, "Picked", true);
            Assert.That(Receipt(chest, 7u), Is.EqualTo("Chosen"));
            Assert.That(Receipt(chest, 8u), Is.EqualTo("Skipped"));
            Assert.That(Receipt(chest, null), Is.EqualTo("Closed"));
            SetProperty(chest, "Options", new[] { new RewardOptionView() });
            Assert.That(Receipt(chest, 7u), Is.EqualTo("Skipped"));
        }

        [Test]
        public void WishPulseRequiresAReadyEdgeForTheSameAbility()
        {
            var motion = new WishTileMotion();
            var wish = new WishView { Ability = AbilityId.Blaze, Charges = 1, MaxCharges = 1, ReadyAt = 2000 };
            motion.Observe(wish, 1000, 0);
            Assert.That(motion.ReadyPulse(.5f), Is.Zero, "First observation must not pulse");
            motion.Observe(wish, 2000, 1);
            Assert.That(motion.ReadyPulse(1.55f), Is.EqualTo(1f).Within(.001f));
            motion.Observe(wish, 2100, 1.6f);
            Assert.That(motion.ReadyPulse(2.2f), Is.LessThan(1f), "Repeated delivery must not restart the pulse");
            motion.Reset();
            wish.Ability = AbilityId.LastStand;
            motion.Observe(wish, 2100, 3);
            Assert.That(motion.ReadyPulse(3.55f), Is.Zero);
        }

        [Test] public void CastingAndPreviouslyReadyRecordsCannotLabelASecondAbility()
        {
            var m = new WishTileMotion();
            var w = new WishView { Ability = AbilityId.Blaze, Charges = 2, MaxCharges = 2, ReadyAt = 5000 };
            m.Observe(w, 4900, 1f);
            m.Observe(w, 5000, 1.1f);
            Assert.Positive(m.ReadyPulse(1.2f));
            w.Charges = 1;
            w.Cast = new WishCastView { Ability = w.Ability, StartedAt = 5200, LandsAt = 5500 };
            m.Observe(w, 5200, 1.3f);
            Assert.Zero(m.ReadyPulse(1.4f));
            Assert.Positive(m.Flash(1.4f));
            w.Ability = AbilityId.LastStand;
            w.Cast = null;
            m.Observe(w, 5300, 1.4f);
            Assert.Zero(m.Flash(1.45f));
            Assert.Zero(m.ReadyPulse(1.45f));
        }

        [Test] public void LosingTheOwnerResetsTheReadinessEdge()
        {
            var m = new WishTileMotion();
            var w = new WishView { Ability = AbilityId.Blaze, Charges = 1, MaxCharges = 1, ReadyAt = 5000 };
            m.Observe(w, 4900, 1f);
            m.Observe(w, 5000, 1.1f);
            m.Observe(null, 5100, 1.2f);
            m.Observe(w, 5200, 1.3f);
            Assert.Zero(m.ReadyPulse(1.5f));
            Assert.Zero(m.Flash(1.5f));
        }
    }
}
