using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>A greeting belongs to one continuous observation of an idle figure. No queued cue survives sight loss.</summary>
    internal sealed partial class SculptedActor
    {
        Visit _visit;

        internal sealed class Visit
        {
            public string Definition, Label, Model;
            public double East, South;
            public float IdleAt;
            public object Welcome;
            public uint Viewer, Row, Frame;
            public float SeenAt, Last, Start;
            public bool Greeted, Ready;
            public double Receipt;
            public FieldRig.Clip Pose, Farewell;

            public void Clear()
            {
                Welcome = null;
                Pose = Farewell = null;
                Ready = Greeted = false;
            }

            public bool Matches(object welcome, uint viewer, uint frame, uint row, float now) =>
                ReferenceEquals(Welcome, welcome) && Viewer == viewer && Row == row &&
                frame == unchecked(Frame + 1) && now >= Last && now - Last <= .24f;

            public bool Continue(object welcome, uint viewer, uint frame, uint row, float now)
            {
                bool same = Matches(welcome, viewer, frame, row, now);
                if (!same)
                {
                    Clear();
                    SeenAt = now;
                    Welcome = welcome;
                    Viewer = viewer;
                    Row = row;
                }
                Last = now;
                Frame = frame;
                return same;
            }

            public void Animate(FieldRig rig, string key, float now, bool lastSale = false)
            {
                Greeted = true;
                Pose = rig.Find(key);
                Start = now;
                Farewell = lastSale ? rig.Find("Dismiss") : null;
            }
        }

        internal void ForgetVisit()
        {
            _visit?.Clear();
            // ClearCues also runs on regular hits. Keep the costume through
            // them and restore the regional mesh on reset or return to the pool.
            if (!_ready && _inBarrow) DressArcher(null, false, false);
        }

        bool _inBarrow;

        internal void DressArcher(FieldObjects field, bool named, bool falling)
        {
            if (Key != "RatOgre" || !(_body is SkinnedMeshRenderer skin)) return;
            // A visible kill can advance the step before the defeat clip finishes.
            // Do not dress an unseen corpse or introduce a new renderer.
            if (falling && _inBarrow && field != null) return;
            var mesh = named ? field?.BarrowArcher(_field.info) : null;
            if (!mesh && !_inBarrow) return;
            if (mesh && _inBarrow && skin.sharedMesh == mesh) return;
            var bounds = skin.localBounds;
            skin.sharedMesh = mesh ? mesh : _field.mesh;
            skin.localBounds = bounds;
            _inBarrow = mesh != null;
        }

        // Rust publishes one merchant per kind. These fields belong to the current seat.
        // Stats sets TradeUsed once. A barter uniquely advances that owner's deadline.
        internal void SeeShop(TradeView trade, TradeKind kind, object welcome, uint viewer,
            uint frame, float now, double serverMs)
        {
            if (trade?.Available != true || welcome == null || viewer == 0)
            {
                ForgetVisit();
                return;
            }
            int count = 0;
            for (int i = 0; i < trade.Merchants.Count; i++)
                if (trade.Merchants[i].Kind == kind) count++;
            if (count != 1) { ForgetVisit(); return; }
            var visit = _visit ??= new Visit();
            bool stats = kind == TradeKind.Stats;
            double receipt = stats ? (trade.TradeUsed ? 1d : 0d) : trade.BarterReadyAt ?? 0;
            bool same = visit.Continue(welcome, viewer, frame, (uint)kind, now);
            if (same && receipt > visit.Receipt && (stats || receipt > serverMs))
                visit.Animate(_field, "Trade", now, stats);
            else if (!visit.Greeted && now - visit.SeenAt >= .32f &&
                     (stats ? !trade.TradeUsed : receipt <= serverMs))
                visit.Animate(_field, "Offer", now);
            visit.Receipt = receipt;
        }

        // The collection and character switches can arrive on separate presentation passes.
        internal void RestGiver(float facing, float now) => Walk(facing, true, now);

        // A public offer may outlive several one-snapshot actor handles. The clock is
        // owned by the row during uninterrupted sight. No old actor or mesh is retained.
        internal Visit SeeGiver(QuestRowView row, QuestView view, object welcome, uint viewer, uint frame,
            float now, float facing, Visit prior)
        {
            var visit = prior ?? new Visit();
            if (prior != null)
            {
                _clock = prior.IdleAt + Mathf.Max(0, now - prior.Last);
                // First render has already used the current delivered transform. Apply
                // only the validated pose to the current rig before queuing a new beat.
                _visit = visit;
                if (!ShowVisit(now)) Walk(facing, false, now);
                _visit = null;
            }
            bool same = visit.Continue(welcome, viewer, frame, row.Handle.Value, now);
            bool open = row.State == QuestRowState.Open && QuestPresentation.ShowsOffer(row);
            bool board = QuestPresentation.IsBoardRow(row);
            bool ready = open && row.OwnerAccepted && row.OwnerReady && !WorldMarks.HasRemoteTurnIn(view, row);
            bool done = row.State == QuestRowState.Done && row.OwnerCompleted && !board;
            if (same && visit.Ready && done)
                visit.Animate(_field, "Receive", now);
            else if (same && !visit.Ready && ready)
                visit.Animate(_field, "Return", now);
            else if (open && !row.OwnerAccepted && !row.Carrier.HasValue &&
                     !visit.Greeted && now - visit.SeenAt >= .38f)
                visit.Animate(_field, "Offer", now);
            if (visit.Pose != null &&
                ((visit.Pose.key == "Offer" && (!open || row.OwnerAccepted || row.Carrier.HasValue)) ||
                 (visit.Pose.key == "Return" && !ready) || (visit.Pose.key == "Receive" && !done)))
                visit.Pose = null;
            visit.Ready = ready;
            visit.Definition = row.Def;
            visit.Label = row.GiverLabel;
            visit.Model = Key;
            visit.East = row.GiverX;
            visit.South = row.GiverY;
            visit.IdleAt = _clock;
            return visit;
        }

        bool ShowVisit(float now)
        {
            if (_visit?.Pose == null) return false;
            var v = _visit;
            float elapsed = now - v.Start;
            if (elapsed >= v.Pose.duration && v.Farewell != null)
            {
                v.Start += v.Pose.duration;
                elapsed = now - v.Start;
                v.Pose = v.Farewell;
                v.Farewell = null;
            }
            if (elapsed < 0 || elapsed >= v.Pose.duration || now - v.Last > .24f)
            {
                v.Pose = v.Farewell = null;
                return false;
            }
            Pose = v.Pose.key;
            // Fade the first and last 90 ms into the ongoing idle breath.
            float weight = Mathf.SmoothStep(0, 1, Mathf.Min(elapsed, v.Pose.duration - elapsed) / .09f);
            if (weight >= 1 || _rest == null || _rest.duration <= 0)
            {
                _field.Sample(v.Pose, elapsed, _joints);
                return true;
            }
            _field.Sample(_rest, Mathf.Repeat(_clock, _rest.duration), _joints);
            CapturePose();
            _field.Sample(v.Pose, elapsed, _joints);
            MixPose(weight);
            return true;
        }
    }
}
