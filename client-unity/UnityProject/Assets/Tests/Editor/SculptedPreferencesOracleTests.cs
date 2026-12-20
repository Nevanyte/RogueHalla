using System.Reflection;
using NUnit.Framework;
using Roguehalla.Client;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class SculptedPreferencesOracleTests
{
    readonly PropertyInfo _mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.NonPublic | BindingFlags.Static);
    object _saved;
    GameObject _canvas, _sourceObject, _owner;
    ShowcaseSettings _source;
    ModernSettingsView _view;
    EventSystem _events;
    GameObject _selection;
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    [SetUp] public void Start()
    {
        _saved = _mode.GetValue(null);
        _mode.SetValue(null, true);
        _events = EventSystem.current;
        _selection = _events != null ? _events.currentSelectedGameObject : null;
        _canvas = new GameObject("Settings ink canvas", typeof(RectTransform), typeof(Canvas));
        _canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        ((RectTransform)_canvas.transform).sizeDelta = new Vector2(1920, 1080);
        _sourceObject = new GameObject("Inactive settings source");
        _sourceObject.SetActive(false); // Do not read or write real preferences.
        _source = _sourceObject.AddComponent<ShowcaseSettings>();
        Scale(1f);
        _owner = new GameObject("Settings owner");
        _view = _owner.AddComponent<ModernSettingsView>();
        _view.Initialize(_canvas.transform, _source, null, new UiDisplayPreferences(), null);
        _view.SetVisible(true);
    }

    void Scale(float scale) => typeof(ShowcaseSettings).GetField("_textScale", Private).SetValue(_source, scale);

    [TearDown] public void Stop()
    {
        _mode.SetValue(null, _saved);
        if (_owner) Object.DestroyImmediate(_owner);
        if (_canvas) Object.DestroyImmediate(_canvas);
        if (_sourceObject) Object.DestroyImmediate(_sourceObject);
        if (_events != null && EventSystem.current == _events && _events.isActiveAndEnabled)
            _events.SetSelectedGameObject(_selection != null && _selection.activeInHierarchy ? _selection : null);
    }

    [Test]
    public void EverySectionHasASmallPassThroughBrushMark()
    {
        _view.ApplyViewport(new HudViewport(1f, 1280f, 800f));
        int marks = 0;
        foreach (var graphic in _view.Root.GetComponentsInChildren<Graphic>(true))
        {
            if (graphic.gameObject.name != "Settings section ink") continue;
            Assert.IsFalse(graphic.raycastTarget);
            Assert.IsNotNull(graphic.GetComponent<CanvasRenderer>());
            marks++;
        }
        Assert.AreEqual(7, marks, "Display, effects, audio, readout, map, controls and tutorial need distinctive marks.");
    }
}
