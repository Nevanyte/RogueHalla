using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Protect the visible upper body in the same layout as its labels.
    /// These are presentation clearances, independent of character contacts.</summary>
    public sealed partial class SpriteActorPresenter
    {
        void ReserveFigures()
        {
            foreach (var pair in _active)
            {
                var a = pair.Value;
                if (a.Stamp != _stamp || a.Dead || a.ReadoutCrown <= 0f ||
                    a.Figure == null || !a.Figure.Root.gameObject.activeInHierarchy) continue;
                var p = a.Root.transform.position;
                float height = a.ReadoutCrown;
                float width = Mathf.Clamp(height * .34f, .23f, .52f);
                // The lowest strip is the footprint shadow. Leave room for the rear
                // edge to pass behind a nearby name, while protecting torso and head.
                _taken.Add(new Rect(p.x - width, p.y + height * .12f, width * 2f, height * .88f));
            }
        }

        // A pack has one name but a separate health track for each visible body.
        // Search a small neighbourhood only when that member's own track is covered.
        void FitMemberTrack(Art a)
        {
            var local = a.TrackAnchor;
            var rect = CombatHudPlacement.FromBounds(a.HpBack.bounds);
            rect.center = local;
            if (ReadoutFree(rect)) return;
            if (_cullFigures && !ReadoutView().Contains(local)) return;
            Vector2 keep = Vector2.zero;
            float best = float.PositiveInfinity;
            const float reach = .62f;
            EvaluateReadout(rect, 0f, reach, Vector2.zero, ref keep, ref best);
            for (int i = 0; i < _taken.Count; ++i)
            {
                var near = _taken[i];
                if (!rect.Overlaps(near)) continue;
                float left = near.xMin - rect.xMax - .005f;
                float right = near.xMax - rect.xMin + .005f;
                if (left >= -reach) EvaluateReadout(rect, left, reach, Vector2.zero, ref keep, ref best);
                if (right <= reach) EvaluateReadout(rect, right, reach, Vector2.zero, ref keep, ref best);
            }
            ShiftTrack(a, local + new Vector3(keep.x, keep.y, 0f));
        }

        // A crossing body can close the straight route between frames. Slide
        // along the closest clear edge first. Never smooth through a name.
        Vector2 ClearStep(Readout entry, Vector2 goal, float step)
        {
            var shape = entry.Shape;
            var start = entry.Previous;
            Vector2 toward = Vector2.MoveTowards(start, goal, step);
            if (ReadoutFree(Moved(shape, toward))) return toward;
            if (_boxArts[entry.Index].ReadoutCrown <= 0f) return goal;
            float best = (goal - start).sqrMagnitude;
            Vector2 chosen = goal;
            // Moving an existing label a short way along the same side is
            // less ambiguous than jumping to the other edge of a neighbour.
            float reach = entry.Rank == 0 || _boxArts[entry.Index].IndFacts.Dummy ? 1.34f : SideReach;
            int count = _taken.Count;
            var target = Moved(shape, toward);
            for (int i = 0; i < count; i++)
            {
                var near = _taken[i];
                if (!near.Overlaps(target)) continue;
                float left = near.xMin - shape.xMax - .005f;
                float right = near.xMax - shape.xMin + .005f;
                float top = near.yMax - shape.yMin + .005f;
                float bottom = near.yMin - shape.yMax - .005f;
                if (left >= -reach) TryEdge(shape, new Vector2(left, toward.y), start, goal, ref best, ref chosen);
                if (right <= reach) TryEdge(shape, new Vector2(right, toward.y), start, goal, ref best, ref chosen);
                if (top <= OverheadBoxLayout.MaxLift) TryEdge(shape, new Vector2(toward.x, top), start, goal, ref best, ref chosen);
                if (bottom >= 0f) TryEdge(shape, new Vector2(toward.x, bottom), start, goal, ref best, ref chosen);
            }
            // Two corners can close together. On a small crossing, also
            // consider positions just above and below the nearby edges.
            if (best > .20f && _readouts.Count <= 9 && count <= 32)
            {
                NearHeight(shape, start.x, start, goal, ref best, ref chosen);
                for (int i = 0; i < count; i++)
                {
                    var near = _taken[i];
                    float left = near.xMin - shape.xMax - .005f;
                    float right = near.xMax - shape.xMin + .005f;
                    if (left >= -reach && left <= reach && Mathf.Abs(left - start.x) < 1.25f)
                        NearHeight(shape, left, start, goal, ref best, ref chosen);
                    if (right >= -reach && right <= reach && Mathf.Abs(right - start.x) < 1.25f)
                        NearHeight(shape, right, start, goal, ref best, ref chosen);
                }
            }
            return chosen;
        }

        void NearHeight(Rect shape, float x, Vector2 start, Vector2 goal, ref float best, ref Vector2 chosen)
        {
            if ((x - start.x) * (x - start.x) >= best) return;
            float low = shape.xMin + x;
            float high = shape.xMax + x;
            TryEdge(shape, new Vector2(x, start.y), start, goal, ref best, ref chosen);
            TryEdge(shape, new Vector2(x, 0f), start, goal, ref best, ref chosen);
            foreach (var near in _taken)
            {
                if (near.xMax <= low || near.xMin >= high) continue;
                float up = near.yMax - shape.yMin + .005f;
                float down = near.yMin - shape.yMax - .005f;
                if (up >= 0f && up <= OverheadBoxLayout.MaxLift) TryEdge(shape, new Vector2(x, up), start, goal, ref best, ref chosen);
                if (down >= 0f && down <= OverheadBoxLayout.MaxLift) TryEdge(shape, new Vector2(x, down), start, goal, ref best, ref chosen);
            }
        }

        void TryEdge(Rect shape, Vector2 at, Vector2 start, Vector2 goal, ref float best, ref Vector2 chosen)
        {
            float cost = (at - start).sqrMagnitude + .035f * (at - goal).sqrMagnitude;
            if (cost >= best || !ReadoutFree(Moved(shape, at))) return;
            best = cost;
            chosen = at;
        }
    }
}
