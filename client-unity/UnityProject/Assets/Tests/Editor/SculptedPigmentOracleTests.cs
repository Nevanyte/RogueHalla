using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Client;
using UnityEngine;

public sealed class SculptedPigmentOracleTests
{
    [Test]
    public void TheSculptedWorldStartsWithoutAnyOldGlowPlanes()
    {
        const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        var enabled = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.NonPublic | BindingFlags.Static);
        var saved = enabled.GetValue(null);
        var root = new GameObject("Air study");
        try
        {
            enabled.SetValue(null, true);
            var arena = root.AddComponent<ArenaView>();
            typeof(ArenaView).GetMethod("Awake", privateInstance).Invoke(arena, null);
            arena.EnableSculpture();
            int Count(string field) => ((ICollection)typeof(ArenaView).GetField(field, privateInstance).GetValue(arena)).Count;
            Assert.AreEqual(0, Count("_motes") + Count("_fog"), "Keep old glow sprites out of a sculpted arena.");
        }
        finally
        {
            Object.DestroyImmediate(root);
            enabled.SetValue(null, saved);
        }
    }
}
