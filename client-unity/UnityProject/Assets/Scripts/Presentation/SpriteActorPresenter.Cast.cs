using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Route a validated Wish to its visible caster. The area and its victims
    /// may be observable independently of that figure.</summary>
    public sealed partial class SpriteActorPresenter
    {
        internal bool OwnsWishPerformance(uint id, byte ability, bool wall) =>
            _active.TryGetValue(id, out var art) && art.VisibleForCombatCue &&
            art.Root.activeSelf && art.Figure != null && art.Figure.OwnsWish(MoveBook.Wish(ability, wall));

        internal void CastPerformance(WireFx fx, bool wall, double sourceMs)
        {
            if (!fx.Caster.HasValue || !_active.TryGetValue(fx.Caster.Value, out var art) ||
                !art.VisibleForCombatCue || !art.Root.activeSelf || art.Figure == null) return;
            art.Figure.ObserveCast(fx, MoveBook.Wish(fx.Ability, wall), sourceMs, Now());
        }

        // Choose a side once. A turn partway through a gesture can move the hand,
        // but should never flip the symbol or drag it through the player's face.
        internal float NoticeSide(uint id) =>
            _active.TryGetValue(id, out var art) && art.VisibleForCombatCue && art.Figure != null &&
            Mathf.Cos(art.Figure.Heading) < -.001f ? -1 : 1;

        internal bool PaintNotice(InkCanvas brush, uint id, InkMove move, Vector3 at,
            float side, float phase, uint seed) =>
            PaintSkillNotice(brush, id, move, at, side, phase, seed, false);

        internal bool PaintSkillNotice(InkCanvas brush, uint id, InkMove move, Vector3 at,
            float side, float phase, uint seed, bool largePotion)
        {
            if (_sculpture == null || !_active.TryGetValue(id, out var art) || art.Figure == null) return false;
            if (art.VisibleForCombatCue && art.Root.activeSelf && !art.Dead)
                brush.Receipt(move, at, side, phase, seed, art.Figure.NoticeGrip(move), largePotion);
            return true;
        }

        internal void RetireWarning(uint caster, byte ability, double start)
        {
            if (!_active.TryGetValue(caster, out var art) || art.Figure == null ||
                !art.Figure.RetireWarning(ability, start)) return;
            // Retire the matching legacy clip timer as well. It must not block
            // a subsequent gesture after a nonspatial terminal.
            if (art.Gesture == MoveBook.Wish(ability, WallGesture))
            {
                art.WishUntil = 0;
                art.Gesture = InkMove.None;
            }
        }

        internal bool FrameStun(uint id, float formed)
        {
            if (_sculpture == null || !_active.TryGetValue(id, out var art) || art.Figure == null) return false;
            if (art.VisibleForCombatCue && !art.Dead && art.Root.activeSelf)
                art.Figure.FreezeAtFeet(_sculpture, formed);
            return true;
        }

        internal void ClearPerformances()
        {
            if (_sculpture == null) return;
            foreach (var pair in _active) pair.Value.Figure?.ClearPerformance();
        }
    }
}
