using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Attach and release the model with its existing observed actor, including a renewed observation handle.</summary>
    public sealed partial class SpriteActorPresenter
    {
        WardrobeLook _localLook;
        internal WardrobeLook OwnerLook
        {
            get => _localLook;
            set
            {
                if (ReferenceEquals(value, _localLook)) return;
                if (_localLook != null)
                {
                    foreach (var entry in _active) entry.Value.Figure?.Dress(null);
                    foreach (var ghost in _ghosts) ghost.Figure?.Dress(null);
                }
                _localLook = value;
            }
        }
        SculptureCache _sculpture;
        internal SculptureCache Models => _sculpture;
        ObservedHands _hands;
        uint _handId;

        internal void HandState(uint actor, ObservedHands facts)
        {
            _handId = actor;
            _hands = facts;
        }
        internal RegionMap SculptureRegions;
        static readonly string[] Archivists = { "QuestArchivist", "QuestArchivist_Fire", "QuestArchivist_Sentenced",
            "QuestArchivist_Plague", "QuestArchivist_Frost", "QuestArchivist_Holy" };
        internal bool WallGesture;
        bool _cullFigures;
        Vector2 _viewCentre, _viewHalf;

        internal void SculptureViewport(bool valid, Vector3 centre, Vector2 half)
        {
            _cullFigures = valid;
            _viewCentre = centre;
            // Leave space for the tallest wings, weapon reach and smooth camera travel.
            _viewHalf = half + new Vector2(5, 6);
        }

        public void EnableSculpture()
        {
            _sculpture ??= new SculptureCache(_parent);
        }

        public void DisposeSculpture()
        {
            _localLook = null;
            _lastGivers.Clear();
            _thisGivers.Clear();
            if (_sculpture == null) return;
            foreach (var p in _active) RemoveFigure(p.Value);
            foreach (var a in _ghosts) RemoveFigure(a);
            _sculpture.Dispose();
            _sculpture = null;
        }

        static void UseMesh(Art art, bool used)
        {
            art.Body.forceRenderingOff = used;
            if (!used && art.Shadow) art.Shadow.forceRenderingOff = false;
            art.Weapon.forceRenderingOff = used;
            art.WeaponSupport.forceRenderingOff = used;
            art.Cast.forceRenderingOff = used;
            art.OutBody.Quad.forceRenderingOff = used;
            if (art.PoxCenser) art.PoxCenser.forceRenderingOff = used;
            if (used)
            {
                art.Identity.Clear();
                art.Bowstring?.Clear(art.Weapon, art.OutBody);
                art.Manacles?.Hide();
            }
        }

        void RemoveFigure(Art a)
        {
            if (a.Figure != null)
            {
                _sculpture.Rest(a.Figure);
                a.Figure = null;
            }
            if (_sculpture != null && a.Root && a.Body) UseMesh(a, false);
        }

        // The current owner and loadout must be attached before a queued arrow is sampled.
        bool StageFigure(Art a, float hidden)
        {
            if (_sculpture == null) return false;
            string key = SculptureCache.Key(a.Kind, a.Faction, a.MobType, a.WeaponId);
            if (a.Kind == Net.ActorKind.QuestGiver)
            {
                key = DefaultGiverKey(a);
                // SeeGivers revalidates this selection after the complete actor
                // set is present, before the frame is rendered.
                if (a.Figure?.Key == "Apothecary" && hidden > 0 && !a.Dead) key = "Apothecary";
            }
            if (a.Figure != null && a.Figure.Key != key) RemoveFigure(a);
            if (hidden <= 0) { a.Figure?.Reset(); return false; }
            if (_cullFigures && !a.Fade.Local)
            {
                var delta = (Vector2)a.Root.transform.position - _viewCentre;
                if (Mathf.Abs(delta.x) > _viewHalf.x || Mathf.Abs(delta.y) > _viewHalf.y)
                {
                    if (a.Figure != null) RemoveFigure(a);
                    return true;
                }
            }
            a.Figure ??= _sculpture.Take(a.Root.transform, key, a.Kind == Net.ActorKind.Player);
            a.Figure?.Equip(a.WeaponId);
            a.Figure?.Dress(a.Fade.Local && a.Kind == Net.ActorKind.Player ? OwnerLook : null);
            return a.Figure != null;
        }

        void PoseFigure(Art a, float facing, int order, float hidden, bool reduced, bool replace)
        {
            if (_sculpture == null) return;
            if (a.Kind == Net.ActorKind.QuestGiver)
            {
                a.GiverFacing = facing;
                a.GiverHidden = hidden;
                a.GiverOrder = order;
                a.GiverReduced = reduced;
            }
            UseMesh(a, replace);
            if (!replace || a.Figure == null) return;
            float bowPull = a.Fade.Local && a.DrawStartedAt != 0
                ? Mathf.Clamp01((Time.unscaledTime - a.WindupAt) * 4) : -1;
            var hands = a.Fade.Id == _handId && a.Kind == Net.ActorKind.Player ? _hands : default;
            hands.Effects = a.IndFacts.Effects;
            hands.Status = a.Fade.Status;
            if (a.Kind == Net.ActorKind.Player)
            {
                var ground = Surfaces == null || a.Dead ? SurfaceKind.None : Surfaces.SurfaceAt(a.Root.transform.position);
                a.Figure.Underfoot(ground == SurfaceKind.None ? -1f : FloorLuminance(ground));
            }
            a.Figure.Present(Now(), facing, a.WeaponId, a.Dead, a.HoldDeathFrame, reduced,
                order, a.Fade.Opacity, hidden, a.WishTint, a.WishTintAmount, bowPull, hands);
            a.Figure.Title(a.Fade.Local && a.Kind == Net.ActorKind.Player && !a.Dead, Now());
            if (a.Shadow) a.Shadow.forceRenderingOff = a.Figure.LostShadow;
            if (a.Fade.Local && LatencyTrace.Enabled) a.Figure.TraceLocal(a.Fade.Id);
        }

        // Death ink may outlive the living combat cue. Never expose a hidden
        // figure merely because a death record was delivered.
        internal bool HasVisibleFigure(uint id) =>
            _sculpture != null && _active.TryGetValue(id, out var a) &&
            a.Root.activeSelf && a.Figure != null &&
            (a.VisibleForCombatCue || (a.Dead && a.Fade.Opacity > 0f));

        internal bool HasSculpture(uint id) =>
            _sculpture != null && _active.TryGetValue(id, out var a) &&
            a.Root.activeSelf && a.Figure != null && a.VisibleForCombatCue;

        internal void SculptureCue(uint id, InkMove key, float aim, float prep, bool strong)
        {
            if (_sculpture == null || !_active.TryGetValue(id, out var a) || !a.VisibleForCombatCue ||
                !a.Root.activeSelf || a.Figure == null) return;
            a.Figure.Cue(key, aim, prep, Now(), strong);
        }

        internal bool PaintResponse(InkCanvas brush, uint id, InkMove move, byte kind, Vector3 at,
            float turn, float phase, float scale, int palette, uint seed)
        {
            if (_sculpture == null || !InkCanvas.RecipientMove(move, kind) ||
                !_active.TryGetValue(id, out var a) || a.Figure == null) return false;
            if (!a.VisibleForCombatCue || !a.Root.activeSelf || a.Dead) return true;
            if (!a.Figure.ResponsePoint(out var centre)) return true;
            return brush.Recipient(move, kind, at, centre, turn, phase, scale, palette, seed);
        }

        internal bool IsFinishingStroke(uint id) =>
            _sculpture != null && _active.TryGetValue(id, out var a) && a.VisibleForCombatCue &&
            a.Root.activeSelf && a.Figure != null && a.Figure.Finisher(Now());
    }
}
