using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedGuidanceTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject _screen;
        MatchHud _hud;
        RectTransform _card;

        object Read(string key) => typeof(MatchHud).GetField(key, Hidden).GetValue(_hud);
        void Draw(string method, params object[] args) => typeof(MatchHud).GetMethod(method, Hidden).Invoke(_hud, args);

        [SetUp]
        public void Start()
        {
            _screen = new GameObject("Run result", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _hud = _screen.AddComponent<MatchHud>();
            foreach (string field in new[] { "_root", "_stage", "_hud" })
                typeof(MatchHud).GetField(field, Hidden).SetValue(_hud, _screen.transform);
            Draw("CreateResultsCard");
            _card = (RectTransform)_screen.transform.Find("Results/ModalStage/ResultsCard");
        }

        [TearDown]
        public void Stop() => Object.DestroyImmediate(_screen);

        void Report(byte outcome, bool note = false)
        {
            var backdrop = (RectTransform)Read("_results");
            backdrop.gameObject.SetActive(false);
            Draw("ShowResultFacts", new WireResult { Outcome = outcome, Place = 3, Players = 8, Kills = 7,
                GvWin = 0, GvTotal = 198, DurationSec = 679, WinBonusWithheld = note,
                KilledBy = outcome == 2 ? "Player <size=0>Two" : null });
            backdrop.gameObject.SetActive(true);
        }

        [Test]
        public void SealFollowsTheDeliveredOutcomeAndAnUnavailableReportClearsTheWash()
        {
            var mark = _card.Find("__OutcomeMark").GetComponent<Image>();
            var wash = _card.Find("__OutcomeWash").GetComponent<Image>();
            var neutral = wash.sprite;
            var seals = new Sprite[4];
            for (byte i = 0; i < seals.Length; ++i)
            {
                Report(i);
                Assert.That(mark.enabled && mark.sprite, Is.True);
                Assert.That(((TMP_Text[])Read("_resultValue"))[4].gameObject.activeSelf, Is.EqualTo(i == 2));
                seals[i] = mark.sprite;
            }
            Assert.That(seals.Distinct().Count(), Is.EqualTo(4));
            Report(0);
            Assert.That(wash.sprite, Is.Not.SameAs(neutral));
            Draw("ShowResultMessage", "No report");
            Assert.That(wash.sprite, Is.SameAs(neutral));
            Assert.That(mark.sprite, Is.Null);
            Assert.That(((TMP_Text[])Read("_resultValue")).Any(x => x.gameObject.activeSelf), Is.False);
            foreach (byte future in new byte[] { 4, 5, 255 })
            {
                Report(future);
                Assert.That(mark.sprite, Is.Null);
                Assert.That(((TMP_Text)Read("_resultOutcome")).text, Is.EqualTo("Outcome " + future));
            }
        }

        [TestCase(640, 360)]
        [TestCase(854, 480)]
        [TestCase(1280, 800)]
        [TestCase(1920, 1080)]
        [TestCase(480, 320)]
        public void SavedCreditAndLettersStayAboveTheActionRow(int w, int h)
        {
            Report(2, true);
            var stage = _card.GetComponentInParent<HudStage>();
            var retry = (Button)Read("_settlementRetry");
            float previous = _card.sizeDelta.y;
            retry.gameObject.SetActive(true);
            Draw("PlaceOutcome");
            Assert.Greater(_card.sizeDelta.y, previous);
            stage.Apply(w, h, 1f);
            Assert.That(_card.sizeDelta.y * _card.localScale.y, Is.LessThanOrEqualTo(stage.Viewport.UiHeight));
            Assert.That(_card.sizeDelta.x * _card.localScale.x, Is.LessThanOrEqualTo(stage.Viewport.UiWidth));
            Assert.That(((TMP_Text[])Read("_resultValue"))[3].text, Is.EqualTo("11:19"));
            foreach (bool spectate in new[] { true, false })
            {
                Draw("LayoutResultsButtons", spectate);
                var buttons = _card.GetComponentsInChildren<Button>();
                Assert.That(buttons.Length, Is.EqualTo(spectate ? 4 : 3));
                var r = (RectTransform)retry.transform;
                foreach (var b in buttons.Where(x => x != retry))
                {
                    var target = (RectTransform)b.transform;
                    Assert.That(-target.anchoredPosition.y, Is.GreaterThan(-r.anchoredPosition.y + r.sizeDelta.y));
                    Assert.That(target.sizeDelta.y - target.anchoredPosition.y, Is.LessThanOrEqualTo(_card.sizeDelta.y));
                }
            }
            retry.gameObject.SetActive(false);
            Draw("PlaceOutcome");
            Assert.That(_card.sizeDelta.y, Is.EqualTo(previous));
        }

        [Test]
        public void ObservingAndDyingHaveSeparateMarksThatNeverOwnInput()
        {
            Draw("CreateSpectateBar");
            Draw("CreateDeathLine");
            var spectate = _screen.transform.Find("SpectateBar");
            var death = _screen.transform.Find("DeathLine");
            var eye = spectate.Find("__OutcomeMark").GetComponent<Image>();
            var marks = death.GetComponentsInChildren<Image>(true).Where(x => x.name == "__OutcomeMark").ToArray();
            Assert.That(marks.Length, Is.EqualTo(2));
            Assert.That(marks.All(x => x.sprite != null && x.sprite != eye.sprite), Is.True);
            Assert.That(((TMP_Text)Read("_spectateName")).richText, Is.False);
            foreach (var graphic in _screen.GetComponentsInChildren<Graphic>(true))
                if (graphic.name.StartsWith("__")) Assert.That(graphic.raycastTarget, Is.False, graphic.name);
            Assert.That(spectate.GetComponentsInChildren<Button>(true).Length, Is.EqualTo(3));
        }
    }
}
