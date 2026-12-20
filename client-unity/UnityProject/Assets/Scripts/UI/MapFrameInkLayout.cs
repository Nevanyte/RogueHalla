using System.Collections.Generic;
using Roguehalla.Net.Ui;
using UnityEngine.UI;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Places narrow map controls beside the existing projection and fits labels to the free space.</summary>
    public sealed partial class TacticalMapController
    {
        void FitCompactNames()
        {
            if (Bootstrap.UseSculpture && IsOpen) _largeMarks.ClearMapSymbols(_spawnMarks);
        }

        // A short, wide window can stack the controls below the last visible line.
        // Reuse the vacant margins. The map and its pointer plane stay fixed.
        void PlaceRails(MapScreenLayout layout, Vector2 size, out MapRect left, out MapRect right)
        {
            left = layout.Left; right = layout.Right;
            if (!Bootstrap.UseSculpture) return;
            bool planning = layout.Mode == MapScreenMode.Planning;
            var label = _title.rectTransform;
            label.offsetMax = new Vector2(planning ? -70f : 0f, label.offsetMax.y);
            _title.GetComponent<MythicTextScale>()?.Refit();
            const float margin = 8f;
            float side = Mathf.Min(layout.Frame.X, size.x - layout.Frame.Right) - margin * 2;
            if (layout.Stacked && side >= 166f)
            {
                float y = layout.Title.Y, h = size.y - y - margin;
                left = new MapRect(margin, y, side, h);
                right = new MapRect(size.x - margin - side, y, side, h);
            }
            if (planning)
            {
                var caption = (RectTransform)_planningQuestBox.Find("Heading");
                caption.sizeDelta = new Vector2(left.W - 16f, caption.sizeDelta.y);
            }
        }
    }

    /// <summary>Register visible planning choices as occupied regions when placing public zone names.</summary>
    public sealed partial class TacticalMapMarks
    {
        readonly List<MapRect> _reserved = new List<MapRect>(96);
        int _compactPass = -1;
        bool _namesInKey;
        internal void UseZoneKey(bool enabled)
        {
            if (_namesInKey == enabled) return;
            _namesInKey = enabled;
            if (_zoneLabelHost != null) _zoneLabelHost.gameObject.SetActive(!enabled);
            _compactPass = -1;
            SetVerticesDirty();
        }
        readonly Vector2[] _deals = new Vector2[2];

        // On a small map, reserve the dealt spawn buttons and earlier names too.
        // Use the existing spot preference and the same physical marker bounds.
        internal void ClearMapSymbols(Button[] pins)
        {
            Rect bounds = rectTransform.rect;
            if (_map == null || bounds.width < 2f) return;
            // Wide tactical labels normally fit without assistance. The planning
            // screen still has private pins the public label pass cannot know.
            bool dense = bounds.width <= 385f && _camps.Count > 0;
            if (!dense && bounds.width > 310f && !pins[0].gameObject.activeSelf && !pins[1].gameObject.activeSelf)
            {
                if (_compactPass >= 0) RefreshZoneLabels(ZonePass.Forced);
                _compactPass = -1;
                return;
            }
            _planningPins = pins;
            bool dirty = ZoneLabelPlacements != _compactPass, moved = false;
            for (int i = 0; i < pins.Length; i++)
            {
                var pin = (RectTransform)pins[i].transform;
                var p = pins[i].gameObject.activeSelf ? pin.anchorMin : Vector2.negativeInfinity;
                if (p.Equals(_deals[i])) continue;
                _deals[i] = p; dirty = moved = true;
            }
            if (!dirty) return;
            for (int i = 0; i < pins.Length; i++)
                if (pins[i].gameObject.activeSelf) FitSpawnSeal((RectTransform)pins[i].transform, bounds);
            if (moved && CloseKey && _ctCount > 0)
            {
                PlaceCampTexts(true);
                RefreshBadgeTexts();
                RefreshZoneLabels(ZonePass.Forced);
            }
            _compactPass = ZoneLabelPlacements;
            if (_namesInKey) return;
            _reserved.Clear();
            _reserved.AddRange(_zoneMarks);
            ReserveDeals(bounds);
            for (int r = 1; r <= MapZones.Count; r++)
            {
                if (_zoneNow[r] < 0) continue;
                var icon = ZoneAt(r);
                float width = dense ? 22f * Mathf.Lerp(.38f, 1f, FieldStampScale) + 1f : 21f;
                MapLabelPlacement.AddBox(_reserved, icon.x, icon.y, width, width);
            }
            // Start at the Coliseum. The outer names can move toward the rim.
            for (int r = MapZones.Count; r > 0; r--)
            {
                if (_zoneNow[r] < 0 || r > _zoneLabels.Count) continue;
                var icon = ZoneAt(r);
                var size = _zoneBox[r] + new Vector2(4f, 2f);
                if (dense)
                {
                    // Trim line spacing from the single-line caption, leaving its full ink height.
                    size.x = _zoneBox[r].x + 1.5f;
                    size.y = Mathf.Min(_zoneBox[r].y, _zoneLabels[r - 1].fontSize + .75f);
                }
                if (size.x >= bounds.width || size.y >= bounds.height) continue;
                _zoneSpots.Clear();
                for (int i = 0; i < MapLabelPlacement.Spots; i++)
                {
                    var spot = MapLabelPlacement.Spot(i, icon.x, icon.y, size.x, size.y);
                    // Pull the bands closer to each symbol on the smallest maps.
                    if (bounds.width < 200f && i < 2)
                    {
                        float drop = 10.8f + size.y * .5f;
                        float centre = icon.y + (spot.Y < icon.y ? -drop : drop);
                        spot = new MapRect(spot.X, centre - size.y * .5f, size.x, size.y);
                    }
                    float x = Mathf.Clamp(spot.X, bounds.xMin, bounds.xMax - size.x);
                    float y = Mathf.Clamp(spot.Y, bounds.yMin, bounds.yMax - size.y);
                    _zoneSpots.Add(new MapRect(x, y, size.x, size.y));
                }
                // In a small frame the nearest vertical band associates a name
                // with its own symbol more clearly than a previous far-side spot.
                int current = bounds.width < 200f ? (r == MapZones.Coliseum ? 1 : -1) : _zoneNow[r];
                if (dense) AddNearSpots(icon, size, bounds, 11f * Mathf.Lerp(.38f, 1f, FieldStampScale) + 1.5f, 6, 13);
                int pick = MapLabelPlacement.Choose(_zoneSpots, _reserved, current);
                if (pick < 0) continue;
                var box = _zoneSpots[pick];
                _reserved.Add(box);
                var at = new Vector2(box.X, box.Y) + size * .5f;
                _zoneNow[r] = pick < MapLabelPlacement.Spots ? pick : (pick - MapLabelPlacement.Spots) % 4;
                _zoneOff[r] = at - icon;
                _zoneLabels[r - 1].rectTransform.anchoredPosition = at;
            }
            SetVerticesDirty();
        }

        // Move along the four edges of this symbol first, then out by a
        // narrow band. Reuse the same list. This only runs on a placement pass.
        void AddNearSpots(Vector2 icon, Vector2 size, Rect bounds, float start, int bands, int steps)
        {
            var corner = icon - size * .5f;
            for (int band = 0; band < bands; band++)
            {
                float x = start + size.x * .5f + band * 2.25f;
                float y = start + size.y * .5f + band * 2.25f;
                for (int i = 0; i < steps; i++)
                {
                    float glide = (i % 2 == 0 ? -1f : 1f) * ((i + 1) / 2) * 2.5f;
                    AddIfInside(corner.x + glide, corner.y - y, size, bounds);
                    AddIfInside(corner.x + glide, corner.y + y, size, bounds);
                    AddIfInside(corner.x + x, corner.y + glide, size, bounds);
                    AddIfInside(corner.x - x, corner.y + glide, size, bounds);
                }
            }
        }

        void AddIfInside(float x, float y, Vector2 size, Rect bounds)
        {
            _zoneSpots.Add(x >= bounds.xMin && y >= bounds.yMin && x + size.x <= bounds.xMax && y + size.y <= bounds.yMax
                ? new MapRect(x, y, size.x, size.y) : default);
        }

        // The mark layer has its own minimum scale for icons. Let just the six
        // region names fit a short map without changing badge and contact scale.
        float _regionSize;
        int _regionCount;
        internal void SizeMapNames(float side)
        {
            float size = Mathf.Clamp(side / 44f, 6f, 10f);
            if (_regionSize == size && _regionCount == _zoneLabels.Count) return;
            _regionSize = size;
            _regionCount = _zoneLabels.Count;
            bool small = side < 440f;
            var face = UiTheme.Current.Font(small ? UiFontRole.Body : UiFontRole.Display);
            for (int i = 0; i < _zoneLabels.Count; i++)
            {
                var label = _zoneLabels[i];
                if (label.font != face)
                {
                    label.font = face;
                    label.fontSharedMaterial = OverheadIndicators.OutlinedMaterial(face);
                    label.text = small ? MapZones.Name(i + 1) : MapZones.Name(i + 1).ToUpperInvariant();
                    _zoneNameTaken[i + 1] = false;
                }
                var fit = label.GetComponent<MythicTextScale>();
                if (fit == null) continue;
                fit.BaseSize = size;
                fit.Refit();
            }
            RefreshZoneLabels(ZonePass.Forced);
        }
    }
}
