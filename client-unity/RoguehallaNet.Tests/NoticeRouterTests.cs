using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;

namespace Roguehalla.Net.Tests
{
    /// <summary>
    /// P-UI-TOAST-LANES-1: which toast lane, tone, words and family each delivered server event gets (one row of the packet's
    /// table per case), the hold formula and the shortening of a long text.
    /// </summary>
    public sealed class NoticeRouterTests
    {
        static WireEvent Toast(string text) => new WireEvent { Kind = EventKind.Toast, ToastText = text };
        static WireEvent Potion(PotionNotice value) => new WireEvent { Kind = EventKind.PotionNotice, PotionNotice = (byte)value };

        static void AssertRoute(WireEvent item, NoticeLane lane, NoticeTone tone, string text, string key)
        {
            var r = NoticeRouter.Route(item);
            Assert.AreEqual(lane, r.Lane, "lane");
            if (lane == NoticeLane.None) return;
            Assert.AreEqual(tone, r.Tone, "tone");
            Assert.AreEqual(text, r.Text, "text");
            Assert.AreEqual(key, r.Key, "key");
        }

        [Test]
        public void AToastWithNoTextShowsNothing()
        {
            Assert.AreEqual(NoticeLane.Event, NoticeRouter.Route(Toast("Something")).Lane, "a toast with text does show");
            AssertRoute(Toast(null), NoticeLane.None, 0, null, null);
            AssertRoute(Toast(""), NoticeLane.None, 0, null, null);
        }

        [TestCase("Quest complete: Letters", NoticeTone.Good)]
        [TestCase("Quest accepted: Letters", NoticeTone.Info)]
        [TestCase("Accepted: Wolf hunt", NoticeTone.Info)]
        [TestCase("Stat trade: +2 Offense for -1 Defense", NoticeTone.Good)]
        [TestCase("Slow down", NoticeTone.Info)]
        [TestCase("quest complete: lower case is another family", NoticeTone.Info)]
        public void AToastIsAnEventLineWithItsOwnWordsAndTone(string text, NoticeTone tone) =>
            AssertRoute(Toast(text), NoticeLane.Event, tone, text, null);

        // The owner's build summary (State key 13). Mob codes: 0 Ember Imp (damage), 1 Cinder Hound (move speed), 9 Pardoner
        // (Offense). Stats: 0 Offense, 2 damage, 8 move speed. Totals: percent stats in hundredths of a percent, flat in 1e-4.
        static WireBuildSummary Build(params WireMobBonusRow[] rows) => new WireBuildSummary { MobRows = rows };
        static WireMobBonusRow Row(byte mob, byte stat, uint stacks, int total) =>
            new WireMobBonusRow { MobType = mob, Stat = stat, Stacks = stacks, Total = total };

        static void AssertKillLine(string server, WireBuildSummary build, string shown)
        {
            var r = NoticeRouter.Route(Toast(server), build);
            Assert.AreEqual(NoticeLane.Event, r.Lane, "lane");
            Assert.AreEqual(NoticeTone.Good, r.Tone, "tone");
            Assert.AreEqual(NoticeRouter.KillStackKey, r.Key, "one family, so kills in a row count up in one line");
            Assert.AreEqual(shown, r.Text);
        }

        /// <summary>This kill's gain is the stacks in the toast times what one stack is worth (the row's total over its stacks).</summary>
        [Test]
        public void AKillLineSaysWhatThisKillGaveAndTheTotal()
        {
            var build = Build(Row(0, 2, 9, 900), Row(1, 8, 4, 200), Row(9, 0, 8, 80000));
            AssertKillLine("Ember Imp: +3 kill stacks · +9% damage total", build, "Ember Imp: +3% damage (9% total)");
            AssertKillLine("Pardoner: +1 kill stack · +8 Offense total", build, "Adjourner: +1 Offense (8 total)");
            AssertKillLine("Cinder Hound: +3 kill stacks · +2% move speed total", build, "Cinder Hound: +1.5% move speed (2% total)");
            // The summary is one kill behind (6 stacks): one stack is worth the same, the total is the toast's.
            AssertKillLine("Ember Imp: +3 kill stacks · +9% damage total", Build(Row(0, 2, 6, 600)), "Ember Imp: +3% damage (9% total)");
        }

