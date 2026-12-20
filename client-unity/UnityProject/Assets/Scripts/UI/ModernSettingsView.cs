using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>
    /// Legacy settings card (LEGACY_LAYOUT.md 11.1): an anchored, non-modal card under the gear at top 48 / right 12, 320 wide
    /// (min(320, uiW - 24)), capped at uiH - 60 with a scrolling body. Sections: Display, Effects, Audio, Readout, Map, footer.
    /// Backed by the existing presentation preferences; nothing here touches match state.
    /// </summary>
    public sealed class ModernSettingsView : MonoBehaviour
    {
        public const float CardTop = 48f, CardRight = 12f, CardPadTop = 12f, CardPadSide = 14f, RowHeight = 34f, HeaderHeight = 36f;
        ShowcaseSettings _source;
        TacticalMapController _map;
        UiDisplayPreferences _prefs;
        Action _close, _leave;
        RectTransform _root, _content, _tutorialHeading, _tutorialRow;
        ScrollRect _scroll;
        ScrollIndicator _cue;
        Button _quality, _closeButton, _reset, _leaveButton;
        float _leaveArmedUntil = -1f; // Leave match asks for a second click within a few seconds, so a misclick never ends a run
        Switch _fullscreen, _motion, _fps, _ping, _route, _mapMode, _quickCast;
        Slider _textScale, _music, _ambience, _sfx;
        TMP_Text _textScaleValue, _musicValue, _ambienceValue, _sfxValue, _qualityValue;
        readonly List<Button> _minimapSizes = new List<Button>();
        GameObject _previousFocus;
        bool _initialized, _refreshing, _fitting;
        float _fitScale, _footerHeight;
        readonly List<MythicTextScale> _fits = new List<MythicTextScale>();
        const float SwitchReserve = 48f;
        float _maxHeight = 740f;

        RectTransform _savedCaption;
        readonly List<SettingsInk.RowFit> _inkRows = new List<SettingsInk.RowFit>();
        sealed class Switch { public Button Button; public Image Track; public RectTransform Knob; public SettingsMark Mark; }

        public RectTransform Root => _root;
        /// <summary>Raised after settings close when the player presses "Replay tutorial"; the owner restarts the flow and launches Training.</summary>
        public event Action ReplayTutorialRequested;
        public bool IsVisible => _root != null && _root.gameObject.activeSelf;

        public void Initialize(Transform root, ShowcaseSettings source, TacticalMapController map,
            UiDisplayPreferences prefs, Action close, Action leave = null)
        {
            if (_initialized) throw new InvalidOperationException("ModernSettingsView is already initialized.");
            if (root == null) throw new ArgumentNullException(nameof(root));
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (prefs == null) throw new ArgumentNullException(nameof(prefs));
            _initialized = true; _source = source; _map = map; _prefs = prefs; _close = close; _leave = leave;
            var theme = UiTheme.Current;

            _root = HudUi.Box(root, "ModernSettings", HudAnchor.TopRight, CardRight, CardTop, 320f, 400f);
            HudUi.Surface(_root, theme.Surface, theme.CornerRadiusLarge, theme.AccentDim, true, true);
            GuidanceInk.Panel(_root);
            HudUi.Label(HudUi.At(_root, "HeadingRow", CardPadSide, CardPadTop, 180, 20), "SettingsHeading", "SETTINGS", theme.SizeBody, theme.TextPrimary, bold: true).characterSpacing = 2f;
            _closeButton = HudUi.Button(_root, "CloseSettings", "Close · Esc", HudAnchor.TopRight, 10f, 10f, 84f, 20f, CloseByUser, theme.SizeSmall, theme.CornerRadiusSmall);
            GuidanceInk.Control(_closeButton);

            _footerHeight = _leave != null ? 62f : 36f;
            var scrollRect = HudUi.Inset(_root, "SettingsScroll", 0, HeaderHeight, 0, 10f + _footerHeight);
            _scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
            _scroll.horizontal = false; _scroll.vertical = true; _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 30; _scroll.inertia = true;
            var viewport = MythicUi.Rect(scrollRect, "Viewport", Vector2.zero, Vector2.one);
            var viewportImage = viewport.gameObject.AddComponent<Image>(); viewportImage.color = Color.clear; viewportImage.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            _content = MythicUi.Rect(viewport, "SettingsContent", new Vector2(0, 1), Vector2.one);
            _content.pivot = new Vector2(.5f, 1);
            var vertical = _content.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset((int)CardPadSide, (int)CardPadSide, 0, 4); vertical.spacing = 0;
            vertical.childAlignment = TextAnchor.UpperLeft; vertical.childControlWidth = true; vertical.childControlHeight = true;
            vertical.childForceExpandWidth = true; vertical.childForceExpandHeight = false;
            _content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _scroll.viewport = viewport; _scroll.content = _content;

            Heading("Display");
            _fullscreen = SwitchRow("Fullscreen", () => Screen.fullScreen = !Screen.fullScreen, "Alt+Enter does the same.");
            _qualityValue = ValueButtonRow("Graphics quality", () => _source.CycleQuality(), out _quality);
            Heading("Effects");
            _motion = SwitchRow("Reduced motion", () => _source.ToggleReducedMotion());
            SliderRow("Text size", .85f, 1.5f, _source.TextScale, _source.SetTextScale, out _textScale, out _textScaleValue, "0.00×");
            Heading("Audio");
            SliderRow("Music", 0, 1, _source.MusicVolume, _source.SetMusicVolume, out _music, out _musicValue, "0%");
            SliderRow("Ambience", 0, 1, _source.AmbienceVolume, _source.SetAmbienceVolume, out _ambience, out _ambienceValue, "0%");
            SliderRow("Sound effects", 0, 1, _source.SfxVolume, _source.SetSfxVolume, out _sfx, out _sfxValue, "0%");
            Heading("Readout");
            _fps = SwitchRow("Show FPS", () => _prefs.SetShowFps(!_prefs.ShowFps));
            _ping = SwitchRow("Show ping", () => _prefs.SetShowPing(!_prefs.ShowPing));
            Heading("Map");
            _route = SwitchRow("Show route", ToggleRoute);
            _mapMode = SwitchRow("Tab toggles map", ToggleMapMode, "Off: hold Tab to look.");
            SegmentedRow("Minimap size");
            Heading("Controls");
            _quickCast = SwitchRow("Quick cast", () => _prefs.SetQuickCast(!_prefs.QuickCast), "Abilities you aim (Frost Wall) cast at the cursor the moment you press the key. Off: the key shows where it lands and a click places it.");
            _tutorialHeading = Heading("Tutorial");
            _tutorialRow = ControlRow("Training walkthrough", RowHeight);
            var replay = HudUi.Button(_tutorialRow, "ReplayTutorial", "Replay tutorial", HudAnchor.MiddleRight, 0, 0, 120f, 22f, () => { CloseByUser(); ReplayTutorialRequested?.Invoke(); }, theme.SizeSmall, theme.CornerRadiusSmall);
            GuidanceInk.Control(replay);
            if (SettingsInk.Enabled) _inkRows.Add(new SettingsInk.RowFit(_tutorialRow, SettingsInk.RowKind.Value, replay.transform as RectTransform));
            FooterRow();
            if (SettingsInk.Enabled)
            {
                SettingsInk.Focus(_closeButton, theme.CornerRadiusSmall);
                SettingsInk.Focus(_quality, theme.CornerRadiusSmall);
                SettingsInk.Focus(replay, theme.CornerRadiusSmall);
                SettingsInk.Focus(_reset, theme.CornerRadiusSmall);
                SettingsInk.Focus(_leaveButton, theme.CornerRadiusSmall);
            }

            _cue = new ScrollIndicator(_scroll, scrollRect);
            _fitScale = _source.TextScale;
            _source.Changed += SettingsChanged;
            _prefs.Changed += Refresh;
            Refresh();
            SetVisible(false);
        }

        /// <summary>Legacy size: width min(320, uiW - 24); height fits the content up to uiH - 60.</summary>
        public void ApplyViewport(HudViewport viewport)
        {
            if (_root == null) return;
            _maxHeight = Mathf.Max(160f, viewport.UiHeight - 60f);
            Fit(HudLayout.SettingsWidth(viewport.UiWidth));
        }

        void Fit(float width)
        {
            _fitting = true;
            try
            {
                _root.sizeDelta = new Vector2(width, _root.sizeDelta.y);
                if (SettingsInk.Enabled)
                {
                    float inside = Mathf.Max(0, width - 2 * CardPadSide);
                    foreach (var row in _inkRows) row.Apply(inside, _source.TextScale);
                    // Preserve the fixed footer and its controls. Only narrow the text's available line.
                    _savedCaption.offsetMax = new Vector2(Mathf.Clamp(inside - 130f - 150f, -130f, 0f), _savedCaption.offsetMax.y);
                }
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
                float height = HeaderHeight + LayoutUtility.GetPreferredHeight(_content) + _footerHeight + 10f;
                _root.sizeDelta = new Vector2(width, Mathf.Min(height, _maxHeight));
                if (_root.gameObject.activeInHierarchy) { RefitLabels(); _cue?.Refresh(); }
            }
            finally { _fitting = false; _fitScale = _source.TextScale; }
        }

        void RefitLabels()
        {
            _root.GetComponentsInChildren(false, _fits);
            for (int i = 0; i < _fits.Count; i++)
                if (_fits[i].FitBox) _fits[i].Refit();
            _fits.Clear();
        }

        void SettingsChanged()
        {
            Refresh();
            if (!_fitting && _root != null && _root.gameObject.activeInHierarchy && !Mathf.Approximately(_source.TextScale, _fitScale))
                Fit(_root.sizeDelta.x);
        }

        public void SetVisible(bool visible)
        {
            if (_root == null) return;
            if (_root.gameObject.activeSelf == visible) return;
            DisarmLeave();
            if (visible)
            {
                var current = EventSystem.current;
                _previousFocus = current != null ? current.currentSelectedGameObject : null;
                _root.gameObject.SetActive(true);
                Fit(_root.sizeDelta.x);
                if (current != null) current.SetSelectedGameObject(_fullscreen != null ? _fullscreen.Button.gameObject : _closeButton.gameObject);
            }
            else
            {
                _root.gameObject.SetActive(false);
                var current = EventSystem.current;
                if (current != null)
                {
                    GameObject restore = _previousFocus != null && _previousFocus.activeInHierarchy ? _previousFocus : null;
                    current.SetSelectedGameObject(restore);
                }
                _previousFocus = null;
            }
        }

        void OnDestroy()
        {
            if (_source != null) _source.Changed -= SettingsChanged;
            if (_prefs != null) _prefs.Changed -= Refresh;
        }

        // ---- rows

        public void SetReplayTutorialAvailable(bool available)
        {
            if (_tutorialRow.gameObject.activeSelf == available) return;
            var events = EventSystem.current;
            var selected = events?.currentSelectedGameObject;
            if (!available && selected != null && selected.transform.IsChildOf(_tutorialRow))
                events.SetSelectedGameObject(_closeButton.gameObject);
            _tutorialHeading.gameObject.SetActive(available);
            _tutorialRow.gameObject.SetActive(available);
            if (IsVisible) Fit(_root.sizeDelta.x);
        }

        RectTransform Heading(string text)
        {
            var theme = UiTheme.Current;
            var row = Row("Heading", 24f);
            var label = HudUi.Label(row, "SectionLabel", text.ToUpperInvariant(), theme.SizeSmall, theme.TextSecondary, TextAlignmentOptions.BottomLeft, true);
            label.characterSpacing = 2f;
            GuidanceInk.Section(row);
            label.rectTransform.offsetMin = new Vector2(0, 3);
            SettingsInk.Section(row, text);
            return row;
        }

        RectTransform Row(string name, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform), typeof(LayoutElement)).transform;
            rect.SetParent(_content, false);
            var layout = rect.GetComponent<LayoutElement>(); layout.minHeight = height; layout.preferredHeight = height;
            return rect;
        }

        RectTransform ControlRow(string label, float height, string note = null)
        {
            var theme = UiTheme.Current;
            var row = Row("SettingRow", height);
            HudUi.Fill(row, "Rule", Tone(theme.Border, .25f)).rectTransform.sizeDelta = Vector2.zero;
            var rule = row.Find("Rule").GetComponent<RectTransform>();
            rule.anchorMin = new Vector2(0, 0); rule.anchorMax = new Vector2(1, 0); rule.sizeDelta = new Vector2(0, 1); rule.anchoredPosition = Vector2.zero;
            var text = HudUi.Label(row, "SettingLabel", label, theme.SizeBody, theme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            if (note == null) text.rectTransform.offsetMax = new Vector2(-150f, 0);
            else
            {
                var stack = row.gameObject.AddComponent<VerticalLayoutGroup>();
                stack.padding = new RectOffset(0, 0, 4, 3); stack.spacing = 0; stack.childAlignment = TextAnchor.UpperLeft;
                stack.childControlWidth = true; stack.childControlHeight = true; stack.childForceExpandWidth = true; stack.childForceExpandHeight = false;
                row.GetComponent<LayoutElement>().preferredHeight = -1f;
                rule.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                HudUi.Unfit(text);
                text.margin = new Vector4(0, 0, SwitchReserve, 0);
                text.gameObject.AddComponent<LayoutElement>().minHeight = 20f;
                var sub = HudUi.Label(row, "SettingNote", note, theme.SizeSmall, theme.TextSecondary, TextAlignmentOptions.TopLeft, wrap: true);
                HudUi.Unfit(sub);
            }
            return row;
        }

        static Color Tone(Color32 c, float a) { return UiTheme.With(c, a); }

        Switch SwitchRow(string label, UnityEngine.Events.UnityAction action, string note = null)
        {
            var theme = UiTheme.Current;
            var row = ControlRow(label, note == null ? RowHeight : 44f, note);
            var rect = note == null ? HudUi.Box(row, "Value", HudAnchor.MiddleRight, 0, 0, 36f, 20f) : HudUi.Box(row, "Value", HudAnchor.TopRight, 0, 4f, 36f, 20f);
            if (note != null) rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var track = HudUi.Surface(rect, theme.SurfaceDisabled, 10f, theme.Border, true);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = track; button.transition = Selectable.Transition.None;
            button.onClick.AddListener(action);
            var mark = SettingsInk.Switch(rect);
            SettingsInk.Focus(button, 10f);
            if (SettingsInk.Enabled && note == null)
            {
                var labelRect = row.Find("SettingLabel") as RectTransform;
                labelRect.offsetMax = new Vector2(-48, labelRect.offsetMax.y);
            }
            var knob = HudUi.Box(rect, "Knob", HudAnchor.MiddleLeft, 3f, 0, 14f, 14f);
            HudUi.Surface(knob, theme.SurfaceRaised, 7f, theme.Border, false);
            return new Switch { Button = button, Track = track, Knob = knob, Mark = mark };
        }

        static void SetSwitch(Switch toggle, bool on)
        {
            if (toggle == null) return;
            var theme = UiTheme.Current;
            toggle.Track.color = on ? theme.Success : theme.SurfaceDisabled;
            if (toggle.Mark != null && toggle.Mark.Kind != (on ? 8 : 9)) toggle.Mark.State(on);
            toggle.Knob.anchoredPosition = new Vector2(on ? 19f : 3f, 0);
        }

        TMP_Text ValueButtonRow(string label, UnityEngine.Events.UnityAction action, out Button button)
        {
            var theme = UiTheme.Current;
            var row = ControlRow(label, RowHeight);
            button = HudUi.Button(row, "Value", " ", HudAnchor.MiddleRight, 0, 0, 140f, 24f, action, theme.SizeSmall, theme.CornerRadiusSmall);
            GuidanceInk.Control(button);
            if (SettingsInk.Enabled) _inkRows.Add(new SettingsInk.RowFit(row, SettingsInk.RowKind.Value, button.transform as RectTransform));
            return button.GetComponentInChildren<TMP_Text>();
        }

        void SliderRow(string label, float min, float max, float initial, UnityEngine.Events.UnityAction<float> changed,
            out Slider slider, out TMP_Text value, string format)
        {
            var theme = UiTheme.Current;
            var row = ControlRow(label, RowHeight);
            value = HudUi.Label(HudUi.Box(row, "ValueBox", HudAnchor.MiddleRight, 0, 0, 40f, 20f), "Value", "", theme.SizeSmall, theme.Accent, TextAlignmentOptions.MidlineRight, true);
            value.transform.parent.name = "ValueBox";
            slider = MakeSlider(row, min, max, initial);
            var localSlider = slider; var localValue = value;
            localSlider.onValueChanged.AddListener(v =>
            {
                if (_refreshing) return;
                changed(v);
                localValue.text = Format(v, format);
            });
            value.text = Format(initial, format);
            SettingsInk.Focus(slider, 4f);
            if (SettingsInk.Enabled) _inkRows.Add(new SettingsInk.RowFit(row, SettingsInk.RowKind.Slider,
                slider.transform as RectTransform, value.transform.parent as RectTransform));
        }

        Slider MakeSlider(Transform parent, float minimum, float maximum, float currentValue)
        {
            var theme = UiTheme.Current;
            var root = HudUi.Box(parent, "Slider", HudAnchor.MiddleRight, 46f, 0, 94f, 20f);
            var slider = root.gameObject.AddComponent<Slider>();
            slider.minValue = minimum; slider.maxValue = maximum; slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            var backgroundRect = MythicUi.Rect(root, "Track", new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, -2), new Vector2(0, 2));
            var background = backgroundRect.gameObject.AddComponent<Image>(); background.color = theme.SurfaceDisabled; background.raycastTarget = false;
            var fillArea = MythicUi.Rect(root, "Fill Area", new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, -2), new Vector2(0, 2));
            var fillRect = MythicUi.Rect(fillArea, "Fill", Vector2.zero, Vector2.one);
            var fill = fillRect.gameObject.AddComponent<Image>(); fill.color = theme.Accent; fill.raycastTarget = false;
            var handleArea = MythicUi.Rect(root, "Handle Slide Area", Vector2.zero, Vector2.one);
            var handleRect = MythicUi.Rect(handleArea, "Handle", new Vector2(0, .1f), new Vector2(0, .9f));
            handleRect.sizeDelta = new Vector2(12, 0);
            var handle = handleRect.gameObject.AddComponent<Image>(); handle.color = theme.TextPrimary; handle.raycastTarget = true;
            if (SettingsInk.Enabled) handleRect.gameObject.AddComponent<SettingsHandle>();
            slider.fillRect = fillRect; slider.handleRect = handleRect; slider.targetGraphic = handle;
            slider.SetValueWithoutNotify(currentValue);
            var colors = slider.colors; colors.normalColor = theme.TextPrimary; colors.highlightedColor = theme.Accent;
            colors.pressedColor = theme.Accent; slider.colors = colors;
            return slider;
        }

        void SegmentedRow(string label)
        {
            var theme = UiTheme.Current;
            var row = ControlRow(label, RowHeight);
            float step = 30f, width = step * UiDisplayPreferences.MinimapScales.Length;
            var group = HudUi.Box(row, "Segments", HudAnchor.MiddleRight, 0, 0, width, 22f);
            for (int i = 0; i < UiDisplayPreferences.MinimapScales.Length; i++)
            {
                float scale = UiDisplayPreferences.MinimapScales[i];
                var button = HudUi.Button(group, "Size" + Mathf.RoundToInt(scale * 100), Mathf.RoundToInt(scale * 100) + "%", HudAnchor.TopLeft, i * step, 0, step, 22f,
                    () => _prefs.SetMinimapScale(scale), 9f, theme.CornerRadiusSmall);
                _minimapSizes.Add(button);
                SettingsInk.Focus(button, theme.CornerRadiusSmall);
            }
            if (SettingsInk.Enabled) _inkRows.Add(new SettingsInk.RowFit(row, SettingsInk.RowKind.Segments, group));
        }

        /// <summary>The footer stands on the card itself, not in the scrolling body: a constant height, inner width equal to a row's.</summary>
        void FooterRow()
        {
            var theme = UiTheme.Current;
            var row = MythicUi.Rect(_root, "Footer", new Vector2(0, 0), new Vector2(1, 0));
            row.pivot = new Vector2(.5f, 0);
            row.offsetMin = new Vector2(CardPadSide, 10f);
            row.offsetMax = new Vector2(-CardPadSide, 10f + _footerHeight);
            var rule = HudUi.Fill(row, "Rule", Tone(theme.Border, .25f)).rectTransform;
            rule.anchorMin = new Vector2(0, 1); rule.anchorMax = new Vector2(1, 1); rule.pivot = new Vector2(.5f, 1);
            rule.sizeDelta = new Vector2(0, 1); rule.anchoredPosition = Vector2.zero;
            _savedCaption = HudUi.Label(HudUi.At(row, "Saved", 0, 8, 150, 14), "Label", "Saved in this browser.", theme.SizeSmall, theme.TextSecondary).rectTransform;
            _reset = HudUi.Button(row, "Reset", "Reset to defaults", HudAnchor.TopRight, 0, 4, 120f, 22f, ResetDisplayOptions, theme.SizeSmall, theme.CornerRadiusSmall);
            GuidanceInk.Control(_reset);
            if (_leave != null)
            {
                _leaveButton = HudUi.Button(row, "Leave", "Leave match", HudAnchor.TopLeft, 0, 34, 140f, 22f, LeaveClicked, theme.SizeSmall, theme.CornerRadiusSmall);
                GuidanceInk.Control(_leaveButton);
            }
        }

        // ---- behaviour

        void LeaveClicked()
        {
            if (Time.unscaledTime > _leaveArmedUntil) { _leaveArmedUntil = Time.unscaledTime + 3f; SetLeaveLabel("Click again to leave"); return; }
            DisarmLeave(); SetVisible(false); _leave();
        }

        void DisarmLeave() { _leaveArmedUntil = -1f; SetLeaveLabel("Leave match"); }

        void SetLeaveLabel(string text)
        {
            var label = _leaveButton != null ? _leaveButton.GetComponentInChildren<TMP_Text>() : null;
            if (label == null) return;
            label.text = text;
            if (SettingsInk.Enabled && label.gameObject.activeInHierarchy)
                label.GetComponent<MythicTextScale>()?.Refit();
        }

        void ToggleMapMode()
        {
            bool next = !_prefs.MapToggle;
            if (_map != null) _map.SetToggleMode(next);
            _prefs.SetMapToggle(next);
        }
        void ToggleRoute()
        {
            bool next = !_prefs.ShowRoute;
            if (_map != null) _map.SetShowRoute(next);
            _prefs.SetShowRoute(next);
        }
        void ResetDisplayOptions()
        {
            _prefs.ResetDefaults();
            if (_map != null) { _map.SetToggleMode(_prefs.MapToggle); _map.SetShowRoute(_prefs.ShowRoute); }
        }
        void CloseByUser()
        {
            SetVisible(false);
            if (_close != null) _close();
        }

        void Refresh()
        {
            if (!_initialized) return;
            _refreshing = true;
            SetSwitch(_fullscreen, Screen.fullScreen);
            SetSwitch(_motion, _source.ReducedMotion);
            SetSwitch(_fps, _prefs.ShowFps);
            SetSwitch(_ping, _prefs.ShowPing);
            SetSwitch(_route, _prefs.ShowRoute);
            SetSwitch(_mapMode, _prefs.MapToggle);
            SetSwitch(_quickCast, _prefs.QuickCast);
            if (_qualityValue != null) _qualityValue.text = QualityLabel();
            for (int i = 0; i < _minimapSizes.Count; i++)
            {
                bool selected = Mathf.Approximately(UiDisplayPreferences.MinimapScales[i], _prefs.MinimapScale);
                var theme = UiTheme.Current;
                HudUi.ApplyColors(_minimapSizes[i], selected ? theme.Success : theme.SurfaceRaised);
                var text = _minimapSizes[i].GetComponentInChildren<TMP_Text>(); if (text != null) text.color = selected ? theme.SurfaceRaised : theme.TextPrimary;
            }
            SetSlider(_textScale, _textScaleValue, _source.TextScale, "0.00×");
            SetSlider(_music, _musicValue, _source.MusicVolume, "0%");
            SetSlider(_ambience, _ambienceValue, _source.AmbienceVolume, "0%");
            SetSlider(_sfx, _sfxValue, _source.SfxVolume, "0%");
            _refreshing = false;
        }

        string QualityLabel()
        {
            string mode = _source.QualityMode == ShowcaseQualityMode.Adaptive ? "Adaptive" : "Manual";
            return mode + " · " + _source.EffectiveQuality;
        }
        static void SetSlider(Slider slider, TMP_Text value, float current, string format)
        {
            if (slider == null) return;
            slider.SetValueWithoutNotify(current);
            if (value != null) value.text = Format(current, format);
        }
        static string Format(float value, string format)
        {
            return format == "0%" ? Mathf.RoundToInt(value * 100f) + "%" : value.ToString(format);
        }
    }
}
