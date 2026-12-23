using System.Collections.Generic;
using Roguehalla.Net;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>
    /// The server gives every non-player actor a new id on every tick. This is the one place that carries what the client shows for
    /// such an actor (art, figure, cues, timers) from its old id to its new one, when which new row it is cannot be mistaken.
    /// </summary>
    public sealed partial class SpriteActorPresenter
    {
        // Half a map tile in a single observation. The fade matcher (TryContinue) has a much wider range and drops the cues.
        const float SuccessorRadius = 16f, BodyRadius = 4f;

        readonly List<KeyValuePair<uint, uint>> _renewed = new List<KeyValuePair<uint, uint>>(32);

        /// <summary>The id that <paramref name="old"/> was carried to by the last <see cref="Retain"/>, for marks the caller keys by id.</summary>
        internal bool TryRenewed(uint old, out uint next)
        {
            foreach (var pair in _renewed)
                if (pair.Key == old) { next = pair.Value; return true; }
            next = 0; return false;
        }

        // Every pair is decided against the drawn state before any art moves, then the moved ids leave the departures.
        void CarrySuccessors(List<InterpActor> observed)
        {
            _renewed.Clear();
            if (observed == null || !ContinuityEnabled || _remove.Count == 0) return;
            foreach (uint outgoing in _remove)
            {
                Art art = _active[outgoing];
                if (art.Kind == ActorKind.Player) continue;
                uint next = 0;
                foreach (var row in observed)
                {
                    if (!CanSucceed(art, row, observed)) continue;
                    if (next != 0 || OtherDepartureMatches(outgoing, row, observed)) { next = 0; break; }
                    next = row.Id;
                }
                if (next != 0) _renewed.Add(new KeyValuePair<uint, uint>(outgoing, next));
            }
            foreach (var pair in _renewed)
            {
                Art art = _active[pair.Key];
                _active.Remove(pair.Key); _active.Add(pair.Value, art);
                art.Fade.Id = pair.Value;
                _remove.Remove(pair.Key);
                if (IsCreature(art.Kind)) MobArt.Continued++;
            }
        }

        bool OtherDepartureMatches(uint outgoing, in InterpActor row, List<InterpActor> observed)
        {
            foreach (uint other in _remove)
                if (other != outgoing && CanSucceed(_active[other], row, observed)) return true;
            return false;
        }

        // Corpses claim dead rows first. A body does not move, so it takes the nearest one where it lies, and a living departure
        // leaves that row alone. A creature that dies this tick still has its own dead row, even beside a corpse.
        bool CanSucceed(Art art, in InterpActor row, List<InterpActor> observed)
        {
            if (_active.ContainsKey(row.Id) || !SameVisibleBody(art, row)) return false;
            if (!IsDeadRow(row)) return true;
            if (art.Dead) return NearestDeadRow(art, row, observed);
            foreach (uint other in _remove)
                if (_active[other].Dead && CanSucceed(_active[other], row, observed)) return false;
            return true;
        }

        bool NearestDeadRow(Art art, in InterpActor row, List<InterpActor> observed)
        {
            float distance = DrawnDistanceSquared(art, row.X, row.Y);
            if (distance > BodyRadius * BodyRadius) return false;
            foreach (var other in observed)
                if (IsDeadRow(other) && !_active.ContainsKey(other.Id) && SameVisibleBody(art, other) &&
                    DrawnDistanceSquared(art, other.X, other.Y) < distance) return false;
            return true;
        }

        static bool IsDeadRow(in InterpActor row) => row.Status == ActorStatus.Dead || row.Status == ActorStatus.Mia;

        static bool SameVisibleBody(Art art, in InterpActor row)
        {
            if (row.Kind == ActorKind.Player || art.Kind != row.Kind || (art.Dead && !IsDeadRow(row)) ||
                row.MobType != art.MobType || row.Faction != art.Faction || row.Weapon != art.WeaponId ||
                Indicators.HiddenAlpha(row.Effects, false) <= 0f)
                return false;
            return !BeyondSuccessorRadius(art, row.X, row.Y);
        }

        static bool BeyondSuccessorRadius(Art art, float x, float y) =>
            DrawnDistanceSquared(art, x, y) > SuccessorRadius * SuccessorRadius;

        static float DrawnDistanceSquared(Art art, float x, float y)
        {
            Vector3 drawn = art.Root.transform.position;
            float dx = x - drawn.x / ArenaView.Scale;
            float dy = y + drawn.y / (ArenaView.Scale * ArenaView.GroundSquash);
            return dx * dx + dy * dy;
        }
    }
}
