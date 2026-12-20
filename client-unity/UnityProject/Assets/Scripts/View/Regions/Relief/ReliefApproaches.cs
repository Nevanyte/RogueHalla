using System.Collections.Generic;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Reserves a clear view of the first two steps at each recognised door.</summary>
    public sealed partial class RegionRelief
    {
        // Used once while dressing the room. This mask never enters the map or the walk model.
        List<Rect> _approaches;

        void Approach(int x, int y, int left, int top, int width, int height)
        {
            if (x < left || y < top || x >= left + width || y >= top + height) return;
            int dx = x == left ? -1 : x == left + width - 1 ? 1 : 0;
            int dy = y == top ? -1 : y == top + height - 1 ? 1 : 0;
            if (dx == 0 && dy == 0) return;
            _approaches ??= new List<Rect>();
            _approaches.Add(Rect.MinMaxRect(x + Mathf.Min(0, dx * 2), y + Mathf.Min(0, dy * 2),
                x + 1 + Mathf.Max(0, dx * 2), y + 1 + Mathf.Max(0, dy * 2)));
        }

        void ReserveDoors(Site site)
        {
            if (site.IsAnchor)
            {
                foreach (var anchor in _map.Anchors)
                {
                    if (anchor?.Entrance == null) continue;
                    var r = anchor.Footprint;
                    if (r.X != site.X || r.Y != site.Y || r.W != site.Width || r.H != site.Height) continue;
                    foreach (var tile in anchor.Entrance) Approach(tile.X, tile.Y, r.X, r.Y, r.W, r.H);
                }
                return;
            }
            // Small buildings have no entrance word. Only the matched floor on an
            // outside edge is a threshold. Ignored corner cells are left untouched.
            for (int y = 0; y < site.Height; y++)
            for (int x = 0; x < site.Width; x++)
                if (site.Fit.Pattern[y * site.Width + x] == '.')
                    Approach(site.X + x, site.Y + y, site.X, site.Y, site.Width, site.Height);
        }

        void ReserveGates()
        {
            if (!HasArena) return;
            var a = _map.Coliseum;
            foreach (var gate in a.Gates)
            foreach (var tile in gate.Tiles)
                Approach(tile.X, tile.Y, a.X, a.Y, a.W, a.H);
        }

        // The mouth shadow was painted as an alpha gradient. RHG1 stores opaque
        // pigment, so transfer its footprint to the existing soft contact wash.
        void PaintThreshold(Entry part, Vector3 foot, Quaternion turn, Vector3 size)
        {
            Vector3 half = part.Step * 32767.5f;
            Vector3 centre = turn * Vector3.Scale(part.Low + half, size);
            Vector3 radius = turn * half;
            float x = foot.x + centre.x;
            float y = -foot.y / ArenaView.GroundSquash + centre.z;
            Stamp(_shade, x, y, Mathf.Abs(radius.x) + .83f, Mathf.Abs(radius.z) + .83f, .89f);
        }

        // A rock can be rooted beside a gate and still reach across it. Project the
        // rotated template bounds into the same top-down plane as the roof cutaways.
        bool HidesApproach(Entry entry, float x, float y, Quaternion turn, Vector3 size)
        {
            if (_approaches == null) return false;
            Vector3 half = entry.Step * 32767.5f;
            Vector3 centre = turn * Vector3.Scale(entry.Low + half, size);
            Vector3 u = turn * Vector3.right * (half.x * size.x);
            Vector3 v = turn * Vector3.forward * (half.z * size.z);
            float rx = Mathf.Abs(u.x) + Mathf.Abs(v.x);
            float ry = Mathf.Abs(u.z) + Mathf.Abs(v.z);
            float high = Mathf.Max(0, centre.y + half.y * size.y);
            x += centre.x;
            y += centre.z;
            var bounds = Rect.MinMaxRect(x - rx, y - ry - high * .80228f, x + rx, y + ry);
            foreach (Rect opening in _approaches)
                if (opening.Overlaps(bounds)) return true;
            return false;
        }
    }
}
