using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class QuestCardTextOracleTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        UiTheme _prior;
        GameObject _canvas, _owner;
        MatchHud _hud;
        Fix3Transport _transport;
        Session _session;
        uint _tick;

        [SetUp]
        public void SetUp()
        {
            _prior = UiTheme.Current;
            UiTheme.Current = UiTheme.Placeholder();
            _canvas = new GameObject("cards canvas", typeof(RectTransform), typeof(Canvas));
            _owner = new GameObject("cards owner");
            _hud = _owner.AddComponent<MatchHud>();
            Field("_root").SetValue(_hud, _canvas.GetComponent<RectTransform>());
            Invoke("EnsureStage"); Invoke("CreateTopAndToastPills"); Invoke("CreateLegacyChrome"); Invoke("CreateCombatHud");
            _transport = new Fix3Transport();
            _session = Fix3Transport.Join(_transport, new MapBlob(4, 4, new byte[16]),
                new WireSelf { Id = 1, Faction = (byte)FactionId.Holy, X = 48, Y = 48, Hp = 100, MaxHp = 100, Status = 1, Weapon = 2 });
            Field("_session").SetValue(_hud, _session);
            _tick = 2;
            Deliver(new BuildState { Value = new WireBuild { Cards = new byte[80], Boosts = new byte[8] } },
                new BuildSummaryState { Value = new WireBuildSummary() });
            Invoke("ToggleExtras");
        }

        [TearDown]
        public void TearDown()
        {
            _session?.Leave();
            Object.DestroyImmediate(_owner);
            Object.DestroyImmediate(_canvas);
            UiTheme.Current = _prior;
        }

        static FieldInfo Field(string name) => typeof(MatchHud).GetField(name, Private);
        void Invoke(string name, params object[] args) => typeof(MatchHud).GetMethod(name, Private).Invoke(_hud, args);
        string Header => ((TMP_Text)Field("_build").GetValue(_hud)).text;
        string Cards => ((TMP_Text)Field("_cardsText").GetValue(_hud)).text;
        string Hint => ((HudIconHint)Field("_buildHint").GetValue(_hud)).Text;

        void Deliver(params StateItem[] items)
        {
            _transport.Deliver(new ServerMsg.State { Tick = _tick++, Items = items });
            Invoke("RefreshCollections", _session.Collections);
        }

        void Meters(params WireReadout[] rows) => Deliver(new ReadoutsState { Rows = rows });

        [Test]
        public void AZeroMeterAndItsReplacementUpdateWithoutAnyChangeToTheStackTable()
        {
            Meters(new WireReadout { Card = 80, Kind = 0, Max = .3 });
            Assert.AreEqual("Cards & mob bonuses · 1", Header);
            StringAssert.Contains("Marksman's Tally", Cards);
            StringAssert.Contains("Marksman's Tally", Hint);

            Meters(new WireReadout { Card = 86, Kind = 0, Max = 15 },
                new WireReadout { Card = 86, Kind = 1, Max = 20 }, new WireReadout { Card = 86, Kind = 1, Max = 20 });
            Assert.AreEqual("Cards & mob bonuses · 1", Header);
            StringAssert.DoesNotContain("Marksman's Tally", Cards);
            StringAssert.DoesNotContain("Marksman's Tally", Hint);
            StringAssert.Contains("Hazard Walker", Cards);
            Assert.AreEqual(Cards.IndexOf("Hazard Walker"), Cards.LastIndexOf("Hazard Walker"));
            Meters();
            Assert.AreEqual("Cards & mob bonuses · 0", Header);
            StringAssert.DoesNotContain("Hazard Walker", Cards);
            StringAssert.DoesNotContain("Hazard Walker", Hint);
        }

        [Test]
        public void StackTypesMobRowsAndEachMeteredCardCountOnce()
        {
            var cards = new byte[80]; cards[44] = 2;
            var summary = new WireBuildSummary
            {
                MobRows = new[] { new WireMobBonusRow { MobType = (byte)MobTypeId.EmberImp, Stat = 2, Stacks = 3, Total = 300 } }
            };
            Deliver(new BuildState { Value = new WireBuild { Cards = cards, Boosts = new byte[8] } },
                new BuildSummaryState { Value = summary });
            Meters(new WireReadout { Card = 80, Max = .3 }, new WireReadout { Card = 85, Max = .24 },
                new WireReadout { Card = 85, Kind = 2, Value = 1, Max = 8 });
            Assert.AreEqual("Cards & mob bonuses · 4", Header);
            StringAssert.Contains("Slow Burn ×2", Cards);
            StringAssert.Contains("Marksman's Tally", Cards);
            StringAssert.Contains("Pathfinder", Cards);
            Meters();
            Assert.AreEqual("Cards & mob bonuses · 2", Header);
            StringAssert.Contains("Slow Burn ×2", Cards);
        }

        [Test]
        public void MissingMetersDoNotRuleOutPassiveAwards()
        {
            StringAssert.DoesNotContain("Cards: none", Cards);
            StringAssert.Contains("passive", Cards.ToLowerInvariant());
            StringAssert.DoesNotContain("BUILD  None", Hint);
        }
    }
}
