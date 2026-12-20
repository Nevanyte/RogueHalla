using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedLanternsLayoutTests
    {
        readonly PropertyInfo _mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
        const BindingFlags Own = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject _canvas;
        object _previous;
        bool? _quiet;
        HubLobbyActivityView _activity;
        Image Stroke => _canvas.transform.Find("HubLobbyActivityPanel/__HubPaint/OpeningStroke").GetComponent<Image>();
        void Paint(float age, bool still) =>
            typeof(HubLobbyActivityView).GetMethod("UpdateArrival", Own).Invoke(_activity, new object[] { age, still });

        [SetUp] public void SetUp()
        {
            _previous = _mode.GetValue(null);
            _quiet = UiMotion.ReducedOverride;
            _mode.SetValue(null, true);
            UiMotion.ReducedOverride = false;
            _canvas = new GameObject("Lobby", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _activity = _canvas.AddComponent<HubLobbyActivityView>();
            _activity.Initialize(_canvas.transform, null);
            _activity.SetHub(true, true);
        }

        [TearDown] public void TearDown()
        {
            if (_canvas) Object.DestroyImmediate(_canvas);
            UiMotion.ReducedOverride = _quiet;
            _mode.SetValue(null, _previous);
        }

        [Test] public void ArrivalPlaysOnceAndNeverChangesTheDeliveredText()
        {
            var label = _activity.Text;
            var line = Stroke;
            Assert.IsFalse(line.raycastTarget);
            Assert.IsNull(line.GetComponent<Selectable>());
            Assert.AreEqual(0f, line.fillAmount);
            Paint(.11f, false);
            float first = line.fillAmount;
            Assert.That(first, Is.InRange(.1f, .8f));
            _activity.SetHub(true, true);
            Assert.AreEqual(first, line.fillAmount);
            Paint(.36f, false);
            Assert.AreEqual(1f, line.fillAmount);
            _activity.SetHub(true, false);
            Paint(0f, false);
            Assert.AreEqual(1f, line.fillAmount);
            _activity.SetHub(true, true);
            Assert.AreEqual(0f, line.fillAmount);
            Assert.AreEqual(label, _activity.Text);
        }

        [Test] public void ReducedPresentationShowsTheSettledKnotImmediately()
        {
            _activity.SetHub(false, false);
            UiMotion.ReducedOverride = true;
            _activity.SetHub(true, true);
            Assert.AreEqual(1f, Stroke.fillAmount);
            Paint(.02f, true);
            Assert.AreEqual(1f, Stroke.fillAmount);
        }

        [Test] public void ArrivalSpriteHasOnlyOneOwner()
        {
            var ink = Stroke.sprite;
            var paper = ink.texture;
            _activity.SetHub(false, false);
            _activity.SetHub(true, true);
            Assert.AreSame(ink, Stroke.sprite);
            Object.DestroyImmediate(_canvas);
            Assert.IsFalse(ink);
            Assert.IsFalse(paper);
        }
    }
}
