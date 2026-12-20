using System.Collections.Generic;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Join the two public views after the current actor set is complete. Ambiguous sites remain idle.</summary>
    public sealed partial class SpriteActorPresenter
    {
        // Only the last two presentation passes need storage. Keys are public
        // quest handles. A transport actor ID never identifies a continuing visit.
        Dictionary<uint, SculptedActor.Visit> _lastGivers = new Dictionary<uint, SculptedActor.Visit>();
        Dictionary<uint, SculptedActor.Visit> _thisGivers = new Dictionary<uint, SculptedActor.Visit>();

        string DefaultGiverKey(Art a)
        {
            if (SculptureRegions != null)
            {
                int zone = (int)SculptureRegions.RegionAt(a.Root.transform.position);
                if (zone > 0 && zone < Archivists.Length) return Archivists[zone];
            }
            return "QuestArchivist";
        }

        internal void SeeGivers(QuestView view, object welcome, uint viewer,
            System.Func<float, float, bool> visible, bool reduced)
        {
            if (_sculpture == null) return;
            float now = Now();
            uint frame = unchecked((uint)_stamp);
            _thisGivers.Clear();
            foreach (var a in _active.Values)
            {
                if (a.Kind != ActorKind.QuestGiver || a.Figure == null) continue;
                bool present = a.Stamp == _stamp && !a.Dead && a.GiverHidden >= .99f && a.VisibleForCombatCue &&
                    a.Root.activeInHierarchy && a.Fade.Opacity >= .99f;
                bool shown = present && view?.Available == true && !WorldLabelVisibility.Hidden;
                var row = shown ? GiverAt(view, a.Root.transform.position) : null;
                if (row != null && visible != null && !visible((float)row.GiverX, (float)row.GiverY)) row = null;

                // Only the uniquely joined, publicly available named giver gets
                // the existing fitted Apothecary. All other sites retain the
                // original regional selection.
                bool joined = row != null && row.Handle.IsValid && welcome != null && viewer != 0;
                bool motion = joined && !reduced && !a.GiverReduced;
                SculptedActor.Visit prior = null;
                if (motion && _lastGivers.TryGetValue(row.Handle.Value, out var prev) &&
                    prev.Matches(welcome, viewer, frame, row.Handle.Value, now) &&
                    prev.Definition == row.Def && prev.Label == row.GiverLabel &&
                    prev.East == row.GiverX && prev.South == row.GiverY) prior = prev;
                bool named = joined && row.Def == "bloom-plague" && row.GiverLabel == "Apothecary Nyx";
                bool finish = named && row.State == QuestRowState.Done && row.OwnerCompleted &&
                    prior?.Model == "Apothecary" && (prior.Ready ||
                    (prior.Pose?.key == "Receive" && now - prior.Start < prior.Pose.duration));
                string key = named && (row.State == QuestRowState.Open || finish) ? "Apothecary" : DefaultGiverKey(a);
                if (a.Figure.Key != key)
                {
                    var replacement = _sculpture.Take(a.Root.transform, key, false);
                    // If the special rig is unavailable the current regional model is still valid.
                    if (replacement != null || key != "Apothecary")
                    {
                        RemoveFigure(a);
                        a.Figure = replacement;
                        a.Figure?.Equip(a.WeaponId);
                        PoseFigure(a, a.GiverFacing, a.GiverOrder, a.GiverHidden, a.GiverReduced, a.Figure != null);
                    }
                }

                if (present && reduced && !a.GiverReduced && a.Figure != null)
                    a.Figure.RestGiver(a.GiverFacing, now);
                if (!motion || a.Figure == null) continue;
                if (prior?.Model != a.Figure.Key) prior = null;
                _thisGivers[row.Handle.Value] = a.Figure.SeeGiver(row, view, welcome, viewer, frame,
                    now, a.GiverFacing, prior);
            }
            var swap = _lastGivers;
            _lastGivers = _thisGivers;
            _thisGivers = swap;
            _thisGivers.Clear();
        }

        QuestRowView GiverAt(QuestView view, Vector3 at)
        {
            // Allow sub-pixel coordinate rounding between the snapshot and collection.
            const float pixel = ArenaView.Scale;
            QuestRowView found = null;
            for (int i = 0; i < view.Rows.Count; i++)
            {
                var row = view.Rows[i];
                Vector3 p = ArenaView.WorldPoint((float)row.GiverX, (float)row.GiverY);
                if ((p - at).sqrMagnitude > pixel * pixel) continue;
                if (found != null) return null;
                found = row;
            }
            if (found == null) return null;
            for (int i = 0; i < view.Rows.Count; i++)
            {
                var row = view.Rows[i];
                if (!ReferenceEquals(row, found) && row.Handle.Equals(found.Handle)) return null;
            }
            int count = 0;
            Vector3 centre = ArenaView.WorldPoint((float)found.GiverX, (float)found.GiverY);
            foreach (var art in _active.Values)
                if (art.Kind == ActorKind.QuestGiver &&
                    (art.Root.transform.position - centre).sqrMagnitude <= pixel * pixel) count++;
            return count == 1 ? found : null;
        }
    }
}
