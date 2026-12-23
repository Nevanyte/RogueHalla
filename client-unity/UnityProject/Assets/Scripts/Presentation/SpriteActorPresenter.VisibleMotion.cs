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
        const float SuccessorRadius = 16f;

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
                    if (_active.ContainsKey(row.Id) || !SameVisibleBody(art, row)) continue;
                    if (next != 0 || OtherDepartureMatches(outgoing, row)) { next = 0; break; }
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

        bool OtherDepartureMatches(uint outgoing, in InterpActor row)
        {
            foreach (uint other in _remove)
                if (other != outgoing && SameVisibleBody(_active[other], row)) return true;
            return false;
        }

        static bool SameVisibleBody(Art art, in InterpActor row)
        {
            bool dead = row.Status == ActorStatus.Dead || row.Status == ActorStatus.Mia;
            if (row.Kind == ActorKind.Player || art.Kind != row.Kind || (art.Dead && !dead) ||
                row.MobType != art.MobType || row.Faction != art.Faction || row.Weapon != art.WeaponId ||
                Indicators.HiddenAlpha(row.Effects, false) <= 0f)
                return false;
            return !BeyondSuccessorRadius(art, row.X, row.Y);
        }

        static bool BeyondSuccessorRadius(Art art, float x, float y)
        {
            Vector3 drawn = art.Root.transform.position;
            float dx = x - drawn.x / ArenaView.Scale;
            float dy = y + drawn.y / (ArenaView.Scale * ArenaView.GroundSquash);
            return dx * dx + dy * dy > SuccessorRadius * SuccessorRadius;
        }
    }
}
