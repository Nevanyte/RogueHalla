using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Chooses smaller variants of sparse public props and checks their visible extent.</summary>
    internal static class FittingSelection
    {
        internal static string Replacement(string key, RegionProps.Placement prop, int zone, uint choice)
        {
            if (!prop.Shipped || prop.ConcealmentCell || prop.TransitionDetail ||
                (prop.Flags & MapBlob.PropFlagLegacy) != 0 || (choice & 3u) != 0) return null;
            if (zone == (int)RegionId.Holy && prop.Kind == 43 && key == "holy.palm")
                return "Gap/HolyAcacia";
            if (zone == (int)RegionId.Fire && prop.Kind == 7 && key == "fire.basalt.ledge")
                return "Gap/FireCopperRock";
            if (zone == (int)RegionId.Sentenced && (prop.Kind == 15 || prop.Kind == 19) &&
                key == "sent.lantern") return "Gap/SentencedCandelabrum";
            return null;
        }

        // Union the footprint with the full pitched silhouette, including off-centre
        // roots. The local X axis may be reflected and the horizontal axes rotated.
        internal static Rect Projection(Vector3 low, Vector3 high, Quaternion turn, Vector3 size,
            float x, float y)
        {
            var half = (high - low) * .5f;
            var mid = turn * Vector3.Scale(low + half, size);
            var a = turn * Vector3.right * (half.x * size.x);
            var b = turn * Vector3.forward * (half.z * size.z);
            float rx = Mathf.Abs(a.x) + Mathf.Abs(b.x);
            float ry = Mathf.Abs(a.z) + Mathf.Abs(b.z);
            float squash = ArenaView.GroundSquash;
            float lift = Mathf.Sqrt(1 - squash * squash) / squash;
            float up = Mathf.Max(0, mid.y + half.y * size.y) * lift;
            float down = Mathf.Max(0, half.y * size.y - mid.y) * lift;
            return Rect.MinMaxRect(x + mid.x - rx, y + mid.z - ry - up,
                x + mid.x + rx, y + mid.z + ry + down);
        }

        internal static bool Clear(byte[] tiles, byte[] terrain, byte[] bushes, int w, int h,
            int left, int top, int right, int bottom)
        {
            if (tiles == null || w <= 0 || h <= 0 || (long)w * h != tiles.Length ||
                (terrain != null && terrain.Length != tiles.Length) ||
                (bushes != null && bushes.Length != tiles.Length) ||
                left < 0 || top < 0 || right >= w || bottom >= h || left > right || top > bottom) return false;
            for (int y = top; y <= bottom; y++)
            for (int x = left; x <= right; x++)
            {
                int at = y * w + x;
                if (tiles[at] != MapBlob.Floor || terrain != null && terrain[at] != 0 ||
                    bushes != null && bushes[at] != 0) return false;
            }
            return true;
        }
    }
}
