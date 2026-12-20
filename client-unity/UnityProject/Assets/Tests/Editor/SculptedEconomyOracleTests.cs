using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

public sealed class SculptedEconomyOracleTests
{
    [Test]
    public void LegacyDisabledOverheadHasNoPerPresentWrites()
    {
        // Structural guard only. Pair with a real presentation regression and profiling.
        string source = File.ReadAllText(Path.Combine(Application.dataPath,
            "Scripts/Presentation/SpriteActorPresenter.cs"));
        int begin = source.IndexOf("public void Present(", StringComparison.Ordinal);
        int create = source.IndexOf("Art Create()", StringComparison.Ordinal);
        Assert.That(begin, Is.GreaterThanOrEqualTo(0));
        Assert.That(create, Is.GreaterThan(begin));
        string present = source.Substring(begin, create - begin);
        Assert.That(present, Does.Not.Contain("a.BarrierRing"));
        Assert.That(present, Does.Not.Contain("a.StatusIcons"));
        Assert.That(present, Does.Not.Contain("a.Status."));
        string factory = source.Substring(create);
        Assert.That(factory, Does.Contain("a.Status.enabled = false;"));
        Assert.That(factory, Does.Contain("a.StatusIcons[bit].enabled = false;"));
        Assert.That(factory, Does.Contain("segment.enabled = false;"));
        Assert.That(present, Does.Contain("fx.BarrierStep = ringSteps"));
    }
}
