using System.IO;
using NUnit.Framework;
using UnityEngine;

/// <summary>Keep the consumer boundary and its two independently loadable roots.</summary>
public sealed class ResourceStageBaselineTest
{
    [Test]
    public void DefaultCallSitesUseNarrowRoots()
    {
        string root = Application.dataPath + "/Scripts/";
        string arena = File.ReadAllText(root + "View/ArenaView.cs");
        string sound = File.ReadAllText(root + "Presentation/ShowcaseSoundscape.cs");
        string surface = File.ReadAllText(root + "Presentation/SurfaceFx/SurfaceFx.cs");
        string hub = File.ReadAllText(root + "UI/HubAtriumView.cs");
        Assert.That(arena, Does.Contain("_actors.DeferVisualCatalog()"));
        Assert.That(sound, Does.Contain("ShowcaseSoundBank.Load()"));
        Assert.That(surface, Does.Contain("ShowcaseSoundBank.Load()"));
        Assert.That(hub, Does.Contain("void ShowFlatHall()"));
    }
    [Test]
    public void ACacheColdClientCanResolveSoundAndTimingWithoutIncludingAnySpriteInEitherBank()
    {
        foreach (string key in new[] { "Showcase/SoundBank", "Showcase/SculptureActorFacts" })
        {
            var asset = Resources.Load<ScriptableObject>(key);
            Assert.IsNotNull(asset, key);
            foreach (var file in UnityEditor.AssetDatabase.GetDependencies(UnityEditor.AssetDatabase.GetAssetPath(asset), true))
            {
                Assert.IsFalse(file.EndsWith("Showcase/Catalog.asset"), file);
                Assert.IsFalse(file.EndsWith(".png") || file.EndsWith(".psd") || file.EndsWith(".tga"), file);
            }
        }
    }
}
