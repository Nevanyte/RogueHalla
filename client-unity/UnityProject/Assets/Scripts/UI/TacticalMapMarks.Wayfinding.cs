using System.Collections.Generic;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Keep compact captions beside their public marker, clear of the dealt spawn buttons.</summary>
    public sealed partial class TacticalMapMarks
    {
        Button[] _planningPins;
        readonly List<MapRect> _placedClocks = new List<MapRect>(16);
        readonly List<Vector2> _stampSites = new List<Vector2>(64);
        readonly List<float> _stampWidths = new List<float>(64);
        Rect _stampFrame;
        bool CloseKey => Large && CampFactsInKey && Bootstrap.UseSculpture && FieldStampScale < 1f;

        bool FitBadgePairs => CloseKey || InkMini;

        // Reduce only pairs that would touch at this scale. No anchor is snapped
        // or nudged, including in the presence of a temporarily hidden mark.
        void FitStamps()
        {
            if (!FitBadgePairs || _map == null) return;
            Rect bounds = rectTransform.rect;
            if (bounds == _stampFrame && _stampWidths.Count == _camps.Count) return;
            _stampFrame = bounds;
            _stampSites.Clear();
            _stampWidths.Clear();
            float nominal = IconSize;
            for (int i = 0; i < _camps.Count; i++)
            {
                var b = _camps[i];
                var p = At(new Vector2((float)b.WorldX, (float)b.WorldY));
                float side = nominal;
                for (int j = 0; j < i; j++)
                {
                    var d = p - _stampSites[j];
                    float gap = Mathf.Max(InkMini ? 7f : 6f,
                        Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) - (InkMini ? .85f : .25f));
                    if (gap >= nominal) continue;
                    side = Mathf.Min(side, gap);
                    _stampWidths[j] = Mathf.Min(_stampWidths[j], gap);
                }
                _stampSites.Add(p);
                _stampWidths.Add(side);
            }
        }

        float StampWidth(int i) => FitBadgePairs && i < _stampWidths.Count ? _stampWidths[i] : IconSize;

        // Keep the numbered seal inside its exact public hit target. Work
        // in the marker layer's coordinates, which have a separate minimum zoom.
        void FitSpawnSeal(RectTransform pin, Rect bounds)
        {
            var seal = pin.Find("Seal") as RectTransform;
            if (seal == null) return;
            float k = Mathf.Max(.01f, rectTransform.localScale.x);
            var origin = Rect.NormalizedToPoint(bounds, pin.anchorMin);
            var span = (pin.rect.size - seal.rect.size) * .5f;
            float radius = (seal.rect.width * .5f - 1f) / k;
            var letter = new Vector2(5.1f, 6.5f) / k;
            var best = Vector2.zero;
            float least = float.MaxValue;
            for (int row = 0; row <= 8; row++)
            {
                float v = ((row + 1) / 2) * (row % 2 == 0 ? -.25f : .25f);
                for (int col = 0; col <= 12; col++)
                {
                    float u = ((col + 1) / 2) * (col % 2 == 0 ? -1f / 6f : 1f / 6f);
                    var d = new Vector2(u * span.x, v * span.y);
                    float cost = d.sqrMagnitude * .0001f;
                    if (cost >= least) continue;
                    var p = origin + d / k;
                    for (int j = 0; j < _camps.Count; j++)
                    {
                        var m = _camps[j];
                        var at = At(new Vector2((float)m.WorldX, (float)m.WorldY));
                        float half = StampWidth(j) * .5f;
                        var delta = p - at;
                        float h = half + letter.y - Mathf.Abs(delta.y);
                        float w = half + letter.x - Mathf.Abs(delta.x);
                        if (w > 0f && h > 0f) cost += w * h * 120f;
                        float clear = radius + half;
                        cost += Mathf.Max(0f, clear * clear - delta.sqrMagnitude);
                        if (cost >= least) break;
                    }
                    if (cost >= least) continue;
                    best = d;
                    least = cost;
                }
            }
            seal.anchoredPosition = best;
        }

        // Draw a hairline only when a varying amount had to leave its
        // camp's edge. All pictograms, spawns and route ink remain above it.
        void TraceAmounts(VertexHelper vh, Color32 ink)
        {
            if (!CloseKey) return;
            for (int i = 0; i < _ctCount && i < _camps.Count; i++)
            {
                var b = _camps[i];
                if (_ctPlaces[i] == CampTextPlacement.None || b.AmountText == null || CampCovered(i)) continue;
                var p = At(new Vector2((float)b.WorldX, (float)b.WorldY));
                var r = _ctRects[i];
                var q = new Vector2(Mathf.Clamp(p.x, r.X + .5f, r.Right - .5f), Mathf.Clamp(p.y, r.Y + .5f, r.Bottom - .5f));
                if (Vector2.Distance(q, p) < StampWidth(i) * .5f + 2.1f) continue;
                LineAA(vh, p, q, 1.6f, Alpha(ink, .9f));
                LineAA(vh, p, q, .7f, Alpha(Rgb(b.IconRgb), b.Dim ? .5f : .9f));
            }
        }

        void ReserveDeals(Rect bounds)
        {
            if (_planningPins == null) return;
            for (int i = 0; i < _planningPins.Length; i++)
            {
                var button = _planningPins[i];
                if (button == null || !button.gameObject.activeSelf) continue;
                var pin = (RectTransform)button.transform;
                var p = Rect.NormalizedToPoint(bounds, pin.anchorMin);
                var size = pin.rect.size / Mathf.Max(.01f, rectTransform.localScale.x);
                MapLabelPlacement.AddBox(_reserved, p.x, p.y, size.x + 2f, size.y + 2f);
            }
        }

        readonly List<MapRect> _fixedCaptions = new List<MapRect>(12);

        int _campEnd;

        // Prefer a clear label whose centre stays nearest the matching stamp.
        // A spawn choice or earlier caption takes precedence in a tight cluster.
        int PickCaption()
        {
            int best = -1;
            float least = float.MaxValue;
            for (int k = 0; k < _zoneSpots.Count; k++)
            {
                var b = _zoneSpots[k];
                if (b.W <= 0f || b.H <= 0f) continue;
                float loss = 0f;
                for (int pass = 0; pass < 2 && loss < least; pass++)
                {
                    var boxes = pass == 0 ? _fixedCaptions : _reserved;
                    float weight = pass == 0 ? 12f : 1f;
                    for (int j = 0; j < boxes.Count; j++)
                    {
                        var m = boxes[j];
                        float w = Mathf.Min(b.Right, m.Right) - Mathf.Max(b.X, m.X);
                        if (w <= 0f) continue;
                        float h = Mathf.Min(b.Bottom, m.Bottom) - Mathf.Max(b.Y, m.Y);
                        if (h > 0f)
                        {
                            // Extra padding around elite crowns and landmarks may give way
                            // before an amount touches the face of a neighbouring camp.
                            float priority = pass == 1 && j >= _campEnd ? .08f : weight;
                            loss += w * h * priority;
                        }
                        if (loss >= least) break;
                    }
                }
                if (loss <= 0f) return k;
                if (loss < least) { best = k; least = loss; }
            }
            return best;
        }

        void ReserveIcons(Rect layer)
        {
            _reserved.Clear();
            ReserveDeals(layer);
            _fixedCaptions.Clear();
            _fixedCaptions.AddRange(_reserved);
            float fit = FieldStampScale;
            for (int i = 0; i < _camps.Count; i++)
            {
                var b = _camps[i];
                var p = At(new Vector2((float)b.WorldX, (float)b.WorldY));
                float width = StampWidth(i) + .6f;
                MapLabelPlacement.AddBox(_reserved, p.x, p.y, width, width);
            }
            _campEnd = _reserved.Count;
            for (int i = 0; i < _camps.Count; i++)
            {
                var b = _camps[i];
                if (!b.Elite) continue;
                var p = At(new Vector2((float)b.WorldX, (float)b.WorldY));
                MapLabelPlacement.AddBox(_reserved, p.x, p.y + 13.5f * fit, 7.2f * fit + 1f, 7.2f * fit + 1f);
            }
            for (int r = 1; r <= MapZones.Count; r++)
            {
                if (!_zoneFound[r]) continue;
                var z = ZoneAt(r);
                float size = 22f * Mathf.Lerp(.38f, 1f, fit);
                MapLabelPlacement.AddBox(_reserved, z.x, z.y, size, size);
            }
        }

        void FitClock(TMP_Text label, Vector2 point, int camp)
        {
            var layer = rectTransform.rect;
            if (_placedClocks.Count == 0)
            {
                ReserveIcons(layer);
                var ring = SelfMarkerRect;
                if (ring.HasValue)
                {
                    var r = ring.Value;
                    _reserved.Add(new MapRect(r.x, r.y, r.width, r.height));
                }
                for (int j = 0; j < _ctCount; j++)
                    if (_ctPlaces[j] != CampTextPlacement.None) _fixedCaptions.Add(_ctRects[j]);
            }
            // The same reserved width keeps the clock still as its digits count down.
            var size = Measure(label, label.text.Length > 2 ? "888" : "88");
            size += new Vector2(1f, 0f);
            size.y = Mathf.Min(size.y, label.fontSize + 1f);
            _zoneSpots.Clear();
            AddNearSpots(point, size, layer, StampWidth(camp) * .5f + 1.25f, 3, 7);
            int pick = PickCaption();
            var pos = label.rectTransform.anchoredPosition;
            var box = new MapRect(pos.x - size.x * .5f, pos.y - size.y * .5f, size.x, size.y);
            if (pick >= 0)
            {
                box = _zoneSpots[pick];
                label.rectTransform.anchoredPosition = new Vector2(box.X, box.Y) + size * .5f;
            }
            _fixedCaptions.Add(box);
            _placedClocks.Add(box);
        }
    }
}
