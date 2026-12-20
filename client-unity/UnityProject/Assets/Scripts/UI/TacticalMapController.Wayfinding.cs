using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>One visible home for repeated camp rewards. The public map and its input plane never move.</summary>
    public sealed partial class TacticalMapController
    {
        const float RewardRow = 19f;
        RectTransform _rewardStrip;
        TMP_Text _rewardHeading;
        bool _briefRewards;
        int _rewardColumns;
        float _rewardHeight;

        // Preserve the complete button, its focus halo and ray target. The
        // visible seal uses just the portion of the button clear of camp stamps.
        static void MakeSpawnSeal(Button button, UiTheme theme)
        {
            var rect = (RectTransform)button.transform;
            var label = button.GetComponentInChildren<TMP_Text>(true);
            button.image.color = new Color(1f, 1f, 1f, .12f);
            rect.Find("Gloss").gameObject.SetActive(false);
            var seal = HudUi.Box(rect, "Seal", HudAnchor.Center, 0f, 0f, 18f, 18f);
            HudUi.Surface(seal, theme.SurfaceRaised, 9f, theme.BorderStrong, false);
            label.rectTransform.SetParent(seal, false);
            label.rectTransform.offsetMin = new Vector2(0f, -2f);
            label.rectTransform.offsetMax = new Vector2(0f, 2f);
            label.fontStyle = FontStyles.Bold;
            var scale = label.GetComponent<MythicTextScale>();
            scale.BaseSize = 15f;
            scale.Refit();
        }

        void BuildRewardStrip()
        {
            var theme = UiTheme.Current;
            _rewardStrip = HudUi.At(_panel, "CampRewards", 0f, 0f, 240f, 150f);
            // A RectMask2D clips descendants. Keep the plate and frame inside the same clip as the facts.
            _rewardClip = _rewardStrip.gameObject.AddComponent<RectMask2D>();
            _rewardClip.enabled = false;
            var plate = HudUi.Inset(_rewardStrip, "Plate", 0f, 0f, 0f, 0f);
            HudUi.Surface(plate, theme.SurfaceRaised, theme.CornerRadiusSmall, theme.Border, false, false);
            MapFrameInk.Attach(plate, MapFrameInk.Finish.Rail);
            _rewardHeading = HudUi.Label(_rewardStrip, "CampHeading", "BONUS PER KILL", 12f, theme.Accent,
                TextAlignmentOptions.MidlineLeft, false, UiFontRole.Display);
            var header = _rewardHeading.rectTransform;
            header.anchorMin = Vector2.up; header.anchorMax = Vector2.one;
            // The strip has 26 units at each end outside its grid. Let
            // enlarged lettering use the full cap while keeping the inset.
            header.offsetMin = new Vector2(10f, -25f); header.offsetMax = new Vector2(-10f, -1f);
            var elite = HudUi.Box(_rewardStrip, "Elite", HudAnchor.BottomLeft, 0f, 5f, 0f, RewardRow);
            elite.anchorMax = Vector2.right;
            elite.offsetMin = new Vector2(0f, 5f); elite.offsetMax = new Vector2(0f, 5f + RewardRow);
            GlyphImage(elite, "EliteMark", MapGlyph.Diamond, theme.Accent, 11f, 10f, 4f);
            var label = HudUi.Label(elite, "EliteText", "Elite · augment chest", 11f, theme.TextPrimary,
                TextAlignmentOptions.MidlineLeft);
            label.rectTransform.offsetMin = new Vector2(27f, -3f);
            label.rectTransform.offsetMax = new Vector2(-6f, 2f);
        }

        void PlaceRewardStrip(MapRect rail, bool tab, bool whole)
        {
            bool sculpted = Bootstrap.UseSculpture;
            int columns = rail.W >= (_compactKeyOn ? 280f * TextScale() : 246f) ? 2 : 1;
            int rows = (CampAmountKey.Kinds + columns - 1) / columns;
            float needed = 52f + rows * (_compactKeyOn ? 24f * TextScale() : RewardRow);
            // Reserve space for the contacts, route and controls, or the scrollable quest list.
            bool compact = sculpted && !whole && rail.W >= 166f &&
                (_compactKeyOn || rail.H >= needed + (tab ? 195f : 120f));
            if (compact && _rewardStrip == null) BuildRewardStrip();
            if (_rewardStrip != null) _rewardStrip.gameObject.SetActive(compact);
            if (compact)
            {
                // The display face has taller ascenders than the reward text.
                FixSize(_rewardHeading, Mathf.Min(20f, (_compactKeyOn ? 14f : 12f) * TextScale()));
                float inset = tab ? 3f : 0f;
                Put(_rewardStrip, new MapRect(rail.X + inset, rail.Y + inset, rail.W - inset * 2f, needed));
            }
            if (compact != _briefRewards)
            {
                _briefRewards = compact;
                _ckVersion = -1;
                foreach (var cell in _ckCells) cell.SetParent(compact ? _rewardStrip : _keyRoot, false);
            }
            _rewardHeight = compact ? needed + 9f : 0f;
            _rewardColumns = columns;
            bool keyed = compact || whole;
            int flag = keyed ? 1 : 0;
            if (flag != _ckFlag)
            {
                _ckFlag = flag;
                _largeMarks.CampFactsInKey = keyed;
            }
        }

        void PlaceKnownQuests(MapRect rail)
        {
            float available = rail.H - _rewardHeight;
            float height = Mathf.Min(240f, available);
            float top = rail.Y + _rewardHeight + (_briefRewards ? 0f : (available - height) * .5f);
            Put(_planningQuestBox, new MapRect(rail.X, top, rail.W, height));
        }

        MapRect RewardCell(int slot, float width)
        {
            if (!_briefRewards) return CampKeyLayout.Cell(slot, width);
            float cell = width / _rewardColumns;
            float row = _compactKeyOn ? 24f * TextScale() : RewardRow;
            return new MapRect((slot % _rewardColumns) * cell, 26f + (slot / _rewardColumns) * row, cell, row);
        }

        // The smallest planning frame has a free band under the route
        // summary. Group the six names with their own symbols there.
        void PlaceZoneKey(bool tab, MapScreenLayout layout, float panelHeight, MapRect left, MapRect right)
        {
            var note = layout.Legend;
            bool separate = Bootstrap.UseSculpture && !tab && layout.Stacked && layout.Map.W < 285f &&
                left.Right <= note.X && right.X >= note.Right && panelHeight - note.Bottom >= 78f;
            _largeMarks.UseZoneKey(separate);
            _zoneLegend.gameObject.SetActive(tab || separate);
            if (separate) PlaceZoneLegend(new MapRect(note.X, note.Bottom + 4f, note.W, 68f), panelHeight, true);
        }

        void PlaceZoneLegend(MapRect legend, float panelHeight, bool planning = false)
        {
            float gap = 4f;
            bool compact = Bootstrap.UseSculpture && legend.W < 458f;
            int columns = planning ? 2 : compact ? (MapZones.Count + 1) / 2 : MapZones.Count;
            int rows = (MapZones.Count + columns - 1) / columns;
            float w = (legend.W - gap * (columns - 1)) / columns;
            float height = compact ? Mathf.Clamp((panelHeight - legend.Y - 6f) / rows - 2f, 13f, 22f) : 26f;
            if (compact) legend = new MapRect(legend.X, legend.Y, legend.W, rows * (height + 2f));
            Put(_legendRect, legend);
            for (int r = 1; r <= MapZones.Count; r++)
            {
                var chip = _chips[r];
                float top = compact ? (r - 1) / columns * (height + 2f) : 2f;
                HudUi.Place(chip, HudAnchor.TopLeft, (r - 1) % columns * (w + gap), top, w, height);
                if (!Bootstrap.UseSculpture) continue;
                float icon = compact ? Mathf.Min(12f, height - 2f) : 14f;
                float full = icon * 64f / 52f;
                var symbol = (RectTransform)chip.Find("Icon");
                HudUi.Place(symbol, HudAnchor.TopLeft, (compact ? 4f : 6f) - (full - icon) * .5f, (height - full) * .5f, full, full);
                var name = chip.Find("Name").GetComponent<TMP_Text>();
                var text = name.rectTransform;
                text.offsetMin = new Vector2(compact ? icon + 8f : 26f, text.offsetMin.y);
                text.offsetMax = new Vector2(-2f, text.offsetMax.y);
                name.GetComponent<MythicTextScale>().Refit();
            }
        }
    }
}
