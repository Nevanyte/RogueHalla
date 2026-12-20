using System.Collections.Generic;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Reuses delivered scenery positions and paints two quiet areas of matched arena sand.</summary>
    public sealed partial class RegionRelief
    {
        Entry FittedDetail(Entry parent, string key, RegionProps.Placement pl, int zone,
            Quaternion turn, Vector3 size, List<Site> sites)
        {
            uint pick = RegionNoise.Hash(pl.Tx, pl.Ty, 643 + pl.Kind * 11 + pl.Variant);
            string id = FittingSelection.Replacement(key, pl, zone, pick);
            if (id == null || !_book.TryGetValue(id, out var detail)) return parent;

            // The parent is already visible. Require the entire replacement, including
            // the part above its foot, to stay within the original physical extent.
            var high = detail.Low + detail.Step * 65535f;
            var limit = parent.Low + parent.Step * 65535f;
            for (int axis = 0; axis < 3; axis++)
                if (detail.Low[axis] < parent.Low[axis] - .00001f || high[axis] > limit[axis] + .00001f)
                    return parent;
            var area = FittingSelection.Projection(detail.Low, high, turn, size, pl.X, pl.Y);
            var arena = _map.Coliseum;
            if (arena != null && area.Overlaps(new Rect(arena.X, arena.Y, arena.W, arena.H))) return parent;
            return ClearFitting(area, sites) ? detail : parent;
        }

        bool ClearFitting(Rect area, List<Site> sites)
        {
            int left = Mathf.FloorToInt(area.xMin), right = Mathf.CeilToInt(area.xMax) - 1;
            int top = Mathf.FloorToInt(area.yMin), bottom = Mathf.CeilToInt(area.yMax) - 1;
            if (!FittingSelection.Clear(_map.Tiles, _terrain, _map.Bushes, _w, _h, left, top, right, bottom))
                return false;
            for (int y = top; y <= bottom; y++)
            for (int x = left; x <= right; x++)
                if (_site[y * _w + x] || _gateCells.Contains(y * _w + x)) return false;
            // Include unused corners inside every matched footprint. Keep unmatched
            // public anchors clear too, even when their current mask has changed.
            foreach (var site in sites)
                if (area.Overlaps(new Rect(site.X, site.Y, site.Width, site.Height))) return false;
            foreach (var anchor in _map.Anchors)
            {
                if (anchor == null) continue;
                var r = anchor.Footprint;
                if (area.Overlaps(new Rect(r.X, r.Y, r.W, r.H))) return false;
            }
            if (_approaches != null)
                foreach (var door in _approaches)
                    if (area.Overlaps(door)) return false;
            foreach (var camp in _map.Camps)
            {
                float x = camp.X / 32f, y = camp.Y / 32f;
                float dx = x - Mathf.Clamp(x, area.xMin, area.xMax);
                float dy = y - Mathf.Clamp(y, area.yMin, area.yMax);
                float radius = Mathf.Max(2.25f, camp.R / 32f);
                if (dx * dx + dy * dy <= radius * radius) return false;
            }
            return true;
        }

        bool BareSand(int x, int y, List<Site> sites)
        {
            if (!ClearFitting(new Rect(x - 1, y - 1, 3, 3), sites)) return false;
            foreach (var prop in _map.Props)
            {
                float dx = x + .5f - prop.X / 32f, dy = y + .5f - prop.Y / 32f;
                if (dx * dx + dy * dy < 4) return false;
            }
            return true;
        }

        void PaintSand(List<Site> sites)
        {
            var arena = _map.Coliseum;
            if (!HasArena || arena == null) return;
            int prevX = -100, prevY = -100;
            for (int i = 0; i < 2; ++i)
            {
                string id = i == 0 ? "Gap/ColiseumFightScars" : "Gap/ColiseumRakeMarks";
                if (!_book.TryGetValue(id, out var paint)) continue;
                float fraction = i == 0 ? .28f : .72f;
                int tx = Mathf.FloorToInt(arena.X + arena.W * fraction);
                int ty = Mathf.FloorToInt(arena.Y + arena.H * fraction);
                int best = int.MaxValue, bx = -1, by = -1;
                for (int y = ty - 3; y <= ty + 3; y++)
                for (int x = tx - 3; x <= tx + 3; x++)
                {
                    if (x <= arena.X || y <= arena.Y || x >= arena.X + arena.W - 1 ||
                        y >= arena.Y + arena.H - 1) continue;
                    int dx = x - tx, dy = y - ty, score = dx * dx + dy * dy;
                    if (score >= best || (x - prevX) * (x - prevX) + (y - prevY) * (y - prevY) < 16) continue;
                    if (!BareSand(x, y, sites)) continue;
                    best = score; bx = x; by = y;
                }
                if (bx < 0) continue;
                Show(Template(paint), Foot(bx + .5f, by + .5f), Quaternion.identity, Vector3.one, _stone);
                prevX = bx; prevY = by;
            }
        }
    }
}
