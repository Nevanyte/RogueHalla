using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedVotiveOracleTests
    {
        [Test]
        public void EquippedTurretHasDedicatedArtForTheSixteenPixelCorner()
        {
            const BindingFlags access = BindingFlags.NonPublic | BindingFlags.Static;
            var art = typeof(Bootstrap).GetProperty("UseSculpture", access);
            var sheet = typeof(Bootstrap).Assembly.GetType("Roguehalla.Client.CombatControlInk", true);
            bool before = (bool)art.GetValue(null);
            try
            {
                art.SetValue(null, true);
                var cannon = (Sprite)sheet.GetMethod("QuestSpell", access).Invoke(null, new object[] { (byte)5 });
                Assert.IsNotNull(cannon, "Use a dedicated cannon silhouette in the 16px combat corner.");
                Assert.AreEqual("Assets/Resources/SpellArt/Marks.png", AssetDatabase.GetAssetPath(cannon.texture));
                Assert.AreEqual(new Vector2(48, 48), cannon.rect.size);
            }
            finally { art.SetValue(null, before); }
        }
    }
}
