/// <summary>Compare the two independent resources to their checked-in source.</summary>
using NUnit.Framework;
using Roguehalla.Client;
using UnityEditor;
using UnityEngine;

public sealed class ResourceStageTests
{
    [Test]
    public void BanksMatchOriginalAudioAndActorTiming()
    {
        var original = Resources.Load<ShowcaseCatalog>("Showcase/Catalog");
        var sound = Resources.Load<ShowcaseSoundBank>("Showcase/SoundBank");
        var facts = Resources.Load<SculptureActorFacts>("Showcase/SculptureActorFacts");
        Assert.That(original, Is.Not.Null);
        Assert.That(sound, Is.Not.Null);
        Assert.That(facts, Is.Not.Null);
        Assert.That(sound.Music, Is.EqualTo(original.Music));
        Assert.That(sound.Ambience, Is.EqualTo(original.Ambience));
        Assert.That(sound.AudioLibrary, Is.EqualTo(original.AudioLibrary));
        Assert.That(sound.MusicGroup, Is.EqualTo(original.MusicGroup));
        Assert.That(sound.AmbienceGroup, Is.EqualTo(original.AmbienceGroup));
        Assert.That(sound.SfxGroup, Is.EqualTo(original.SfxGroup));
        CollectionAssert.AreEqual(original.Hits, sound.Hits);
        CollectionAssert.AreEqual(original.Swings, sound.Swings);
        CollectionAssert.AreEqual(original.Ui, sound.Ui);
        Assert.That(facts.Entries.Length, Is.EqualTo(original.Actors.Length));
        foreach (var a in original.Actors)
        {
            if (a == null) continue;
            var timing = facts.Find(a.Key);
            Assert.That(timing, Is.Not.Null, a.Key);
            Assert.That(timing.WorldHeight, Is.EqualTo(a.WorldHeight), a.Key);
            Assert.That(timing.FramesPerSecond, Is.EqualTo(a.FramesPerSecond), a.Key);
            Assert.That(timing.IdleFPS, Is.EqualTo(a.IdleFPS), a.Key);
            Assert.That(timing.BlockFPS, Is.EqualTo(a.BlockFPS), a.Key);
            Assert.That(timing.CastFPS, Is.EqualTo(a.CastFPS), a.Key);
            Assert.That(timing.ShootFPS, Is.EqualTo(a.ShootFPS), a.Key);
            Assert.That(timing.HitFPS, Is.EqualTo(a.HitFPS), a.Key);
            Assert.That(timing.DeathFPS, Is.EqualTo(a.DeathFPS), a.Key);
            Assert.That(timing.WalkFPS, Is.EqualTo(a.WalkFPS), a.Key);
            Assert.That(timing.AttackFPS, Is.EqualTo(a.AttackFPS), a.Key);
            Assert.That(timing.DeathFPS, Is.EqualTo(a.DeathFPS), a.Key);
            Assert.That(timing.Idle.Length, Is.EqualTo(Length(a.Idle)), a.Key);
            Assert.That(timing.Walk.Length, Is.EqualTo(Length(a.Walk)), a.Key);
            Assert.That(timing.Attack.Length, Is.EqualTo(Length(a.Attack)), a.Key);
            Assert.That(timing.Block.Length, Is.EqualTo(Length(a.Block)), a.Key);
            Assert.That(timing.Hit.Length, Is.EqualTo(Length(a.Hit)), a.Key);
            Assert.That(timing.Death.Length, Is.EqualTo(Length(a.Death)), a.Key);
            Assert.That(timing.Cast.Length, Is.EqualTo(Length(a.Cast)), a.Key);
            Assert.That(timing.Shoot.Length, Is.EqualTo(Length(a.Shoot)), a.Key);
            float top = 0;
            foreach (var clip in new[] { a.Idle, a.Walk })
                if (clip != null)
                    foreach (var sprite in clip)
                        if (sprite != null) top = Mathf.Max(top, sprite.bounds.max.y);
            Assert.That(facts.TryHeadTop(timing, out float actual), Is.True);
            Assert.That(actual, Is.EqualTo(.08f + top * a.WorldHeight).Within(.00001f), a.Key);
        }
    }

    [Test]
    public void AudioAndFactsDoNotDependOnVisualCatalog()
    {
        const string sound = "Assets/Resources/Showcase/SoundBank.asset";
        const string facts = "Assets/Resources/Showcase/SculptureActorFacts.asset";
        foreach (string path in new[] { sound, facts })
        {
            Assert.That(AssetDatabase.LoadMainAssetAtPath(path), Is.Not.Null, path);
            foreach (string dependency in AssetDatabase.GetDependencies(path, true))
                Assert.That(dependency, Does.Not.EndWith("/Showcase/Catalog.asset"), path);
        }
    }

    static int Length(Sprite[] sprites) => sprites == null ? 0 : sprites.Length;
}