        /// <summary>Without the paid mob's row the gain is not known. The total alone is shown, never passed off as the gain: the second
        /// of two kills in one batch has a total of 6% and gave 3%.</summary>
        [Test]
        public void AKillLineWithoutTheMobsRowSaysOnlyTheTotal()
        {
            AssertKillLine("Ember Imp: +3 kill stacks · +6% damage total", null, "Ember Imp: 6% damage total");
            AssertKillLine("Ember Imp: +3 kill stacks · +6% damage total", Build(Row(9, 0, 8, 80000)), "Ember Imp: 6% damage total");
        }

        /// <summary>A camp can pay another mob's stat: the total is that mob's, and the line says so. A focus route's extra stacks are
        /// already inside the gain.</summary>
        [Test]
        public void AKillLineNamesAnotherMobsTotalAndAFocusRoute()
        {
            var pardoner = Build(Row(9, 0, 12, 120000));
            AssertKillLine("Ember Imp: +3 kill stacks of Pardoner · +12 Offense total", pardoner, "Ember Imp: +3 Offense (12 from Adjourner)");
            AssertKillLine("Ember Imp: +3 kill stacks of Pardoner · +12 Offense total", null, "Ember Imp: 12 Offense from Adjourner");
            AssertKillLine("Ember Imp: +6 kill stacks · +9% damage total (Focus route +3)", Build(Row(0, 2, 9, 900)),
                "Ember Imp: +6% damage (9% total) · Focus route");
        }

        [Test]
        public void ThePrefixRowsComeBeforeTheKillStackRow() =>
            AssertRoute(Toast("Quest complete: one kill stack"), NoticeLane.Event, NoticeTone.Good, "Quest complete: one kill stack", null);

        [Test]
        public void ALongToastTextIsShortenedBeforeItIsShown()
        {
            string text = "Quest accepted: " + new string('x', 100);
            var r = NoticeRouter.Route(Toast(text));
            Assert.AreEqual(NoticeLane.Event, r.Lane);
            Assert.AreEqual(NoticeRouter.MaxChars, r.Text.Length);
            Assert.IsTrue(r.Text.EndsWith("…"));
        }

        [TestCase(PotionNotice.Stored, NoticeLane.Event, NoticeTone.Good)]
        [TestCase(PotionNotice.LargeStored, NoticeLane.Event, NoticeTone.Good)]
        [TestCase(PotionNotice.Used, NoticeLane.Feedback, NoticeTone.Good)]
        [TestCase(PotionNotice.LargeUsed, NoticeLane.Feedback, NoticeTone.Good)]
        [TestCase(PotionNotice.BagFull, NoticeLane.Feedback, NoticeTone.Warn)]
        [TestCase(PotionNotice.CampBagFull, NoticeLane.Feedback, NoticeTone.Warn)]
        [TestCase(PotionNotice.Blocked, NoticeLane.Feedback, NoticeTone.Warn)]
        [TestCase(PotionNotice.Busy, NoticeLane.Feedback, NoticeTone.Warn)]
        [TestCase(PotionNotice.Full, NoticeLane.Feedback, NoticeTone.Warn)]
        [TestCase(PotionNotice.Empty, NoticeLane.Feedback, NoticeTone.Warn)]
        public void APotionNoticeGivesLaneAndToneAndLeavesTheWordsToUnity(PotionNotice value, NoticeLane lane, NoticeTone tone) =>
            AssertRoute(Potion(value), lane, tone, null, null);

        [TestCase((byte)0)]
        [TestCase((byte)11)]
        [TestCase((byte)200)]
        public void AnUnknownPotionNoticeShowsNothing(byte value)
        {
            Assert.AreEqual(NoticeLane.Event, NoticeRouter.Route(Potion(PotionNotice.Stored)).Lane, "a known value does show");
            AssertRoute(new WireEvent { Kind = EventKind.PotionNotice, PotionNotice = value }, NoticeLane.None, 0, null, null);
        }

