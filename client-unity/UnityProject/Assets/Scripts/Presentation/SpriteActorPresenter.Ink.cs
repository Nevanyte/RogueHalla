using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Use the delivered archetype and the live figure's equipment. Never resurrect a hidden cue.</summary>
    public sealed partial class SpriteActorPresenter
    {
        InkTraces _traces;

        internal void FigureOrigin(uint id, WireArchetype[] table, byte code)
        {
            if (_sculpture == null || !_active.TryGetValue(id, out var a) || a.Figure == null) return;
            var row = WireArchetype.Find(table, code);
            HitZoneModel.Origin(0, 0, row?.Hull ?? 0, row?.Chest ?? 0, out _, out float y);
            a.Figure.BrushChest = -y * ArenaView.Scale;
        }

        internal void PaintDrawnBow(InkCanvas brush, uint id)
        {
            if (_sculpture == null || !_active.TryGetValue(id, out var a) || !a.Fade.Local ||
                !a.VisibleForCombatCue || !a.Root.activeSelf || a.Dead || a.Figure == null ||
                a.DrawStartedAt == 0 || a.WeaponId != Roguehalla.Net.WeaponId.Bow || a.Figure.Pose != "Draw") return;
            _traces ??= new InkTraces();
            float pull = (Time.unscaledTime - a.WindupAt) * 4;
            if (a.Figure.HeldBow(_traces, pull, out var sample))
                brush.Wield(sample, a.Figure.Root.position, -a.Figure.Heading, -1, id, false);
        }

        internal bool PaintFigure(InkCanvas brush, uint id, InkMove move, Vector3 at, float turn,
            float phase, bool windup, int palette, uint seed, bool crowded)
        {
            if (_sculpture == null || !_active.TryGetValue(id, out var a) || a.Figure == null) return false;
            if (!a.VisibleForCombatCue || !a.Root.activeSelf || a.Dead) return true;
            _traces ??= new InkTraces();
            if (a.Figure.BrushPose(_traces, move, windup, phase, out var pose))
                brush.Wield(pose, at, turn, palette, seed, crowded);
            // A visible model with a cancelled or superseded cue must never fall through to a generic swing.
            return true;
        }
    }
}
