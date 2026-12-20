// Quest elite drops can be visible and reserved while a ranged player stands outside the ring.
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class QuestChestRangeOracleTests
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        readonly SculptedReceiptsTests _scene = new SculptedReceiptsTests();
        MatchHud _hud;
        Session _session;
        RewardChestView _chest;
        SelfView _me;

        static T Read<T>(object owner, string name) => (T)owner.GetType().GetField(name, Fields).GetValue(owner);
        void Set(string property, object value) => typeof(RewardChestView).GetProperty(property, Fields).SetValue(_chest, value);

        [SetUp]
        public void Start()
        {
            _scene.Create();
            typeof(SculptedReceiptsTests).GetMethod("Offer", Fields).Invoke(_scene, null);
            _hud = Read<MatchHud>(_scene, "_hud");
            _session = Read<Session>(_scene, "_session");
            _chest = _session.Collections.RewardChests[0];
            Set("CanChoose", false);
            Set("X", 4496f);
            Set("Y", 4784f);
            typeof(Session).GetField("_hasMe", Fields).SetValue(_session, true);
            _me = _session.Me;
            _me.Status = ActorStatus.Alive;
            _me.X = 4251f;
            _me.Y = 4822f;
        }

        [TearDown]
        public void Finish() => _scene.Finish();

        string Render(bool enabled = false)
        {
            typeof(MatchHud).GetMethod("RefreshRewards", Fields).Invoke(_hud, null);
            foreach (var b in Read<Button[]>(_hud, "_options")) Assert.AreEqual(enabled, b.interactable);
            Assert.AreEqual(enabled, Read<Button>(_hud, "_skip").interactable);
            return Read<TMP_Text>(_hud, "_rewardTitle").text.ToLowerInvariant();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OutOfReachPromptTracksTheRingEvenWhileTheServerKeepsTheOfferClosed(bool ownPriority)
        {
            if (ownPriority) Set("FirstPick", new WireFirstPick { Mine = true, Until = 6000 });
            StringAssert.Contains("move closer", Render());
            _me.X = _chest.X;
            _me.Y = _chest.Y + WorldIndicatorRules.ChestRange;
            StringAssert.Contains("unavailable", Render());
            _me.Y += .125f;
            StringAssert.Contains("move closer", Render());
            Set("CanChoose", true);
            StringAssert.DoesNotContain("move closer", Render(true));
            Set("CanChoose", false);
            Set("Picked", true);
            StringAssert.DoesNotContain("move closer", Render());
        }

        [Test]
        public void NoNavigationForDeadOrMissingOwner()
        {
            _me.Status = ActorStatus.Dead;
            StringAssert.DoesNotContain("move closer", Render());
            typeof(Session).GetField("_hasMe", Fields).SetValue(_session, false);
            StringAssert.DoesNotContain("move closer", Render());
        }
    }
}
