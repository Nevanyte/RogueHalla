using System;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>
    /// The launch screen in the legacy arrangement (docs/rework/LEGACY_LAYOUT.md section 15): a docked menu panel on the left (callsign and
    /// Load, the record, the faction picker, Start Run and Training, the status line) over the walkable hub room, which fills the space to
    /// its right. A wordmark sits above the room. Everything is built in HUD units inside its own <see cref="HudStage"/>, so the numbers
    /// here are legacy CSS px at any window size. This view holds no account or launch logic: it raises events and shows what it is told.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LaunchScreenView : MonoBehaviour
    {
        // Panel metrics (HUD units).
        public const float PanelX = 12f, PanelY = 12f, PanelW = 330f, PanelH = 640f, Pad = 14f, Inner = PanelW - 2f * Pad;
        public const float Gutter = 12f, HeroH = 104f;
        const float SplitPlayWidth = 190f;
        const float ToggleW = 136f, ToggleShortW = 76f, ToggleH = 34f, WordmarkW = 600f, DimScrim = .60f, OpenScrim = .06f;
        // A stage too short for the full panel (with its tallest record card) rearranges it: everything a run needs comes first and
        // fits the window; the record and the links scroll below. Positions are the only change, so every control stays the same object.
        internal const float CompactBelow = PanelH + 50f + 2f * PanelY;
        const float CompactH = 532f, CompactCardH = 38f, MaskSlack = 64f;
        internal const string FirstRunCallsignHint = "Choose a callsign.\nThen select Start Run.";

        public RectTransform Root { get; private set; }
        public RectTransform Stage { get; private set; }
        public RectTransform Panel { get; private set; }
        public HudStage StageScaler { get; private set; }
        public HubAtriumView Atrium { get; private set; }
        /// <summary>The chosen champion's picture. It shares its place with the hall; one of the two shows.</summary>
        public ChampionSplash Splash { get; private set; }
        public bool HallOpen { get; private set; }
        public Button HallToggle { get; private set; }
        public TMP_InputField Callsign { get; private set; }
        public Button Load { get; private set; }
        public Button Profile { get; private set; }
        public Button Resume { get; private set; }
        public Button Guide { get; private set; }
        public Button SignIn { get; private set; }
        public Button Play { get; private set; }
        public Button Training { get; private set; }
        public Button[] Houses { get; private set; }
        public TMP_Text Reason { get; private set; }
        public TMP_Text Status { get; private set; }
        public TMP_Text RecordText { get; private set; }
        public TMP_Text PlayLabel { get; private set; }
        public TMP_Text TrainingLabel { get; private set; }
        public RectTransform HeroBlock { get; private set; }

        public Action LoadRequested, HelpRequested, ProfileRequested, ResumeRequested, GuideRequested, SignInRequested, PlayRequested, TrainingRequested, CancelRequested;
        public Action<int> FactionChosen;

        Image _veil, _scrim, _playIcon;
        RawImage _shade;
        bool _narrow;
        TMP_Text _toggleLabel;
        TMP_Text _recordBig, _recordSmall, _recordCaption;
        RectTransform _recordCard;
        VictoryCoin _victoryCoin;
        float _recordExtra, _recordScale = 1f;
        bool _hasAccount;
        /// <summary>A placed child: its top in the full panel and in the compact one, and whether a taller record card pushes it down.</summary>
        readonly System.Collections.Generic.List<(RectTransform item, float top, float compactTop, bool follows)> _rows =
            new System.Collections.Generic.List<(RectTransform, float, float, bool)>();
        /// <summary>Labels held at the screen-pixel floor, with the minimum they had before.</summary>
        readonly System.Collections.Generic.Dictionary<MythicTextScale, float> _floored =
            new System.Collections.Generic.Dictionary<MythicTextScale, float>();
        ScrollRect _scroll;
        RectMask2D _mask;
        bool _compact;
        GameObject _followed;
        Image[] _houseRule, _houseCheck;
        int _house = 4;
        bool _cancelMode;
        HudViewport _viewport;

        /// <summary>The veil fades the vista in: 1 = fully covers the backdrop, 0 = gone. The scrim above it always dims the vista so panels stay readable.</summary>
        public void SetVeil(float amount)
        {
            if (_veil == null) return;
            var c = _veil.color; c.a = Mathf.Clamp01(amount); _veil.color = c;
        }

        public void Build(RectTransform menuRoot)
        {
            var theme = UiTheme.Current;
            Root = menuRoot;
            _veil = Fill(menuRoot, "Veil", UiTheme.With(theme.SurfaceSunken, 1f));
            _scrim = Fill(menuRoot, "Scrim", UiTheme.With(theme.Scrim, DimScrim));
            _shade = SideShade(menuRoot, UiTheme.With(theme.OutlineDark, .80f));
            TopShade(menuRoot, "TopShade", .62f, UiTheme.With(theme.OutlineDark, .85f));
            var stage = new GameObject("LaunchStage", typeof(RectTransform), typeof(HudStage));
            stage.transform.SetParent(menuRoot, false);
            Stage = (RectTransform)stage.transform;
            StageScaler = stage.GetComponent<HudStage>();
            BuildHero(theme);
            // The panel is built first so keyboard order reads callsign, record, faction, actions, then the room's stations.
            BuildPanel(theme);
            Atrium = gameObject.AddComponent<HubAtriumView>();
            Atrium.Initialize(Stage, null);
            Atrium.SetFaction(_house);
            Splash = gameObject.AddComponent<ChampionSplash>();
            Splash.Initialize(Stage);
            Splash.SetFaction(_house);
            // The picture lies under the wordmark, the panel and the hall.
            Splash.Frame.SetAsFirstSibling();
            HallToggle = LaunchUi.Button(Stage, "HallToggle", 0, 0, ToggleW, ToggleH, LaunchUi.Look.Raised, () => { HallOpen = !HallOpen; ShowArea(true); });
            HubPaint.Control(HallToggle);
            _toggleLabel = LaunchUi.Text(HallToggle.transform, "Label", 0, 0, ToggleW, ToggleH, LaunchCopy.OpenHall, 12.5f, theme.TextPrimary, TextAlignmentOptions.Center, true);
            ShowArea(false);
            StageScaler.ViewportChanged += ApplyViewport;
            StageScaler.Relayout();
        }

        static Texture2D _ramp;
        /// <summary>A dark gradient laid over the top of the vista so the wordmark reads on any region: opaque at the top edge, fading to nothing (generated, tinted by the Image colour).</summary>
        static void TopShade(Transform parent, string name, float fromFraction, Color color)
        {
            if (_ramp == null)
            {
                _ramp = new Texture2D(1, 64, TextureFormat.RGBA32, false) { name = "Launch shade ramp", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color32[64];
                for (int i = 0; i < 64; i++) { float t = i / 63f; px[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * t * t)); }
                _ramp.SetPixels32(px); _ramp.Apply(false, true); // row 0 is the bottom: transparent; the last row is the top: opaque
            }
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0, fromFraction); rect.anchorMax = new Vector2(1, 1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var raw = rect.gameObject.AddComponent<RawImage>(); raw.texture = _ramp; raw.color = color; raw.raycastTarget = false;
        }

        /// <summary>The same gradient from the left edge, behind the panel, for the time the landscape is not dimmed.</summary>
        static RawImage SideShade(Transform parent, Color color)
        {
            TopShade(parent, "SideShade", 0f, color);
            var rect = (RectTransform)parent.GetChild(parent.childCount - 1);
            // Turned a quarter, so its opaque edge is on the left.
            var raw = rect.GetComponent<RawImage>(); raw.enabled = false;
            rect.anchorMin = Vector2.zero; rect.anchorMax = new Vector2(.42f, 1);
            raw.gameObject.AddComponent<QuarterTurn>();
            return raw;
        }

        static Image Fill(Transform parent, string name, Color color)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = rect.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = true;
            return image;
        }

        void BuildHero(UiTheme theme)
        {
            // The wordmark: Cinzel, gold, with a soft dark echo behind it so it reads over any region.
            HeroBlock = HudUi.Box(Stage, "Wordmark", HudAnchor.TopLeft, 0, 0, 600f, HeroH);
            var echo = LaunchUi.Text(HeroBlock, "WordmarkShadow", 2f, 16f, 596f, 62f, "ROGUEHALLA", 54f, UiTheme.With(theme.OutlineDark, .55f), TextAlignmentOptions.Center, true, UiFontRole.Display);
            echo.characterSpacing = 8f;
            var title = LaunchUi.Text(HeroBlock, "WordmarkText", 0f, 14f, 596f, 62f, "ROGUEHALLA", 54f, theme.Accent, TextAlignmentOptions.Center, true, UiFontRole.Display);
            title.characterSpacing = 8f;
            LaunchUi.Bar(HeroBlock, "WordmarkRuleLeft", 150f, 83f, 130f, 2f, UiTheme.With(theme.Accent, .75f));
            LaunchUi.Bar(HeroBlock, "WordmarkRuleRight", 320f, 83f, 130f, 2f, UiTheme.With(theme.Accent, .75f));
            LaunchUi.Shape(HeroBlock, "WordmarkJewel", MapGlyph.Diamond, 292f, 76f, 16f, theme.Accent);
            LaunchUi.Text(HeroBlock, "Tagline", 0f, 86f, 600f, 18f, LaunchCopy.Tagline, 14f, theme.TextPrimary, TextAlignmentOptions.Center);
        }

        void BuildPanel(UiTheme theme)
        {
            var holder = HudUi.Box(Stage, "LaunchScroll", HudAnchor.TopLeft, PanelX, PanelY, PanelW, PanelH);
            Panel = HudUi.Box(holder, "LaunchPanel", HudAnchor.TopLeft, 0, 0, PanelW, PanelH);
            _mask = holder.gameObject.AddComponent<RectMask2D>();
            _scroll = holder.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = holder; _scroll.content = Panel; _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped; _scroll.scrollSensitivity = 36f;
            _scroll.enabled = false;
            HudUi.Surface(Panel, UiTheme.With(theme.Surface, .90f), theme.CornerRadiusLarge, theme.Border, true, true);
            HubPaint.Wash(Panel, "screen:plate.profile");

            float y = 14f;
            int placed = Panel.childCount;
            // Records the children added since the last call, which keep their offsets within the section.
            void Section(float top, float compactTop, bool follows = false)
            {
                for (; placed < Panel.childCount; placed++)
                    if (Panel.GetChild(placed) is RectTransform child)
                    {
                        float own = -child.anchoredPosition.y;
                        _rows.Add((child, own, own - top + compactTop, follows));
                    }
            }
            LaunchUi.Text(Panel, "CallsignLabel", Pad, y, Inner, 14f, "CALLSIGN", 11f, theme.TextSecondary, TextAlignmentOptions.MidlineLeft, true).characterSpacing = 1.5f;
            y += 18f;
            Callsign = LaunchUi.Input(Panel, "Nickname", "", "type a name to play as", Pad, y, 232f, 36f, 16);
            Load = LaunchUi.Button(Panel, "LoadProfile", Pad + 240f, y, Inner - 240f, 36f, LaunchUi.Look.Raised, () => LoadRequested?.Invoke());
            HubPaint.Control(Load);
            LaunchUi.Text(Load.transform, "Label", 0, 0, Inner - 240f, 36f, "LOAD", 13f, theme.TextPrimary, TextAlignmentOptions.Center, true);
            Section(14f, 8f);
            y += 46f;

            BuildRecord(theme, y);
            Section(y, 364f);
            y += 64f;

            Profile = Pill(Panel, "OpenProfileRecords", Pad, y, 172f, "PROFILE & RECORDS", LaunchIcon.Profile, () => ProfileRequested?.Invoke());
            Resume = Pill(Panel, "ResumeRun", Pad + 180f, y, Inner - 180f, "RESUME…", LaunchIcon.Resume, () => ResumeRequested?.Invoke());
            Section(y, 424f, true);
            y += 42f;

            LaunchUi.Text(Panel, "FactionLabel", Pad, y, Inner, 14f, "CHOOSE YOUR FACTION", 11f, theme.TextSecondary, TextAlignmentOptions.MidlineLeft, true).characterSpacing = 1.5f;
            Section(y, 62f, true);
            y += 18f;
            Houses = new Button[5]; _houseRule = new Image[5]; _houseCheck = new Image[5];
            for (int i = 0; i < 5; i++) { BuildHouseCard(theme, i, y + i * 52f); Section(y + i * 52f, 78f + i * 40f, true); }
            y += 5 * 52f + 4f;

            Play = LaunchUi.Button(Panel, "Join", Pad, y, SplitPlayWidth, 48f, LaunchUi.Look.Primary, () => { if (!_cancelMode) PlayRequested?.Invoke(); });
            HubPaint.Control(Play, true);
            _playIcon = LaunchUi.Icon(Play.transform, "PlayIcon", LaunchIcon.Play, 16f, 14f, 20f, theme.OutlineDark);
            PlayLabel = LaunchUi.Text(Play.transform, "Label", 44f, 0f, 140f, 48f, "START RUN", 17f, theme.OutlineDark, TextAlignmentOptions.MidlineLeft, true, UiFontRole.Display);
            PlayLabel.characterSpacing = 1.5f;
            Training = LaunchUi.Button(Panel, "JoinTraining", Pad + 198f, y, Inner - 198f, 48f, LaunchUi.Look.Raised, () => { if (_cancelMode) CancelRequested?.Invoke(); else TrainingRequested?.Invoke(); });
            HubPaint.Control(Training);
            Training.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            TrainingLabel = LaunchUi.Text(Training.transform, "Label", 0, 0, Inner - 198f, 48f, "TRAINING", 13f, theme.TextPrimary, TextAlignmentOptions.Center, true);
            Section(y, 280f, true);
            y += 56f;

            Reason = LaunchUi.Text(Panel, "LaunchAvailability", Pad, y, Inner, 34f, "", 12f, theme.TextSecondary, TextAlignmentOptions.TopLeft, false, UiFontRole.Body, true);
            Status = LaunchUi.Text(Panel, "AccountStatus", Pad, y, Inner, 34f, "", 12f, theme.Warning, TextAlignmentOptions.TopLeft, false, UiFontRole.Body, true);
            Section(y, 330f, true);
            y += 40f;

            Guide = Pill(Panel, "OpenGuide", Pad, y, 196f, "CHAMPIONS & WEAPONS", LaunchIcon.Guide, () => GuideRequested?.Invoke(), 11.5f);
            SignIn = Pill(Panel, "SignInOptions", Pad + 204f, y, Inner - 204f, "SIGN-IN", LaunchIcon.Key, () => SignInRequested?.Invoke(), 11.5f);
            Section(y, 460f, true);
            // Attribution (CC BY and licence notices ship under Licenses/ in the build): a quiet link under the last row.
            // New players: the controls and run basics (the H guide) sit beside the credits link on the last row.
            float half = (Inner - 8f) * .5f;
            HowToPlay = LaunchUi.Button(Panel, "HowToPlay", Pad, 600f, half, 28f, LaunchUi.Look.Quiet, () => HelpRequested?.Invoke());
            HubPaint.Control(HowToPlay);
            LaunchUi.Text(HowToPlay.transform, "Label", 0f, 0f, half, 28f, "How to play · H", 11.5f, theme.Accent, TextAlignmentOptions.Center, true, UiFontRole.Body, true);
            Credits = LaunchUi.Button(Panel, "CreditsAndLicences", Pad + half + 8f, 600f, half, 28f, LaunchUi.Look.Quiet, () => OpenCredits());
            HubPaint.Control(Credits);
            LaunchUi.Text(Credits.transform, "Label", 0f, 0f, half, 28f, "Credits and licences", 11f, theme.TextSecondary, TextAlignmentOptions.Center, false, UiFontRole.Body, true);
            Section(600f, 496f, true);
            SetFaction(_house);
            if (HubPaint.Enabled)
            {
                RefreshRecordFit(ShowcaseSettings.Current != null ? ShowcaseSettings.Current.TextScale : 1f);
            }
        }

        public Button Credits { get; private set; }
        public Button HowToPlay { get; private set; }
        public const string CreditsPath = "Licenses/index.html";
        /// <summary>The credits file next to the page (relative to the page address); the plain relative path when there is no page (Editor).</summary>
        public static string CreditsUrl(string pageUrl)
        {
            Uri page; if (string.IsNullOrEmpty(pageUrl) || !Uri.TryCreate(pageUrl, UriKind.Absolute, out page)) return CreditsPath;
            return new Uri(page, CreditsPath).ToString();
        }
        static void OpenCredits() { Application.OpenURL(CreditsUrl(Application.absoluteURL)); }

        void BuildRecord(UiTheme theme, float y)
        {
            var card = _recordCard = HudUi.At(Panel, "RecordCard", Pad, y, Inner, 56f);
            HudUi.Surface(card, theme.SurfaceSunken, theme.CornerRadius, theme.Border, false, false);
            HubPaint.Card(card);
            _recordCaption = LaunchUi.Text(card, "RecordCaption", 10f, 6f, 150f, 14f, "GLORIOUS VICTORY", 10f, theme.TextSecondary, TextAlignmentOptions.MidlineLeft, true);
            _recordCaption.characterSpacing = 1f;
            _recordBig = LaunchUi.Text(card, "RecordBalance", 10f, 18f, 130f, 34f, "", 28f, theme.Accent, TextAlignmentOptions.MidlineLeft, true, UiFontRole.Display);
            _recordSmall = LaunchUi.Text(card, "RecordDetail", 120f, 10f, Inner - 130f, 40f, "", 12f, theme.TextSecondary, TextAlignmentOptions.MidlineRight, false, UiFontRole.Body, true);
            RecordText = LaunchUi.Text(card, "ProfileSummary", 10f, 2f, Inner - 20f, 52f, "", 19f, theme.TextPrimary, TextAlignmentOptions.MidlineLeft, false, UiFontRole.Body, true);
            // Measure against the card's real text area; the shared label helper adds room for single-line overflow.
            RecordText.rectTransform.offsetMin = RecordText.rectTransform.offsetMax = Vector2.zero;
            // Even at the smallest HUD scale, keep the first instruction at readable body size.
            RecordText.GetComponent<MythicTextScale>().MinSize = 15f / HudLayout.ScaleMin;
            if (HubPaint.Enabled)
            {
                RecordText.margin = new Vector4(0f, 0f, 0f, -.2f);
                _recordCaption.color = new Color32(255, 240, 205, 255);
                _recordSmall.color = new Color32(209, 221, 217, 255);
                _recordSmall.alignment = TextAlignmentOptions.MidlineLeft;
                _recordBig.alignment = TextAlignmentOptions.MidlineRight;
                _victoryCoin = HudUi.At(card, "VictoryCoin", 8, 6, 26, 26).gameObject.AddComponent<VictoryCoin>();
                _victoryCoin.raycastTarget = false;
                _victoryCoin.gameObject.SetActive(false);
            }
        }

        Button Pill(Transform parent, string name, float x, float y, float w, string label, LaunchIcon icon, Action click, float size = 12f)
        {
            var theme = UiTheme.Current;
            var button = LaunchUi.Button(parent, name, x, y, w, 32f, LaunchUi.Look.Raised, () => click());
            HubPaint.Control(button);
            var paintedIcon = LaunchUi.Icon(button.transform, "Icon", icon, 8f, 6f, 20f, theme.Accent);
            HubPaint.LaunchMark(paintedIcon, icon);
            LaunchUi.Text(button.transform, "Label", 32f, 0f, w - 36f, 32f, label, size, theme.TextPrimary, TextAlignmentOptions.MidlineLeft, true);
            return button;
        }

        void BuildHouseCard(UiTheme theme, int index, float y)
        {
            var house = LaunchCopy.Houses[index];
            int captured = index;
            var card = LaunchUi.Button(Panel, "Faction" + house.Name, Pad, y, Inner, 48f, LaunchUi.Look.Raised, () => { SetFaction(captured); FactionChosen?.Invoke(captured); });
            HubPaint.Control(card);
            Houses[index] = card;
            Color faction = theme.FactionColor(index);
            _houseRule[index] = LaunchUi.Bar(card.transform, "Rule", 7f, 9f, 4f, 30f, faction);
            var face = LaunchUi.Shape(card.transform, "Shape", house.Shape, 15f, 6f, 36f, faction);
            var portrait = HubPaint.Portrait(index);
            if (portrait != null)
            {
                face.sprite = portrait;
                face.color = Color.white;
            }
            LaunchUi.Text(card.transform, "Name", 56f, 5f, HubPaint.Enabled ? 87f : 110f, 22f, house.Name, 15f, theme.TextPrimary, TextAlignmentOptions.MidlineLeft, true);
            LaunchUi.Text(card.transform, "Region", 56f, HubPaint.Enabled ? 27f : 25f, 130f, 18f, house.Region, 11.5f, theme.TextSecondary);
            _houseCheck[index] = LaunchUi.Icon(card.transform, "Selected", LaunchIcon.Check, 146f, 7f, 14f, theme.Accent);
            var pill = HudUi.At(card.transform, "WeaponPill", Inner - 104f, 12f, 96f, 24f);
            HudUi.Surface(pill, theme.SurfaceSunken, 12f, theme.Border, false, false);
            var weaponIcon = LaunchUi.Weapon(pill, "WeaponIcon", house.WeaponGlyph, 8f, 4f, 16f, MythicUi.GlyphColor(house.WeaponGlyph));
            HubPaint.PaintIcon(weaponIcon, HubPaint.HouseWeapon(index));
            LaunchUi.Text(pill, "Weapon", 28f, 0f, 66f, 24f, house.Weapon, 12f, theme.TextPrimary, TextAlignmentOptions.MidlineLeft);
        }

        // ---------------------------------------------------------------- state

        public int Faction { get { return _house; } }

        public void SetFaction(int faction)
        {
            _house = Mathf.Clamp(faction, 0, 4);
            var theme = UiTheme.Current;
            if (Houses == null) return;
            for (int i = 0; i < Houses.Length; i++)
            {
                bool selected = i == _house;
                var colors = Houses[i].colors; colors.normalColor = selected ? theme.SurfaceSelected : theme.SurfaceRaised; Houses[i].colors = colors;
                HudUi.SetFrame((RectTransform)Houses[i].transform, selected ? theme.BorderStrong : theme.Border);
                HubPaint.Selection(Houses[i], selected, true);
                _houseCheck[i].enabled = selected;
            }
            Atrium?.SetFaction(_house);
            if (Splash) Splash.SetFaction(_house);
        }

        void LabelToggle()
        {
            string label = _narrow ? HallOpen ? LaunchCopy.CloseHallShort : LaunchCopy.OpenHallShort : HallOpen ? LaunchCopy.CloseHall : LaunchCopy.OpenHall;
            if (_toggleLabel.text != label) _toggleLabel.text = label;
        }

        /// <summary>Shows what stands right of the panel, the champion or the hall, or clears it for a hub panel.</summary>
        public void ShowArea(bool shown)
        {
            bool splash = shown && !HallOpen;
            Atrium.SetVisible(shown && HallOpen);
            if (Splash.IsVisible != splash) Splash.SetVisible(splash);
            if (HallToggle.gameObject.activeSelf != shown) HallToggle.gameObject.SetActive(shown);
            LabelToggle();
            // The landscape is part of the champion's picture. Under the hall or a hub panel it stays dim.
            var scrim = _scrim.color; scrim.a = splash ? OpenScrim : DimScrim;
            if (_scrim.color != scrim) _scrim.color = scrim;
            if (_shade.enabled != splash) _shade.enabled = splash;
        }

        /// <summary>Shows a loaded profile in the record card.</summary>
        public void SetRecord(string balance, string detail)
        {
            RecordText.text = ""; _recordCaption.gameObject.SetActive(true);
            _recordBig.text = balance; _recordSmall.text = detail;
            _hasAccount = true;
            RefreshRecordFit(_recordScale);
        }

        /// <summary>No profile: the card explains what to do instead.</summary>
        public void SetRecordEmpty(string hint)
        {
            _recordBig.text = ""; _recordSmall.text = ""; _recordCaption.gameObject.SetActive(false);
            _hasAccount = false;
            RecordText.text = hint;
            RefreshRecordFit(_recordScale);
            RecordText.GetComponent<MythicTextScale>().Refit();
        }

        /// <summary>
        /// Start Run's state: a label and whether it is usable. While a launch is connecting the Training slot becomes a Cancel button
        /// (and stays clickable even though the rest of the menu is locked).
        /// </summary>
        public void SetPlay(string label, bool interactable, bool connecting, bool trainingOffered = true, bool trainingReady = true)
        {
            if (PlayLabel.text != label) PlayLabel.text = label;
            Play.interactable = interactable && !connecting;
            var theme = UiTheme.Current;
            // The primary fill carries dark ink; when it is disabled the fill goes slate, so the ink flips to the light secondary tone.
            Color ink = Play.interactable ? (Color)theme.OutlineDark : theme.TextSecondary;
            PlayLabel.color = ink; _playIcon.color = ink;
            _cancelMode = connecting;
            string training = connecting ? "CANCEL" : "TRAINING";
            if (TrainingLabel.text != training) TrainingLabel.text = training;
            Training.interactable = connecting || (trainingOffered && trainingReady);
            TrainingLabel.color = Training.interactable ? (Color)theme.TextPrimary : theme.TextSecondary;

            bool secondaryVisible = connecting || trainingOffered;
            if (Training.gameObject.activeSelf == secondaryVisible) return;
            var events = EventSystem.current;
            bool secondaryHadFocus = events != null && events.currentSelectedGameObject == Training.gameObject;
            Training.gameObject.SetActive(secondaryVisible);
            if (secondaryHadFocus && !secondaryVisible)
                events.SetSelectedGameObject(Play.IsInteractable() ? Play.gameObject : null);
            float playWidth = secondaryVisible ? SplitPlayWidth : Inner;
            ((RectTransform)Play.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, playWidth);
            float offset = (playWidth - SplitPlayWidth) * .5f;
            _playIcon.rectTransform.anchoredPosition = new Vector2(16f + offset, -14f);
            ((RectTransform)PlayLabel.transform.parent).anchoredPosition = new Vector2(44f + offset, 0f);
        }

        /// <summary>Shows one explanatory line under the actions: a status (account or launch problem) wins over the availability reason.</summary>
        public void SetMessages(string status, string reason)
        {
            bool hasStatus = !string.IsNullOrEmpty(status);
            if (Status.text != (status ?? "")) Status.text = status ?? "";
            string r = hasStatus ? "" : reason ?? "";
            if (Reason.text != r) Reason.text = r;
        }

        // ---------------------------------------------------------------- layout

        // Keep the first-run card compact. When a record is present, totals use a
        // full-width line. Every width and position comes from the original layout.
        public void RefreshRecordFit(float scale)
        {
            _recordScale = scale;
            if (!HubPaint.Enabled || !_recordCard || !_victoryCoin) return;
            bool large = scale > 1.15f;
            float extra = _hasAccount ? (large ? 50f : 28f) : 0;
            _recordExtra = extra;
            _recordCard.sizeDelta = new Vector2(Inner, 56f + extra);
            _victoryCoin.gameObject.SetActive(_hasAccount);
            if (_hasAccount)
            {
                void Place(TMP_Text text, float x, float y, float w, float h)
                {
                    HudUi.Place((RectTransform)text.transform.parent, HudAnchor.TopLeft, x, y, w, h);
                    text.GetComponent<MythicTextScale>().Refit();
                }
                HudUi.Place(_victoryCoin.rectTransform, HudAnchor.TopLeft, 8, large ? 10 : 6, 26, 26);
                _recordCaption.text = large ? "GLORIOUS\nVICTORY" : "GLORIOUS VICTORY";
                Place(_recordCaption, 39f, large ? 5f : 4f, 114f, large ? 36f : 30f);
                Place(_recordBig, large ? 142f : 155f, 4f, Inner - (large ? 160f : 173f), large ? 39f : 30f);
                Place(_recordSmall, 12f, large ? 44f : 36f, Inner - 24f, large ? 56f : 42f);
            }
            PlaceRows();
            if (_viewport.UiHeight > 0f) ApplyViewport(_viewport);
        }

        public void ApplyViewport(HudViewport viewport)
        {
            _viewport = viewport;
            float x0 = PanelX + PanelW + Gutter;
            float width = Mathf.Max(300f, viewport.UiWidth - x0 - Gutter);
            float titleScale = 1f;
            // The hall button stands in the wordmark's row. A narrow window gives it a short word and moves the wordmark over.
            _narrow = width < WordmarkW + 2f * (ToggleW + Gutter);
            float toggle = _narrow ? ToggleShortW : ToggleW, hero = _narrow ? width - toggle - Gutter : width;
            _compact = viewport.UiHeight < CompactBelow;
            PlaceRows();
            if (HubPaint.Enabled)
            {
                titleScale = Mathf.Min(1f, hero / WordmarkW);
                HeroBlock.localScale = new Vector3(titleScale, titleScale, 1);
            }
            HudUi.Place(HeroBlock, HudAnchor.TopLeft, x0 + (hero - WordmarkW * titleScale) * .5f, 14f, 600f, HeroH);
            float top = 14f + HeroH + 2f;
            if (viewport.Scale > 0f) Atrium.TextFloor = MapMarkScale.MinLabelPx / viewport.Scale;
            Atrium.ApplyArea(x0, top, width, Mathf.Max(300f, viewport.UiHeight - top - Gutter));
            Splash.PixelsPerUnit = StageScaler.PixelsPerUnit;
            Splash.ApplyArea(x0, top - 6f, width, Mathf.Max(300f, viewport.UiHeight - top + 6f));
            Splash.SetBleed(top - 6f, Gutter);
            Splash.SetMotto(new Vector2(hero * .5f, top - 6f - (14f + 95f * titleScale)), 170f * titleScale);
            HudUi.Place((RectTransform)HallToggle.transform, HudAnchor.TopRight, Gutter + 2f, 16f, toggle, ToggleH);
            HudUi.Place((RectTransform)_toggleLabel.transform.parent, HudAnchor.TopLeft, 0, 0, toggle, ToggleH);
            LabelToggle();
            FloorText(viewport.Scale);
        }

        /// <summary>Puts the panel's children at their full or compact positions and sizes the panel and its viewport.</summary>
        void PlaceRows()
        {
            foreach (var row in _rows)
            {
                if (!row.item) continue;
                var at = row.item.anchoredPosition;
                row.item.anchoredPosition = new Vector2(at.x, -((_compact ? row.compactTop : row.top) + (row.follows ? _recordExtra : 0f)));
            }
            if (Houses != null)
                for (int i = 0; i < Houses.Length; i++) ShapeHouseCard((RectTransform)Houses[i].transform);
            float height = (_compact ? CompactH : PanelH) + _recordExtra;
            Panel.sizeDelta = new Vector2(PanelW, height);
            // The viewport reaches the window's foot, so what is scrolled out of it is out of the window too.
            ((RectTransform)Panel.parent).sizeDelta = new Vector2(PanelW, _compact ? Mathf.Min(height, _viewport.UiHeight - PanelY) : height);
            // The mask stays on: switching a RectMask2D off leaves what it had culled undrawn. A full-size panel pushes its edges out
            // past every shadow and focus ring instead.
            _mask.padding = _compact ? Vector4.zero : new Vector4(-MaskSlack, -MaskSlack, -MaskSlack, -MaskSlack);
            _scroll.enabled = _compact;
            if (!_compact) Panel.anchoredPosition = Vector2.zero;
        }

        void ShapeHouseCard(RectTransform card)
        {
            card.sizeDelta = new Vector2(Inner, _compact ? CompactCardH : 48f);
            void Top(string child, float full, float compact)
            {
                if (!(card.Find(child) is RectTransform item)) return;
                item.anchoredPosition = new Vector2(item.anchoredPosition.x, -(_compact ? compact : full));
            }
            Top("Rule", 9f, 4f);
            Top("Shape", 6f, 1f);
            Top("NameBox", 5f, 0f);
            Top("RegionBox", HubPaint.Enabled ? 27f : 25f, 19f);
            Top("Selected", 7f, 3f);
            Top("WeaponPill", 12f, 7f);
        }

        /// <summary>The lobby's one size rule: no label is drawn under <see cref="MapMarkScale.MinLabelPx"/>, whatever the window.</summary>
        void FloorText(float pixelsPerUnit)
        {
            // A canvas that is not laid out yet has no scale; there is no window to read in, and a size worked out from it is not a number.
            if (!(pixelsPerUnit > 0f) || !(Stage.lossyScale.y > 0f)) return;
            foreach (var fit in Stage.GetComponentsInChildren<MythicTextScale>(true))
            {
                var label = fit.GetComponent<TMP_Text>();
                if (label == null || Atrium.OwnsFloor(label)) continue;
                float own = label.transform.lossyScale.y / Stage.lossyScale.y;
                float floor = MapMarkScale.MinLabelPx / (pixelsPerUnit * Mathf.Max(.01f, own)) + .01f;
                bool held = _floored.TryGetValue(fit, out float before);
                // A full-size window leaves a label that already reads exactly as it was.
                if (!held && pixelsPerUnit >= 1f && label.fontSize >= floor) continue;
                if (!held) _floored.Add(fit, before = fit.MinSize);
                fit.MinSize = Mathf.Max(before, floor);
                fit.Refit();
            }
        }

        /// <summary>Keyboard focus on a control scrolled out of the compact panel brings it into view.</summary>
        void LateUpdate()
        {
            Splash.Draw(Time.unscaledTime, UiMotion.Reduced);
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == _followed) return;
            _followed = selected;
            if (!_compact || selected == null || !selected.transform.IsChildOf(Panel)) return;
            var view = (RectTransform)Panel.parent;
            var box = RectTransformUtility.CalculateRelativeRectTransformBounds(view, selected.transform);
            float move = box.min.y < view.rect.yMin ? view.rect.yMin - box.min.y : box.max.y > view.rect.yMax ? view.rect.yMax - box.max.y : 0f;
            if (move != 0f) Panel.anchoredPosition += new Vector2(0f, move);
        }
    }
}