        [Test]
        public void RefusalsAnswerInTheFeedbackLaneInPlayerWords()
        {
            AssertRoute(new WireEvent { Kind = EventKind.PickupRefused, PickupReason = 3 }, NoticeLane.Feedback, NoticeTone.Warn, "Can't pick that up", null);
            AssertRoute(new WireEvent { Kind = EventKind.ChestRefused, ChestReason = 2 }, NoticeLane.Feedback, NoticeTone.Warn, "That choice was refused", null);
        }

        [Test]
        public void TheWindEmblemIsAnInfoEvent() =>
            AssertRoute(new WireEvent { Kind = EventKind.WindEmblem }, NoticeLane.Event, NoticeTone.Info, "Wind emblem", null);

        [Test]
        public void CannonNoticesFollowTheirCodes()
        {
            AssertRoute(new WireEvent { Kind = EventKind.CannonNotice, CannonCode = 1 }, NoticeLane.Feedback, NoticeTone.Warn, "Cannon sealed", null);
            AssertRoute(new WireEvent { Kind = EventKind.CannonNotice, CannonCode = 2 }, NoticeLane.Feedback, NoticeTone.Warn, "Cannot enter cannon", null);
            AssertRoute(new WireEvent { Kind = EventKind.CannonNotice, CannonCode = 3 }, NoticeLane.Event, NoticeTone.Info, "Cannon blast", null);
            AssertRoute(new WireEvent { Kind = EventKind.CannonNotice, CannonCode = 4, CannonSeconds = 7 }, NoticeLane.Feedback, NoticeTone.Info, "Cannon reloading · 7s", null);
            AssertRoute(new WireEvent { Kind = EventKind.CannonNotice, CannonCode = 0, CannonSeconds = 12 }, NoticeLane.Feedback, NoticeTone.Info, "Cannon reloading · 12s", null);
        }

        [Test]
        public void ACannonReloadWithoutSecondsHasNoNumberAndNoStrayLetter() =>
            AssertRoute(new WireEvent { Kind = EventKind.CannonNotice, CannonCode = 4 }, NoticeLane.Feedback, NoticeTone.Info, "Cannon reloading", null);

        [TestCase(EventKind.Death)]
        [TestCase(EventKind.Bounty)]
        [TestCase(EventKind.MatchEnded)]
        [TestCase(EventKind.Result)]
        [TestCase(EventKind.CampCleared)]
        public void OtherKindsShowNoToast(EventKind kind)
        {
            Assert.AreEqual(NoticeLane.Event, NoticeRouter.Route(new WireEvent { Kind = EventKind.WindEmblem }).Lane, "a toast kind does show");
            AssertRoute(new WireEvent { Kind = kind }, NoticeLane.None, 0, null, null);
        }

        [TestCase(0, 2.2f)]
        [TestCase(20, 2.2f)]
        [TestCase(40, 3.1f)]
        [TestCase(200, 4.5f)]
        public void HoldGrowsWithTheTextAndIsClamped(int characters, float seconds) =>
            Assert.AreEqual(seconds, NoticeRouter.HoldSeconds(new string('a', characters)), .001f);

        [Test]
        public void HoldOfNullTextIsTheShortest() => Assert.AreEqual(2.2f, NoticeRouter.HoldSeconds(null), .001f);

        [Test]
        public void ShortKeepsEightyCharactersAndCutsEightyOne()
        {
            string eighty = new string('a', 80);
            Assert.AreEqual(eighty, NoticeRouter.Short(eighty));
            string cut = NoticeRouter.Short(new string('a', 81));
            Assert.AreEqual(80, cut.Length);
            Assert.IsTrue(cut.EndsWith("…"));
            Assert.AreEqual(new string('a', 79), cut.Substring(0, 79));
        }

        [Test]
        public void ShortLeavesNullAndShortTextAlone()
        {
            Assert.IsNull(NoticeRouter.Short(null));
            Assert.AreEqual("hi", NoticeRouter.Short("hi"));
            Assert.AreEqual(80, NoticeRouter.Short(new string('b', 500)).Length);
        }
    }
}
