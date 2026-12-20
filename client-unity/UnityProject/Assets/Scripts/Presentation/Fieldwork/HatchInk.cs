using System;
using System.Collections.Generic;
using Roguehalla.Net;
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
        const ulong ShellKey = 1UL << 33;
        IReadOnlyList<PropView> _priorOffers;
        uint _priorTick, _priorViewer;
        object _priorWelcome;

        // item_view.rs renews the entire handle block when a cue changes. Only the
        // hinge pose can continue at a visible point. Input always uses the new row.
        public void ObserveShellRenewals(CollectionsView view)
        {
            var rows = view?.Props;
            uint tick = view?.Tick ?? 0;
            if (!_calm && tick > _priorTick && Viewer == _priorViewer && ReferenceEquals(Welcome, _priorWelcome)
                && rows != null && rows.Count > 0 && _priorOffers != null && _priorOffers.Count > 0
                && rows[0].Handle.Value > _priorOffers[_priorOffers.Count - 1].Handle.Value)
            {
                for (int i = 0; i < rows.Count; i++)
                {
                    var item = rows[i];
                    if (item.Kind != PropAppearance.RebirthEgg || !item.Hatching) continue;
                    uint prior = OnlyShellAt(_priorOffers, in item);
                    if (prior == 0 || !_hinges.TryGetValue(ShellKey | prior, out var pose)) continue;
                    if (pose.Frame + 1 != _frame || OnlyShellAt(rows, in item) == 0) continue;
                    _hinges[ShellKey | item.Handle.Value] = pose;
                }
            }
            _priorOffers = rows;
            _priorTick = tick;
            _priorViewer = Viewer;
            _priorWelcome = Welcome;
        }

        // Coordinates come from the same quantized grid. Nearby and stacked
        // shells are distinct. An ambiguous first sight uses the delivered pose.
        static uint OnlyShellAt(IReadOnlyList<PropView> rows, in PropView item)
        {
            uint token = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Kind != PropAppearance.RebirthEgg || row.X != item.X || row.Y != item.Y) continue;
                if (token != 0 || row.Handle.Value == 0) return 0;
                token = row.Handle.Value;
            }
            return token;
        }

        // First sight and reduced motion show the current state immediately.
        // A newly observed public transition starts the existing lift once.
        Vector2 Hatching(uint token, bool raised)
        {
            ulong id = token | ShellKey;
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
