using NUnit.Framework;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;

/// <summary>P-CLIENT-WORDS-1: the engine-free player words (new player texts, owner approval 2026-12-23).</summary>
public sealed class PlayerTextTests
{
    [TestCase("Inquisitor", "Examiner")]
    [TestCase("Pardoner", "Adjourner")]
    [TestCase("Seraph Shard", "Sun Shard")]
    [TestCase("Blood Saint", "Hollow Saint")]
    public void AServerNameReadsAsTheNewName(string sent, string shown)
    {
        Assert.AreEqual(shown, PlayerWords.ServerText(sent), "as a killer");
        Assert.AreEqual(shown + ": +1 Offense (8 total)", PlayerWords.ServerText(sent + ": +1 Offense (8 total)"));
        Assert.AreEqual("Ember Imp: 12 Offense from " + shown, PlayerWords.ServerText("Ember Imp: 12 Offense from " + sent));
        Assert.AreEqual(shown + " and " + shown, PlayerWords.ServerText(sent + " and " + sent), "every occurrence");
    }

    [Test]
    public void TheFireAsKillerHasItsName() =>
        Assert.AreEqual("the Coliseum fire", PlayerWords.ServerText("sudden death"));

    [TestCase("Chain Warden")]
    [TestCase("Ember Imp: 6% damage total")]
    [TestCase("Quest accepted")]
    [TestCase("")]
    [TestCase(null)]
    public void OtherWordsAreLeftAlone(string text) => Assert.AreEqual(text, PlayerWords.ServerText(text));

    [TestCase((byte)8, "Examiner")]
    [TestCase((byte)9, "Adjourner")]
    [TestCase((byte)25, "Sun Shard")]
    [TestCase((byte)28, "Hollow Saint")]
    public void TheBuildListNamesTheCreature(byte code, string name)
    {
        var build = new WireBuildSummary { MobRows = new[] { new WireMobBonusRow { MobType = code, Stat = 0, Stacks = 2, Total = 20000 } } };
        Assert.AreEqual(name + " ×2", BuildHudText.MobLines(build)[0].Label);
    }

    /// <summary>The server sends the old name; the line keeps this kill's gain and shows the new name.</summary>
    [TestCase((byte)8, "Inquisitor", "Examiner")]
    [TestCase((byte)9, "Pardoner", "Adjourner")]
    [TestCase((byte)25, "Seraph Shard", "Sun Shard")]
    [TestCase((byte)28, "Blood Saint", "Hollow Saint")]
    public void AKillNoticeKeepsItsGainUnderTheNewName(byte code, string sent, string shown)
    {
        var build = new WireBuildSummary { MobRows = new[] { new WireMobBonusRow { MobType = code, Stat = 0, Stacks = 8, Total = 80000 } } };
        AssertLine(sent + ": +1 kill stack · +8 Offense total", build, shown + ": +1 Offense (8 total)");
        AssertLine("Ember Imp: +3 kill stacks of " + sent + " · +8 Offense total", build, "Ember Imp: +3 Offense (8 from " + shown + ")");
    }

    [Test]
    public void APlainNoticeShowsTheNewName()
    {
        var route = NoticeRouter.Route(new WireEvent { Kind = EventKind.Toast, ToastText = "Blood Saint: 8 Offense total" });
        Assert.AreEqual("Hollow Saint: 8 Offense total", route.Text);
    }

    static void AssertLine(string sent, WireBuildSummary build, string shown)
    {
        var item = new WireEvent { Kind = EventKind.Toast, ToastText = sent };
        Assert.AreEqual(shown, NoticeRouter.Route(item, build).Text);
        Assert.AreEqual(sent, item.ToastText, "the delivered event is not rewritten: other readers match the server's words");
    }

    [Test]
    public void TheClockSaysTheGatesAreShutAndCountsToTheFire()
    {
        Assert.AreEqual("Gates shut · fire in 0:42", Indicators.ArenaLine(1000, 43000, true, null, out var tone));
        Assert.AreEqual(Indicators.ArenaLineTone.Warn, tone);
        Assert.AreEqual("Coliseum 0:42", Indicators.ArenaLine(1000, 0, false, 43000, out _), "before the gates shut");
    }

    [Test]
    public void TheClockInTheFireSaysHowItEnds()
    {
        Assert.AreEqual("Burning until somebody dies", Indicators.ArenaLine(43000, 43000, true, null, out var tone));
        Assert.AreEqual(Indicators.ArenaLineTone.Danger, tone);
    }

    [TestCase((byte)0, "Everybody else has gone back to the Hall.")]
    [TestCase((byte)1, "Nobody was left standing.")]
    [TestCase((byte)2, "You wake up in the Hall. The glory stays yours.")]
    [TestCase((byte)3, "You were not there at the end.")]
    public void EachOutcomeHasItsSmallLine(byte outcome, string line)
    {
        Assert.AreEqual(line, PlayerWords.OutcomeLine(outcome));
        Assert.AreEqual(line, PlayerWords.ResultNote(outcome, false));
    }

    [Test]
    public void AnUnknownOutcomeHasNoLine() => Assert.AreEqual("", PlayerWords.OutcomeLine(4));

    /// <summary>The withheld notice goes first; whether the line follows it on a second line is the implementer's.</summary>
    [TestCase((byte)0)]
    [TestCase((byte)2)]
    [TestCase((byte)4)]
    public void TheWithheldBonusNoticeGoesFirst(byte outcome)
    {
        const string notice = "Win bonus withheld by server";
        string line = PlayerWords.OutcomeLine(outcome);
        Assert.That(PlayerWords.ResultNote(outcome, true), Is.EqualTo(notice).Or.EqualTo(notice + "\n" + line));
    }

    [Test]
    public void TheLobbySaysHall()
    {
        Assert.AreEqual("Waiting in the Hall", LobbyActivity.WaitingHeading);
        Assert.AreEqual("No players waiting in the Hall.", LobbyActivity.NoWaiting);
        Assert.AreEqual("In the Hall", LobbyActivity.HubTitle);
    }
}
