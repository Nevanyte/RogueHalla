using System.Collections.Generic;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Separate visible name clusters on the orthographic 3D field while leaving feet and body cues in place.</summary>
    public sealed partial class SpriteActorPresenter
    {
        struct Readout
        {
            internal int Index, Rank, Serial;
            internal Rect Shape;
            internal float Height;
            internal Vector2 Previous;
            internal bool Continued;
        }

        readonly List<Readout> _readouts = new List<Readout>();
        readonly List<Vector2> _readoutPoses = new List<Vector2>();
        readonly List<Vector2> _bestReadoutPoses = new List<Vector2>();
        readonly List<Rect> _readoutParts = new List<Rect>();
        readonly List<Rect> _taken = new List<Rect>();
        const float LabelGap = .066f;
        const float SideReach = 2.85f;

        static bool JoinedTrack(Art a) => !a.LayoutPack && a.HpBack.enabled && a.Ind != null && a.Ind.NameActive;

        // The full public trough, health and barrier move as one. Keep a pack's
        // individual bars on its members when the pack shares a single name.
        static Vector3 TrackTop(Art a)
        {
            var at = a.Ind.NameBasePosition;
            // NameBasePosition is the centre of the name. Preserve the
            // authored name-to-track distance for fitted 3D readouts.
            float gap = a.ReadoutCrown > 0
                ? OverheadStack.ToUnits(45.2f - OverheadIndicators.NameInset + 11f * .5f - 33.2f) * ActorVisualScale
                : .268f;
            return new Vector3(at.x, Mathf.Max(a.TrackAnchor.y, at.y - gap), a.TrackAnchor.z);
        }

        static void FollowName(Art a)
        {
            if (!JoinedTrack(a)) return;
            var at = TrackTop(a) + new Vector3(a.LayoutSide, a.LayoutLift, 0);
            ShiftTrack(a, at);
        }

        static void ShiftTrack(Art a, Vector3 at)
        {
            var delta = at - a.HpBack.transform.position;
            if (delta.sqrMagnitude < 1e-10f) return;
            a.HpBack.transform.position = at;
            if (a.Hp.enabled) a.Hp.transform.position += delta;
            if (a.Barrier.enabled) a.Barrier.transform.position += delta;
            a.OutHp.SyncFollow(1f, AtmosphereShadows.GroundIsDark(at.x, -at.y / ArenaView.GroundSquash));
        }

        Rect ReadoutBounds(Art art, int box)
        {
            var at = art.Ind.NameBasePosition;
            var extent = new Vector2(art.Ind.NameWorldWidth, art.Ind.NameWorldHeight);
            var lower = (Vector2)at - extent * .5f;
            var upper = lower + extent;
            if (JoinedTrack(art))
            {
                var track = (Vector2)TrackTop(art);
                var half = (Vector2)art.HpBack.bounds.extents;
                lower = Vector2.Min(lower, track - half);
                upper = Vector2.Max(upper, track + half);
            }
            float target = _layout.Target(box);
            for (int p = 0; p < _layout.PartCount(box); p++)
            {
                _layout.PartRect(box, p, true, out float x0, out float y0, out float x1, out float y1);
                lower = Vector2.Min(lower, new Vector2(x0, y0 - target));
                upper = Vector2.Max(upper, new Vector2(x1, y1 - target));
            }
            // Include the fitted 3D badges. A bounty can push the upper row higher than the base layout.
            if (!art.LayoutPack)
            {
                _readoutParts.Clear();
                art.Ind.AddOverheadObstacles(_readoutParts);
                Vector2 offset = art.Ind.NameWorldPosition - at;
                foreach (var part in _readoutParts)
                {
                    if (part.width <= 0f || part.height <= 0f) continue;
                    lower = Vector2.Min(lower, part.min - offset);
                    upper = Vector2.Max(upper, part.max - offset);
                }
            }
            return new Rect(lower.x - LabelGap * .5f, lower.y - LabelGap * .5f,
                upper.x - lower.x + LabelGap, upper.y - lower.y + LabelGap);
        }

        void ArrangeReadouts(float dt)
        {
            _taken.Clear();
            _readouts.Clear();
            _readoutPoses.Clear();
            _bestReadoutPoses.Clear();
            ReserveFigures();
            foreach (var pair in _active)
            {
                var a = pair.Value;
                if (a.Stamp != _stamp || a.Dead || !a.Root.activeInHierarchy || a.HpBack == null || !a.HpBack.enabled) continue;
                if (!JoinedTrack(a))
                {
                    if (a.ReadoutCrown > 0) FitMemberTrack(a);
                    _taken.Add(CombatHudPlacement.FromBounds(a.HpBack.bounds));
                }
                a.Ind?.AddBodyBadges(_taken);
            }
            int tracks = _taken.Count;
            for (int i = 0; i < _boxArts.Count; i++)
            {
                var art = _boxArts[i];
                var facts = art.IndFacts;
                var entry = new Readout
                {
                    Index = i, Serial = art.LayoutKey, Shape = ReadoutBounds(art, i),
                    Rank = facts.Local ? 0 : facts.Elite ? 1 : !facts.Mob ? 2 : 3
                };
                entry.Continued = art.ReadoutStamp == _stamp - 1 && art.ReadoutKey == entry.Serial;
                entry.Previous = entry.Continued ? art.ReadoutOffset : Vector2.zero;
                // The lower label gets its own column first. Ignore tiny changes in depth.
                float height = entry.Shape.center.y;
                if (!entry.Continued || Mathf.Abs(height - art.ReadoutHeight) > .03f) art.ReadoutHeight = height;
                entry.Height = art.ReadoutHeight;
                _readouts.Add(entry);
                _bestReadoutPoses.Add(Vector2.zero);
                _readoutPoses.Add(Vector2.zero);
            }

            // Test another order only when a small group crosses and a name would
            // otherwise change rows abruptly. Keep the local and elite priorities
            // fixed in every pass. Reuse the same lists for every camera draw.
            float bestCost = float.PositiveInfinity;
            int attempts = _readouts.Count > 2 && _readouts.Count <= 9 && !UiMotion.Reduced ? 3 : 1;
            for (int pass = 0; pass < attempts; pass++)
            {
                SortReadouts(pass);
                if (_taken.Count > tracks) _taken.RemoveRange(tracks, _taken.Count - tracks);
                float cost = RateReadouts(dt, out float worst);
                if (cost >= bestCost) continue;
                bestCost = cost;
                for (int i = 0; i < _readouts.Count; i++) _bestReadoutPoses[i] = _readoutPoses[i];
                if (worst < .25f && bestCost < 1000f) break;
            }

            foreach (var item in _readouts)
            {
                var art = _boxArts[item.Index];
                var pose = _bestReadoutPoses[item.Index];
                art.LayoutStamp = _stamp; art.LayoutLift = art.LayoutTarget = pose.y; art.LayoutSide = pose.x;
                art.ReadoutOffset = pose; art.ReadoutStamp = _stamp; art.ReadoutKey = item.Serial;
                _nameRects.Add(Moved(item.Shape, pose));
            }
        }

        float RateReadouts(float dt, out float worst)
        {
            float cost = 0f;
            worst = 0f;
            foreach (var item in _readouts)
            {
                Vector2 pose = FindReadout(item, item.Previous, out bool visible);
                if (visible)
                {
                    if (item.Continued && !UiMotion.Reduced && dt > 0f)
                    {
                        pose = ClearStep(item, pose, 9f * dt);
                    }
                    var box = Moved(item.Shape, pose);
                    if (!ReadoutFree(box)) cost += 2000f;
                    _taken.Add(box);
                }
                _readoutPoses[item.Index] = pose;
                float change = (pose - item.Previous).sqrMagnitude;
                if (item.Continued) worst = Mathf.Max(worst, change);
                cost += change + .08f * pose.sqrMagnitude;
            }
            return cost + 4f * worst;
        }

        void SortReadouts(int pass)
        {
            for (int i = 1; i < _readouts.Count; i++)
            {
                var current = _readouts[i];
                int at = i;
                while (at > 0 && After(_readouts[at - 1], current, pass))
                {
                    _readouts[at] = _readouts[at - 1];
                    at--;
                }
                _readouts[at] = current;
            }
        }

        static bool After(Readout a, Readout b, int pass)
        {
            if (a.Rank != b.Rank) return a.Rank > b.Rank;
            if (pass == 0 && a.Height != b.Height) return a.Height > b.Height;
            return pass == 2 ? a.Serial < b.Serial : a.Serial > b.Serial;
        }

        static Rect Moved(Rect r, Vector2 offset) { r.position += offset; return r; }

        Rect ReadoutView()
        {
            var half = _viewHalf - new Vector2(5f, 6f);
            return new Rect(_viewCentre - half, half * 2);
        }

        bool ReadoutFree(Rect rect)
        {
            if (_cullFigures)
            {
                var view = ReadoutView();
                if (rect.xMin < view.xMin || rect.xMax > view.xMax || rect.yMax > view.yMax) return false;
            }
            foreach (var other in _taken) if (rect.Overlaps(other)) return false;
            return true;
        }

        Vector2 FindReadout(Readout entry, Vector2 previous, out bool visible)
        {
            var shape = entry.Shape;
            var view = ReadoutView();
            var normal = new Vector2(0, _layout.Lift(entry.Index));
            // Never drag an off-screen name in from beyond the camera.
            visible = !_cullFigures || view.Contains(_boxArts[entry.Index].Ind.NameBasePosition);
            if (!visible) return normal;
            // Retain a clear route toward the actor if an intervening label
            // cuts off the direct path. Opening a gap must not flip sides.
            bool clear = ReadoutFree(shape);
            bool practiceTarget = _boxArts[entry.Index].IndFacts.Dummy;
            if (clear && (practiceTarget || previous == Vector2.zero ||
                ReadoutFree(Moved(shape, Vector2.MoveTowards(previous, Vector2.zero, .20f)))))
                return Vector2.zero;

            // Two identical practice names quickly look swapped beyond a shoulder.
            float reach = entry.Rank == 0 ? 1.08f : practiceTarget ? 1.24f : SideReach;
            float minX = -reach, maxX = reach;
            float maxY = OverheadBoxLayout.MaxLift;
            if (_cullFigures)
            {
                minX = Mathf.Max(minX, view.xMin - shape.xMin);
                maxX = Mathf.Min(maxX, view.xMax - shape.xMax);
                maxY = Mathf.Clamp(view.yMax - shape.yMax, 0f, maxY);
            }
            if (minX > maxX) return normal;
            float best = float.PositiveInfinity;
            Vector2 chosen = normal;
            // Prefer the actor's own column. When it is occupied, try the nearest
            // free side of each neighbouring label, then the previous position.
            EvaluateReadout(shape, Mathf.Clamp(0, minX, maxX), maxY, previous, ref chosen, ref best);
            // Preserve the local column unless an intervening figure would
            // put this name over a different head.
            if (entry.Rank == 0 && ((chosen.y < .45f && best < 20f) || _boxArts[entry.Index].ReadoutCrown <= 0f)) return chosen;
            for (int i = 0; i < _taken.Count; i++)
            {
                var near = _taken[i];
                if (near.yMax < shape.yMin || near.yMin > shape.yMax + maxY) continue;
                float left = near.xMin - shape.xMax - .005f;
                float right = near.xMax - shape.xMin + .005f;
                if (left >= minX && left <= maxX) EvaluateReadout(shape, left, maxY, previous, ref chosen, ref best);
                if (right >= minX && right <= maxX) EvaluateReadout(shape, right, maxY, previous, ref chosen, ref best);
            }
            if (previous.x != 0f)
            {
                float x = Mathf.Clamp(previous.x, minX, maxX);
                EvaluateReadout(shape, x, maxY, previous, ref chosen, ref best);
                EvaluateReadout(shape, Mathf.Clamp(Mathf.MoveTowards(x, 0, .2f), minX, maxX), maxY, previous, ref chosen, ref best);
            }
            if (best > 1f)
            {
                EvaluateReadout(shape, minX, maxY, previous, ref chosen, ref best);
                EvaluateReadout(shape, maxX, maxY, previous, ref chosen, ref best);
                EvaluateReadout(shape, Mathf.Clamp(previous.x + .34f, minX, maxX), maxY, previous, ref chosen, ref best);
                EvaluateReadout(shape, Mathf.Clamp(previous.x - .34f, minX, maxX), maxY, previous, ref chosen, ref best);
            }
            return chosen;
        }

        void EvaluateReadout(Rect rect, float x, float limit, Vector2 previous, ref Vector2 chosen, ref float best)
        {
            ScoreReadout(rect, x, 0, limit, previous, ref chosen, ref best);
            // A raised name can slide along a neighbour without dropping behind it.
            if (previous.y > .20f)
                ScoreReadout(rect, x, Mathf.Min(previous.y - .20f, limit), limit, previous, ref chosen, ref best);
        }

        void ScoreReadout(Rect rect, float x, float baseY, float limit, Vector2 previous, ref Vector2 chosen, ref float best)
        {
            float bottom = rect.yMin;
            rect.x += x;
            rect.y += baseY;
            float excess = Mathf.Max(0f, Mathf.Abs(x) - 2f);
            float cost = x * x * .75f + 4f * (x - previous.x) * (x - previous.x) + 12f * excess * excess;
            if (cost >= best) return;
            for (int pass = 0; pass < 8; pass++)
            {
                float next = rect.yMin;
                foreach (var obstacle in _taken)
                    if (rect.Overlaps(obstacle)) next = Mathf.Max(next, obstacle.yMax + .005f);
                if (next <= rect.yMin) break;
                rect.y = Mathf.Min(next, bottom + limit);
                if (next >= bottom + limit) break;
            }
            float lift = rect.yMin - bottom;
            cost += lift * lift + (lift - previous.y) * (lift - previous.y);
            // A label above a whole second figure looks owned by that figure.
            // Prefer a close side position before paying for such a lift.
            if (lift > .55f) cost += 18f * (lift - .55f) * (lift - .55f);
            // At capacity choose the smallest obscured area. Never drop a visible label.
            foreach (var obstacle in _taken)
            {
                if (!rect.Overlaps(obstacle)) continue;
                float w = Mathf.Min(rect.xMax, obstacle.xMax) - Mathf.Max(rect.xMin, obstacle.xMin);
                float h = Mathf.Min(rect.yMax, obstacle.yMax) - Mathf.Max(rect.yMin, obstacle.yMin);
                cost += 20f + 100f * w * h;
            }
            if (cost >= best) return;
            best = cost; chosen = new Vector2(x, lift);
        }
    }
}
