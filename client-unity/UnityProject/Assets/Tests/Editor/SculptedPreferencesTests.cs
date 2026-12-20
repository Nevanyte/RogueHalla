using System.Reflection;
using NUnit.Framework;
using Roguehalla.Client;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class SculptedPreferencesTests
{
    readonly PropertyInfo _mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.NonPublic | BindingFlags.Static);
    object _saved;
    GameObject _canvas, _sourceObject, _owner;
    int _exits;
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
        _view.Initialize(_canvas.transform, _source, null, new UiDisplayPreferences(), null, () => _exits++);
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

    [TestCase(1f, 34f)]
    [TestCase(1.5f, 58f)]
    public void TextScaleReflowsRowsWithoutReplacingControls(float scale, float height)
    {
        var before = _view.Root.GetComponentsInChildren<Slider>(true);
        Assert.That(before.Length, Is.EqualTo(4));
        Scale(scale);
        _view.ApplyViewport(new HudViewport(1f, 1280f, 800f));
        var after = _view.Root.GetComponentsInChildren<Slider>(true);
        Assert.That(after, Is.EqualTo(before));
        foreach (var slider in after)
        {
            var row = slider.transform.parent.GetComponent<LayoutElement>();
            Assert.That(row.minHeight, Is.EqualTo(height).Within(.01f));
            Assert.That(slider.GetComponent<UiFocusHalo>(), Is.Not.Null);
        }
        Scale(1f);
        _view.ApplyViewport(new HudViewport(1f, 1280f, 800f));
        foreach (var slider in after)
            Assert.That(slider.transform.parent.GetComponent<LayoutElement>().minHeight, Is.EqualTo(34f));
    }

    [Test] public void NarrowRowsRemainInTheScrollAndMarksDoNotReceiveInput()
    {
        _view.ApplyViewport(new HudViewport(1f, 300f, 400f));
        var scroll = _view.Root.GetComponentInChildren<ScrollRect>(true);
        Assert.That(scroll, Is.Not.Null);
        Assert.That(scroll.viewport.GetComponent<RectMask2D>(), Is.Not.Null);
        foreach (var slider in _view.Root.GetComponentsInChildren<Slider>(true))
        {
            Assert.That(slider.transform.parent.GetComponent<LayoutElement>().minHeight, Is.EqualTo(58f));
            Assert.That(slider.interactable, Is.True);
        }
        foreach (var graphic in _view.Root.GetComponentsInChildren<Graphic>(true))
            if (graphic.gameObject.name == "Switch ink" || graphic.gameObject.name == "Settings section ink")
                Assert.That(graphic.raycastTarget, Is.False);
        var toggle = _view.Root.Find("SettingsScroll/Viewport/SettingsContent/SettingRow/Value");
        Assert.That(toggle, Is.Not.Null);
        Assert.That(toggle.GetComponent<UiFocusHalo>(), Is.Not.Null);
    }

    [Test] public void NarrowFooterLabelNeverRunsUnderResetAndAllControlsCanShowFocus()
    {
        Scale(1.5f);
        _view.ApplyViewport(new HudViewport(1f, 300, 460));
        var label = (RectTransform)_view.Root.Find("Footer/Saved/Label");
        var reset = (RectTransform)_view.Root.Find("Footer/Reset");
        var a = new Vector3[4]; var b = new Vector3[4];
        label.GetWorldCorners(a);
        reset.GetWorldCorners(b);
        Assert.Less(a[2].x, b[0].x);
        foreach (var item in _view.Root.GetComponentsInChildren<Selectable>(true))
        {
            var halo = item.GetComponent<UiFocusHalo>();
            Assert.IsNotNull(halo, item.name);
            halo.OnSelect(null);
            Assert.IsTrue(halo.Showing);
            Assert.IsFalse(item.transform.Find(UiFocusHalo.ChildName).GetComponent<Graphic>().raycastTarget);
            halo.OnDeselect(null);
            Assert.IsFalse(halo.Showing);
        }
    }

    [Test] public void InkIsDecorativeAndMovesAwayFromTheKnobAtBothEnds()
    {
        _view.ApplyViewport(new HudViewport(1f, 1280, 800));
        int seen = 0;
        foreach (var item in _view.Root.GetComponentsInChildren<Graphic>(true))
        {
            if (item.name != "Switch ink") continue;
            seen++;
            var knob = (RectTransform)item.transform.parent.Find("Knob");
            Assert.IsNotNull(knob);
            Assert.IsFalse(item.raycastTarget);
            Assert.Greater(Mathf.Abs(item.rectTransform.localPosition.x - knob.localPosition.x - knob.rect.width * .5f), 13f);
        }
        Assert.AreEqual(7, seen);
    }

    [TestCase(1f, 450, 800)]
    [TestCase(1.5f, 300, 400)]
    [TestCase(1.25f, 320, 760)]
    public void KeyboardFocusRevealsEachControlInBothDirectionsButDoesNotMoveAPressedPointer(float scale, int w, int h)
    {
        Scale(scale);
        MythicUi.ApplyTextScale(_view.Root, scale);
        _view.ApplyViewport(new HudViewport(1f, w, h));
        Canvas.ForceUpdateCanvases();
        var pane = _view.Root.GetComponentInChildren<ScrollRect>();
        var controls = pane.content.GetComponentsInChildren<Selectable>();
        Assert.GreaterOrEqual(controls.Length, 16);
        pane.verticalNormalizedPosition = 1;
        var last = controls[controls.Length - 1].GetComponent<LedgerInkFocus>();
        Assert.That(last, Is.Not.Null);
        last.OnSelect(new PointerEventData(_events));
        Assert.That(pane.verticalNormalizedPosition, Is.EqualTo(1).Within(.001f));
        for (int pass = 0; pass < 2; ++pass)
        {
            foreach (var control in controls)
            {
                var reveal = control.GetComponent<LedgerInkFocus>();
                Assert.That(reveal, Is.Not.Null, control.name);
                reveal.OnSelect(new BaseEventData(_events));
                var box = RectTransformUtility.CalculateRelativeRectTransformBounds(pane.viewport, control.transform);
                Assert.That(box.min.y, Is.AtLeast(pane.viewport.rect.yMin - .2f), control.name);
                Assert.That(box.max.y, Is.AtMost(pane.viewport.rect.yMax + .2f), control.name);
            }
            System.Array.Reverse(controls);
        }
    }

    [Test] public void FirstClickFitsTheLongConfirmationBeforeTheNextFrame()
    {
        Scale(1.5f);
        MythicUi.ApplyTextScale(_view.Root, 1.5f);
        _view.ApplyViewport(new HudViewport(1f, 300, 560));
        var leave = _view.Root.Find("Footer/Leave").GetComponent<Button>();
        var label = leave.GetComponentInChildren<TMPro.TMP_Text>();
        leave.onClick.Invoke();
        Assert.AreEqual(0, _exits);
        Assert.AreEqual("Click again to leave", label.text);
        label.ForceMeshUpdate();
        Assert.Less(label.textBounds.size.x, label.rectTransform.rect.width - 4f);
        _view.SetVisible(false);
        Assert.AreEqual("Leave match", label.text);
    }
}
