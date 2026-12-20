using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedVotiveTests
    {
        const BindingFlags Access = BindingFlags.Static | BindingFlags.NonPublic;
        const string Folder = "Roguehalla.Client.";
        readonly PropertyInfo _mode = typeof(Bootstrap).GetProperty("UseSculpture", Access);
        bool _prior;

        [SetUp]
        public void Setup() { _prior = (bool)_mode.GetValue(null); _mode.SetValue(null, true); }

        [TearDown]
        public void Reset() => _mode.SetValue(null, _prior);

        static Sprite Face(string owner, string method, params object[] args) =>
            (Sprite)typeof(Bootstrap).Assembly.GetType(Folder + owner, true).GetMethod(method, Access).Invoke(null, args);

        [Test]
        public void EveryEquippedAwardHasItsOwnCornerAndAStableCachedSprite()
        {
            var expected = new[] {
                "WardensCage", null, "Hook", "ShoulderCharge", "Tornado", "Turret", "RebirthEgg", "Warhorn",
                "Smite", "SpellShield", null, null, "ForgetMeNotSeed", "SwapStick", null, "LanternWard",
                "Cleanse", "ScoutFalcon", "Stasis", "Bolas", "WallBuster", "BlindRage", "StillMind", null, null, null
            };
            var used = new HashSet<Rect>();
            for (int i = 0; i <= byte.MaxValue; i++)
            {
                var face = Face("CombatControlInk", "QuestSpell", (byte)i);
                if (i >= expected.Length || expected[i] == null) { Assert.IsNull(face, "Award " + i); continue; }
                Assert.AreEqual("Spell mark / " + expected[i], face.name);
                Assert.AreEqual("Assets/Resources/SpellArt/Marks.png", AssetDatabase.GetAssetPath(face.texture));
                Assert.AreEqual(48, face.rect.width);
                Assert.AreEqual(48, face.rect.height);
                Assert.IsTrue(used.Add(face.rect));
                Assert.AreSame(face, Face("CombatControlInk", "QuestSpell", (byte)i));
            }
            Assert.AreEqual(19, used.Count);
            var glacier = Face("FrostWallInk", "Get");
            Assert.IsTrue(used.Add(glacier.rect));
            Assert.AreEqual("Spell mark / IceWall", glacier.name);
        }

        [Test]
        public void ClassIconsShareTheControlsPageAndClassicDoesNotReadNewMarks()
        {
            var corners = new HashSet<Rect>();
            foreach (string key in new[] { "Freeze", "Swarm", "Trial", "Blaze", "LastStand" })
            {
                var icon = Face("CombatControlInk", "Get", "icon." + key);
                Assert.AreEqual("Assets/Resources/CombatControls/Atlas.png", AssetDatabase.GetAssetPath(icon.texture));
                Assert.IsTrue(corners.Add(icon.rect));
                Assert.AreEqual(new Vector2(48, 48), icon.rect.size);
            }
            _mode.SetValue(null, false);
            Assert.IsNull(Face("CombatControlInk", "QuestSpell", (byte)15));
            Assert.IsNull(Face("CombatControlInk", "QuestSpell", (byte)5));
            Assert.IsNull(Face("SpellMarks", "Wall"));
        }
    }
}
