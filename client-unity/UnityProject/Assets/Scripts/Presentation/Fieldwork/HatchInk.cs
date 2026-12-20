using System;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Attach the artist's five rigid fracture axes to one shell and its ink rim.</summary>
    internal static class HatchInk
    {
        public static void Fit(Mesh mesh, Color32[] paint, int vertices)
        {
            if (paint.Length != 2 * vertices) throw new InvalidOperationException("Missing egg contour");
            var axes = new Vector2[paint.Length];
            int seen = 0;
            for (int i = 0; i < vertices; i++)
            {
                // The asset reserves its five small alpha codes for the moving plates.
                byte plate = paint[i].a;
                if (plate == 0) continue;
                if (plate > 5) throw new InvalidOperationException("Unknown shell plate");
                seen |= 1 << (plate - 1);
                float phase = .26f + (plate - 1) * (Mathf.PI * .4f);
                axes[i] = axes[i + vertices] = new Vector2(Mathf.Cos(phase), Mathf.Sin(phase));
                paint[i].a = 0;
            }
            if (seen != 31) throw new InvalidOperationException("Incomplete shell");
            mesh.uv = axes;
            // Exercise the full lifted arc in the renderer's culling bounds.
            mesh.bounds = new Bounds(new Vector3(0, .31f, 0), new Vector3(.88f, .66f, .88f));
        }
    }

    internal sealed partial class FieldObjects
    {
        // A turn needs one continuous public handle. Entering sight or changing to
        // reduced motion shows the current state immediately. Never predict a hatch.
        Vector2 Hatching(uint token, bool raised)
        {
            ulong id = token | (1UL << 33);
            bool known = _hinges.TryGetValue(id, out var history);
            if (!known || _calm || token == 0 || _clock < history.Raised)
                history.Raised = _clock - 1;
            else if (raised && !history.Open)
                history.Raised = _clock;
            history.Frame = _frame;
            history.Open = raised;
            if (token != 0) _hinges[id] = history;
            if (!raised) return Vector2.zero;
            float age = Mathf.Max(0, _clock - history.Raised);
            float progress = _calm ? 1 : Mathf.SmoothStep(0, 1, age / .32f);
            float settle = _calm ? 0 : .082f * Mathf.Sin(_clock * 3.1f);
            float angle = progress * (1.522f + settle);
            return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
        }
    }
}
