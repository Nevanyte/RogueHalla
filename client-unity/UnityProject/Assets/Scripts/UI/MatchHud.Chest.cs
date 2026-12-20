using System;
using System.Globalization;
using Roguehalla.Net;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>
    /// The chest choice panel in the legacy arrangement (docs/rework/LEGACY_LAYOUT.md section 10, chestPanel.ts): a head with the title and
    /// a countdown (gold, red under 5 s) over a thin progress bar, three full-width cards (name and tier chip, kind line, text, state line),
    /// a Skip button with its key cap, and the keyboard hint. Only text and eligibility the server delivered are shown; nothing is computed.
    /// </summary>
    public sealed partial class MatchHud
    {
        const float ChestSeconds = 15f;     // legacy CHEST_SECONDS: only the bar's scale, the deadline itself is the server's
        const float UrgentSeconds = 5f;
        readonly TMP_Text[] _optKind = new TMP_Text[3], _optText = new TMP_Text[3], _optState = new TMP_Text[3], _optTier = new TMP_Text[3];
        readonly RectTransform[] _optChip = new RectTransform[3];
        TMP_Text _chestTimer, _chestHint;
        bool _inkChest;
        readonly TMP_Text[] _optTags = new TMP_Text[3];
        readonly RectTransform[] _optKeys = new RectTransform[3];
        readonly TMP_Text[] _optNames = new TMP_Text[3];
        RectTransform _chestBarFill;
        UnityEngine.UI.Button _chestNext;
        UnityEngine.UI.Image _chestFocusRing;
        readonly UnityEngine.UI.Image[] _offerPaint = new UnityEngine.UI.Image[3];

        void CreateChestPanel()
        {
            var theme = UiTheme.Current;
            _inkChest = LootInkArt.Available;
            _rewards = Panel(_stage, "Rewards", .70f, .425f, .985f, .915f);
            _rewards.GetComponent<UnityEngine.UI.Image>().color = UiTheme.With(theme.Surface, HudUi.PlateAlpha);
            if (_inkChest) { LootInkArt.Edge(_rewards); LootInkArt.Seal(_rewards); }
            _rewardTitle = Text(_rewards, "RewardTitle", "", .045f, .925f, .66f, .995f, 20);
            if (_inkChest)
            {
                _rewardTitle.rectTransform.anchorMin = new Vector2(.115f, .925f);
                _rewardTitle.rectTransform.anchorMax = new Vector2(.57f, .995f);
            }
            SetBaseSize(_rewardTitle, 13f); _rewardTitle.color = ShowcasePalette.Gold;
            _chestTimer = Text(_rewards, "ChestTimer", "", .62f, .925f, .955f, .995f, 20);
            if (_inkChest) _chestTimer.rectTransform.anchorMin = new Vector2(.58f, .925f);
            _chestTimer.alignment = TextAlignmentOptions.MidlineRight; _chestTimer.color = ShowcasePalette.Gold; SetBaseSize(_chestTimer, 13f);
            // The 3 px progress track under the head; the gold fill is the share of the chest's time left.
            var track = Rect(_rewards, "ChestBar", .045f, .905f, .955f, .915f);
            var trackImage = track.gameObject.AddComponent<UnityEngine.UI.Image>(); trackImage.color = theme.SurfaceSunken; trackImage.raycastTarget = false;
            _chestBarFill = Rect(track, "Fill", 0f, 0f, 1f, 1f);
            var fill = _chestBarFill.gameObject.AddComponent<UnityEngine.UI.Image>(); fill.color = theme.Accent; fill.raycastTarget = false;
            const float top = .885f, gap = .012f, height = .228f;
            for (int i = 0; i < 3; i++)
            {
                sbyte pick = (sbyte)i;
                float y1 = top - i * (height + gap), y0 = y1 - height;
                var option = Button(_rewards, "Option" + i, "", .045f, y0, .955f, y1, () => Choose(pick));
                _options[i] = option;
                PaperHallArt.Plate(option.targetGraphic as UnityEngine.UI.Image, "paper:plate.card");
                if (_inkChest) LootInkArt.Edge((RectTransform)option.transform);
                _offerPaint[i] = PaperHallArt.Badge(MythicUi.Rect(option.transform, "OptionMark",
                    new Vector2(.041f, .673f), new Vector2(.131f, .955f)));
                var name = option.GetComponentInChildren<TMP_Text>();
                var nameRect = name.rectTransform; nameRect.anchorMin = new Vector2(.15f, .64f); nameRect.anchorMax = new Vector2(.78f, .97f);
                nameRect.offsetMin = nameRect.offsetMax = Vector2.zero;
                name.alignment = TextAlignmentOptions.MidlineLeft; name.fontStyle = FontStyles.Bold; SetBaseSize(name, 12f);
                _optChip[i] = Panel(option.transform, "TierChip", .80f, .70f, .955f, .94f);
                _optTier[i] = Text(_optChip[i], "Tier", "", 0f, 0f, 1f, 1f, 18);
                _optTier[i].alignment = TextAlignmentOptions.Center; _optTier[i].color = theme.Accent; SetBaseSize(_optTier[i], 9f);
                _optKind[i] = Text(option.transform, "Kind", "", .05f, .50f, _inkChest ? .30f : .95f, .66f, 16);
                if (_inkChest)
                {
                    _optTags[i] = Text(option.transform, "Tags", "", .32f, .50f, .95f, .66f, 16);
                    _optTags[i].color = theme.TextSecondary; SetBaseSize(_optTags[i], 8.5f);
                }
                _optKind[i].color = ShowcasePalette.MutedText; SetBaseSize(_optKind[i], 8.5f); _optKind[i].characterSpacing = 1f;
                _optText[i] = Text(option.transform, "Text", "", .05f, .18f, .95f, .52f, 16);
                _optText[i].enableWordWrapping = true; _optText[i].alignment = TextAlignmentOptions.TopLeft; SetBaseSize(_optText[i], 10f);
                _optState[i] = Text(option.transform, "State", "", .05f, .02f, _inkChest ? .77f : .95f, .19f, 16);
                if (_inkChest)
                {
                    _optKeys[i] = Panel(option.transform, "PickKey", .835f, .71f, .95f, .94f);
                    _optKeys[i].GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                    LootInkArt.Edge(_optKeys[i]);
                    var key = Text(_optKeys[i], "Key", (i + 1).ToString(CultureInfo.InvariantCulture), 0f, 0f, 1f, 1f, 16);
                    key.alignment = TextAlignmentOptions.Center; key.color = theme.Accent; SetBaseSize(key, 11f);
                    _optNames[i] = name;
                    _optKind[i].rectTransform.anchorMin = new Vector2(.05f, .535f);
                    _optKind[i].rectTransform.anchorMax = new Vector2(.30f, .70f);
                    _optTags[i].rectTransform.anchorMin = new Vector2(.31f, .535f);
                    _optTags[i].rectTransform.anchorMax = new Vector2(.955f, .70f);
                    _optText[i].rectTransform.anchorMin = new Vector2(.05f, .045f);
                    _optText[i].rectTransform.anchorMax = new Vector2(.955f, .521f);
                    _optState[i].rectTransform.anchorMin = new Vector2(.665f, .69f);
                    _optState[i].rectTransform.anchorMax = new Vector2(.955f, .96f);
                    _optState[i].alignment = TextAlignmentOptions.MidlineRight;
                }
                _optState[i].color = theme.Warning; SetBaseSize(_optState[i], 9f);
            }
            float skipTop = top - 3 * (height + gap) + gap * .2f;
            _skip = Button(_rewards, "Skip", "Skip", .045f, skipTop - .085f, .955f, skipTop, () => Choose(-1));
            if (_inkChest) LootInkArt.Edge((RectTransform)_skip.transform);
            var skipLabel = _skip.GetComponentInChildren<TMP_Text>(); SetBaseSize(skipLabel, 11f);
            if (_inkChest)
            {
                skipLabel.rectTransform.anchorMin = new Vector2(.16f, .05f);
                skipLabel.alignment = TextAlignmentOptions.MidlineLeft;
            }
            var cap = Panel(_skip.transform, "KeyCap", .04f, .22f, .13f, .78f);
            if (_inkChest)
            {
                cap.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                LootInkArt.Edge(cap);
            }
            var capText = Text(cap, "Key", "0", 0f, 0f, 1f, 1f, 18); capText.alignment = TextAlignmentOptions.Center; SetBaseSize(capText, 10f);
            _chestHint = Text(_rewards, "ChestHint", "", .045f, .005f, .70f, skipTop - .09f, 14);
            _chestHint.enableWordWrapping = true; _chestHint.color = ShowcasePalette.MutedText; SetBaseSize(_chestHint, 8.5f);
            _chestNext = Button(_rewards, "Next", "Next chest", .70f, .012f, .955f, skipTop - .1f, () => { _chestIndex++; _dirty = _rewardsDirty = true; });
            SetBaseSize(_chestNext.GetComponentInChildren<TMP_Text>(), 8.5f);
            // Keyboard focus (C) is a gold ring round the panel (legacy: "focused = gold ring").
            var ring = Rect(_rewards, "FocusRing", 0f, 0f, 1f, 1f);
            _chestFocusRing = HudUi.Surface(ring, UiTheme.With(theme.Accent, 0f), theme.CornerRadius, theme.Accent, false, false);
            _chestFocusRing.gameObject.SetActive(false);
            if (_inkChest)
            {
                CreateChestInk();
                _chestHint.rectTransform.anchorMax = new Vector2(.665f, skipTop - .09f);
                _rewards.gameObject.AddComponent<LootInkType>().Bind(_showcaseSettings);
            }
            else foreach (var label in _rewards.GetComponentsInChildren<TMP_Text>(true))
            {
                label.enableAutoSizing = true;
                label.fontSizeMin = label.fontSizeMax * .6f;
            }
        }

        /// <summary>Roman tier of a card title ("Offense II" -> "II"), or empty.</summary>
        public static string TierOf(string title)
        {
            if (string.IsNullOrEmpty(title)) return "";
            int space = title.LastIndexOf(' ');
            string tail = space >= 0 ? title.Substring(space + 1) : "";
            return tail == "I" || tail == "II" || tail == "III" || tail == "IV" || tail == "V" ? tail : "";
        }

        public static string BoostLabel(BoostId id) { return PlayerWords.ChestTitle(id); }

        /// <summary>Per frame: the countdown and its bar follow the server's deadline (the part of the panel that is not cached by signature).</summary>
        void RefreshChestClock(RewardChestView chest)
        {
            if (_chestTimer == null) return;
            double left = Math.Max(0d, chest.ExpiresAt - _session.ServerTimeMs) / 1000d;
            bool active = !chest.Picked && _session.Latest != null && chest.ExpiresAt > 0;
            string firstPick = active ? FirstPickText.Label(chest.FirstPick, _session.ServerTimeMs) : "";
            Set(_chestTimer, active ? (firstPick.Length > 0 ? firstPick + "   " : "") + Math.Ceiling(left).ToString("0", CultureInfo.InvariantCulture) + "s" : "");
            if (_inkChest)
            {
                var title = _rewardTitle.rectTransform;
                float end = active ? .57f : .955f;
                if (title.anchorMax.x != end) title.anchorMax = new Vector2(end, .995f);
            }
            _chestTimer.color = left <= UrgentSeconds ? UiTheme.Current.Danger : ShowcasePalette.Gold;
            if (_chestBarFill != null)
            {
                float share = active ? Mathf.Clamp01((float)(left / ChestSeconds)) : 0f;
                _chestBarFill.anchorMax = new Vector2(share, 1f);
                _chestBarFill.GetComponent<UnityEngine.UI.Image>().color = left <= UrgentSeconds ? UiTheme.Current.Danger : UiTheme.Current.Accent;
            }
        }

        void FillChestCard(int i, RewardOptionView option, bool interactable)
        {
            if (_optKind[i] == null) return; // a fixture that builds only the name label
            if (_inkChest) LootInkArt.Mark(_offerPaint[i], option);
            else PaperHallArt.Chest(_offerPaint[i], option);
            var described = ChestOptionText.Describe(option);
            string kind = described.Kind, text = described.Text, tags = described.Tags;
            Set(_optKind[i], _inkChest || string.IsNullOrEmpty(tags) ? kind : kind + "  ·  " + tags.ToUpperInvariant());
            if (_inkChest) Set(_optTags[i], tags);
            Set(_optText[i], text);
            string title = option.Card.HasValue ? CardDisplayCatalog.Title((byte)option.Card.Value) : "";
            string tier = TierOf(title);
            _optChip[i].gameObject.SetActive(tier.Length > 0);
            Set(_optTier[i], tier);
            if (_inkChest)
            {
                // The key occupies the same space as an unavailable state. Leave the full lower half for the description.
                // MatchHud already includes the taken flag in the native name. Keep its width and show it once.
                float end = option.Taken && _chosenRow != i ? .95f : option.Taken || interactable ? .81f : .65f;
                _optChip[i].anchorMin = new Vector2(end - .105f, .715f);
                _optChip[i].anchorMax = new Vector2(end, .94f);
                _optNames[i].rectTransform.anchorMin = new Vector2(.145f, .702f);
                _optNames[i].rectTransform.anchorMax = new Vector2(tier.Length > 0 ? end - .115f : end, .967f);
                Set(_optState[i], option.Taken || interactable ? "" : "Unavailable");
                _optKeys[i].gameObject.SetActive(interactable);
            }
            else Set(_optState[i], option.Taken ? "Taken" : interactable ? "Press " + (i + 1) + " or click to take" : "");
            _optState[i].color = option.Taken ? UiTheme.Current.Success : _inkChest && !interactable ? UiTheme.Current.TextSecondary : UiTheme.Current.Warning;
        }

        // A cue for the existing ground ring. Only the server can enable a choice.
        bool _showApproach;

        bool ShowApproach(RewardChestView chest)
        {
            var me = _session.Me;
            if (chest.Picked || chest.CanChoose || me == null || me.Status != ActorStatus.Alive) return false;
            float dx = chest.X - me.X, dy = chest.Y - me.Y;
            return dx * dx + dy * dy > WorldIndicatorRules.ChestRange * WorldIndicatorRules.ChestRange;
        }

        // The player can cross the ring without a new chest row, for example during another player's first pick.
        bool ChestRangeHintChanged()
        {
            // An earlier snapshot handler can reject the launch and unbind the HUD.
            if (_session == null) return false;
            var chests = _session.Collections.RewardChests;
            return chests.Count > 0 && _showApproach != ShowApproach(chests[_chestIndex % chests.Count]);
        }

        enum ChestReceipt : byte { Open, Unavailable, Chosen, Skipped, Closed }

        static string ReceiptLabel(ChestReceipt receipt)
        {
            switch (receipt)
            {
                case ChestReceipt.Chosen: return " · chosen";
                case ChestReceipt.Skipped: return " · skipped";
                case ChestReceipt.Closed: return " · closed";
                case ChestReceipt.Unavailable: return " · unavailable";
                default: return "";
            }
        }

        // The server includes this viewer's claim even when another taker's identity is hidden.
        // A skip sets Picked without marking an option for the viewer. A click alone means neither.
        static ChestReceipt Receipt(RewardChestView chest, uint? viewer)
        {
            if (!chest.Picked) return chest.CanChoose ? ChestReceipt.Open : ChestReceipt.Unavailable;
            if (!viewer.HasValue || chest.Options == null || chest.Options.Count == 0) return ChestReceipt.Closed;
            for (int i = 0; i < chest.Options.Count; ++i)
                if (chest.Options[i].Taken && chest.Options[i].TakenBy == viewer) return ChestReceipt.Chosen;
            return ChestReceipt.Skipped;
        }

        void RefreshChestHint(bool several)
        {
            var offers = _inkChest ? _session?.Collections?.RewardChests : null;
            bool done = offers != null && offers.Count != 0 && offers[_chestIndex % offers.Count].Picked;
            if (_chestHint != null) Set(_chestHint, done ? (_chestFocus ? "C or Esc back" : "") :
                _chestFocus ? "1 2 3 pick   0 skip   C or Esc back" :
                _showApproach ? "Step inside the loot ring" : "Press C to use the keyboard");
            if (_chestNext != null) _chestNext.gameObject.SetActive(several);
            if (_chestFocusRing != null && _chestFocusRing.gameObject.activeSelf != _chestFocus) _chestFocusRing.gameObject.SetActive(_chestFocus);
        }
        void RefreshRewards()
        {
            var chests = _session.Collections.RewardChests;
            bool show = chests.Count > 0 && !_results.gameObject.activeSelf && WorldHudVisible;
            _rewards.gameObject.SetActive(show);
            if (_inkChest) RetainOpenDeals(chests);
            if (!show) { _shownChest = default; HideChestInk(); ReleaseChestFocus(); return; }
            _chestIndex %= chests.Count;
            var chest = chests[_chestIndex]; if (!_shownChest.Equals(chest.Handle)) ReleaseChestFocus(); _shownChest = chest.Handle;
            _showApproach = ShowApproach(chest);
            RefreshChestClock(chest); RefreshChestHint(chests.Count > 1);
            // A presentation cache only; all option eligibility comes directly from the server.
            var receipt = _inkChest ? Receipt(chest, _session.Welcome?.PlayerId) :
                chest.Picked ? ChestReceipt.Chosen : chest.CanChoose ? ChestReceipt.Open : ChestReceipt.Unavailable;
            if (_inkChest) ObserveChestInk(chest, receipt, _session.Welcome?.PlayerId, Active);
            ulong signature = chest.Handle.Value;
            unchecked
            {
                signature = signature * 397 ^ (ulong)chests.Count;
                signature = signature * 397 ^ (ulong)_chestIndex;
                signature = signature * 397 ^ (chest.Picked ? 1UL : 0UL);
                if (_inkChest && chest.Picked)
                {
                    signature = signature * 397 ^ (ulong)receipt;
                    signature = signature * 397 ^ (ulong)(_chosenRow + 1);
                }
                signature = signature * 397 ^ (chest.CanChoose ? 1UL : _showApproach ? 2UL : 0UL);
                signature = signature * 397 ^ (Active ? 1UL : 0UL);
                foreach (var option in chest.Options)
                {
                    signature = signature * 397 ^ (ulong)(option.Card.HasValue ? (int)option.Card.Value + 1 : 0);
                    signature = signature * 397 ^ (ulong)(option.Boost.HasValue ? (int)option.Boost.Value + 1 : 0);
                    signature = signature * 397 ^ (ulong)(option.KillKey.HasValue ? (int)option.KillKey.Value + 1 : 0);
                    signature = signature * 397 ^ unchecked((ulong)BitConverter.DoubleToInt64Bits(option.KillGain));
                    signature = signature * 397 ^ (option.Taken ? 1UL : 0UL);
                }
            }
            if (_rewardSignature == signature) return;
            _rewardSignature = signature;
            bool trophy = false;
            foreach (var option in chest.Options) trophy |= option.KillKey.HasValue;
            string index = (_chestIndex + 1) + " / " + chests.Count;
            Set(_rewardTitle, _showApproach
                ? (chests.Count == 1 ? "Move closer" : "Move closer · " + index)
                : (trophy ? "Trophy " : "Chest ") + index + ReceiptLabel(receipt));
            for (int i = 0; i < _options.Length; i++)
            {
                _options[i].gameObject.SetActive(i < chest.Options.Count);
                if (i >= chest.Options.Count) continue;
                var option = chest.Options[i];
                string label = option.KillKey.HasValue ? TrophyText.Title(option.KillKey.Value, option.KillGain)
                    : option.Card.HasValue ? CardDisplayCatalog.Title((byte)option.Card.Value) : option.Boost.HasValue ? BoostLabel(option.Boost.Value) : "";
                Set(_options[i].GetComponentInChildren<TMP_Text>(), label + (option.Taken ? " · taken" : ""));
                _options[i].interactable = Active && chest.CanChoose && !chest.Picked && !option.Taken;
                FillChestCard(i, option, _options[i].interactable);
                _options[i].GetComponentInChildren<TMP_Text>().color = option.Taken ? ShowcasePalette.Success :
                    _options[i].interactable ? ShowcasePalette.Gold : ShowcasePalette.MutedText;
            }
            _skip.interactable = Active && chest.CanChoose && !chest.Picked;
        }
    }
}
