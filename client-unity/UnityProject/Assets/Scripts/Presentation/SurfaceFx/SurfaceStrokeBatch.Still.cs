using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>One non-expanding wet print in the existing track budget for a still surface.</summary>
    internal sealed partial class SurfaceStrokeBatch
    {
        internal bool StillPrint(Vector2 p, Vector2 direction, float size, SurfaceKind ground, float at, bool right)
        {
            bool bog = ground == SurfaceKind.Bog;
            if (!bog && ground != SurfaceKind.ShallowWater) return false;
            if (ledger.Capacity == 0 || direction.sqrMagnitude < .001f) return false;
            float radius = size * .52f;
            if (!Safe(p, radius + .08f, ground)) return false;
            Vector2 axis = direction.normalized * size;
            Vector2 cross = new Vector2(-axis.y, axis.x) * (right ? 1 : -1);
            Color32 ink = bog ? new Color32(13, 32, 20, 192) : new Color32(6, 36, 73, 167);
            Color32 rim = bog ? new Color32(170, 194, 96, 163) : new Color32(163, 232, 241, 211);
            // Both scales are one. The only time-varying property is opacity.
            Begin(p, ink, at, bog ? 1.64f : 1.24f, bog ? 1.21f : .94f, 1, 1);
            Sole(axis, cross, ink, 1);
            Lip(axis, cross, .168f, 1, size * 1.1f, rim, false);
            Lip(axis, cross, -.193f, -1, size * .83f, rim, false);
            return Commit(radius);
        }
    }
}
