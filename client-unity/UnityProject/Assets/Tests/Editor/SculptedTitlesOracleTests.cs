using System.Reflection;
using NUnit.Framework;
using Roguehalla.Client;
using UnityEngine;
using UnityEngine.UI;

public sealed class SculptedTitlesOracleTests
{
    [Test]
    public void RecognisesTheRookieAndTheJudgeWithoutClaimingAnUnknownTitle()
    {
        var type = typeof(Bootstrap).Assembly.GetType("Roguehalla.Client.WardrobeTitleInk");
        Assert.NotNull(type, "the title cards lack their drawn emblems");
        Assert.IsTrue(typeof(Graphic).IsAssignableFrom(type));
        var lookup = type.GetMethod("IndexOf", BindingFlags.Public | BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(lookup);
        int Index(string id) => (int)lookup.Invoke(null, new object[] { id });
        Assert.GreaterOrEqual(Index("title-rookie"), 0);
        Assert.GreaterOrEqual(Index("title-the-judge"), 0);
        Assert.AreNotEqual(Index("title-rookie"), Index("title-the-judge"));
        Assert.AreEqual(-1, Index("title-unknown"));
    }
}
