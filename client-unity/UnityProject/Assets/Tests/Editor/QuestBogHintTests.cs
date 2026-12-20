using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class QuestBogHintTests
    {
        const BindingFlags Binding = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject _canvas, _owner;
        MatchHud _hud;
        Session _session;
        UiTheme _theme;
        void Put(string field, object value) => typeof(MatchHud).GetField(field, Binding).SetValue(_hud, value);
        void Run(string method) => typeof(MatchHud).GetMethod(method, Binding).Invoke(_hud, null);

        [SetUp]
        public void Create()
        {
            _theme = UiTheme.Current;
            UiTheme.Current = UiTheme.Placeholder();
            _canvas = new GameObject("Player UI", typeof(RectTransform), typeof(Canvas));
            _owner = new GameObject("Player HUD");
            _hud = _owner.AddComponent<MatchHud>();
            Put("_root", _canvas.GetComponent<RectTransform>());
            Run("EnsureStage");
            Run("CreateTopAndToastPills");
            Run("CreateLegacyChrome");
            Run("CreateCombatHud");
        }

        [TearDown]
        public void Destroy()
        {
            _session?.Leave();
            Object.DestroyImmediate(_owner);
            Object.DestroyImmediate(_canvas);
            UiTheme.Current = _theme;
        }

        void WalkOnto(byte code, byte mode, FactionId faction)
        {
            var terrain = new byte[64];
            terrain[3 * 8 + 3] = code;
            var map = new MapBlob(8, 8, new byte[64], terrain, null, mode);
            var owner = new WireSelf { Id = 1, Faction = (byte)faction, X = 112, Y = 112, Hp = 100,
                MaxHp = 100, Status = 1, Weapon = 2 };
            _session = Fix3Transport.Join(new Fix3Transport(), map, owner);
            Put("_session", _session);
            Put("_plateActive", true);
            Run("TickTerrain");
        }

        [TestCase(FactionId.Holy, MapBlob.GroundTerrainAll)]
        [TestCase(FactionId.Plague, MapBlob.GroundTerrainAll)]
        [TestCase(FactionId.Frost, MapBlob.GroundTerrainMap)]
        public void TheLiveChipDescribesGroundWithoutAssumingTheRewardOrDebuff(FactionId faction, byte mode)
        {
            WalkOnto(5, mode, faction);
            Run("TickTerrain");
            Assert.AreEqual("▼ BOG", _hud.TerrainChipLabel);
            Assert.AreEqual("Bog can slow you by up to 30%. Warm Coat prevents this.", _hud.TerrainChipTooltip);
            Assert.AreEqual("", _hud.TerrainNoteLabel);
            var row = (RectTransform)typeof(MatchHud).GetField("_terrainRow", Binding).GetValue(_hud);
            var chip = row.Find("Chip0/Label").GetComponent<TMP_Text>();
            Assert.AreEqual("▼ BOG", chip.text);
            Assert.IsTrue(chip.gameObject.activeInHierarchy);
        }

        [Test]
        public void BindingThePlayerRefreshesEvenIfTheTerrainPreviewWasAlreadyOnBog()
        {
            var baseBog = TerrainChips.For(5, MapBlob.GroundTerrainAll, FactionId.Holy)[0];
            _hud.ShowTerrain(true, 5, MapBlob.GroundTerrainAll, FactionId.Holy);
            Assert.AreEqual(baseBog.Explanation, _hud.TerrainChipTooltip);
            WalkOnto(5, MapBlob.GroundTerrainAll, FactionId.Holy);
            Assert.AreEqual("▼ BOG", _hud.TerrainChipLabel);
            Assert.That(_hud.TerrainChipTooltip, Does.Contain("Warm Coat"));
            Put("_session", null);
            _hud.ShowTerrain(true, 5, MapBlob.GroundTerrainAll, FactionId.Holy);
            Assert.AreEqual(baseBog.Explanation, _hud.TerrainChipTooltip);
        }

        [Test]
        public void MapModeHomeImmunityKeepsItsNote()
        {
            WalkOnto(5, MapBlob.GroundTerrainMap, FactionId.Plague);
            Assert.AreEqual("", _hud.TerrainChipLabel);
            Assert.AreEqual("", _hud.TerrainChipTooltip);
            Assert.AreEqual("Home ground: bog can't slow you", _hud.TerrainNoteLabel);
        }

        [TestCase((byte)5, MapBlob.GroundTerrainOff)]
        [TestCase((byte)0, MapBlob.GroundTerrainAll)]
        public void NoHazardLeavesNoChipOrAdvice(byte code, byte mode)
        {
            WalkOnto(code, mode, FactionId.Holy);
            Assert.AreEqual("", _hud.TerrainChipLabel);
            Assert.AreEqual("", _hud.TerrainChipTooltip);
            Assert.AreEqual("", _hud.TerrainNoteLabel);
        }
    }
}
