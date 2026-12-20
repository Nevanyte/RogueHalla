using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Local decoration of a displayed pose. No contact, range or target is inferred.</summary>
    internal readonly struct PaintedPose
    {
        internal readonly InkTrace Trace;
        internal readonly InkMove Weapon;
        internal readonly Vector3 Tip;
        internal readonly Vector3? OtherPalm;
        readonly Vector3[] _prefix;
        internal readonly float Frame, Phase, Chest;
        internal readonly bool Preparing;
        internal readonly int Index;
        internal bool Third => Index == 2;

        internal PaintedPose(InkTrace path, InkMove move, Vector3 tip, float frame, float phase,
            float chest, bool preparing, int index, Vector3[] prefix, Vector3? otherPalm)
        {
            Trace = path; Weapon = move; Tip = tip; Frame = frame; Phase = phase;
            Chest = chest; Preparing = preparing; Index = index; _prefix = prefix; OtherPalm = otherPalm;
        }

        internal Vector3 At(float frame)
        {
            // Endpoint registration absorbs joint interpolation and a moving grip. Keep the older
            // samples in the same local frame so a strafe cannot draw a line across a wall or portal.
            float weight = Mathf.Clamp01(1 - Mathf.Abs(Frame - frame) * .41f);
            return Trace.Along(frame, _prefix) + (Tip - Trace.Along(Frame, _prefix)) * weight;
        }
    }

    internal sealed partial class SculptedActor
    {
        internal float BrushChest;
        float _paintFrame = -1;

        // A private draw has a held pose and no Swing. Sample the current nock in
        // the same local frame as the rig, without advancing the attack ordinal.
        internal bool HeldBow(InkTraces library, float pull, out PaintedPose sample)
        {
            sample = default;
            if (_hero == null || _held != Roguehalla.Net.WeaponId.Bow || Pose != "Draw" ||
                !_ready || _deathAt >= 0 || _hidden <= 0 || _opacity <= 0 || !(pull > 0)) return false;
            var key = WeaponPose.Pick(_hero.identity, "Bow", _next, Vector3.zero);
            var trace = library.Find(Key, key);
            if (trace == null || (uint)trace.Joint >= (uint)_hero.joints.Length) return false;
            var tip = trace.Socket(_face, _hero.joints[trace.Joint]);
            if (!(tip.sqrMagnitude < 100)) return false;
            float t = Mathf.Clamp01(pull);
            sample = new PaintedPose(trace, InkMove.Bow, tip, (trace.Mark - 1) * t,
                .81f * t, BrushChest, true, _next, null, null);
            return true;
        }

        internal bool BrushPose(InkTraces library, InkMove move, bool gathering, float phase, out PaintedPose sample)
        {
            sample = default;
            if (move < InkMove.Sword || move > InkMove.Fists || _arm == null ||
                _arm != Tools[(int)move - (int)InkMove.Sword] || _released == gathering ||
                !_ready || _deathAt >= 0 || _hidden <= 0 || _opacity <= 0) return false;
            var trace = library.Find(Key, _hero != null ? _action.name : _motion?.key);
            var joints = _hero != null ? _hero.joints : _joints;
            if (trace == null || (uint)trace.Joint >= (uint)joints.Length) return false;
            bool applied = _paintFrame >= 0 && Pose == trace.Action;
            float frame = applied ? _paintFrame : gathering ? (trace.Mark - 1) * phase : trace.Mark;
            var path = move == InkMove.Shield ? _brace?.History(trace) : null;
            var tip = applied ? trace.Socket(_face, joints[trace.Joint]) : trace.Along(frame, path);
            Vector3? other = null;
            if (_hero != null && gathering && move == InkMove.Wand && applied && _hero.left)
            {
                // Use the current grip, including the stride and shoulder solve.
                // Before the first received pose the tip alone is sufficient.
                var palm = _face.InverseTransformPoint(_hero.left.position);
                if (palm.sqrMagnitude < 25f) other = new Vector3(palm.z, -palm.x, palm.y);
            }
            if (_zombie && trace.Joint == _zRight && Ordinal != 0)
            {
                // The source path was captured on the right arm. Use the mirrored
                // local palm socket on the actual posed left arm for the second blow.
                Vector3 left = new Vector3(tip.x, -tip.y, tip.z);
                if (applied || Pose == "Windup" || Pose == "Recover")
                {
                    var pivot = trace.Pivot;
                    pivot.x = -pivot.x;
                    var local = _face.InverseTransformPoint(_joints[_zLeft].TransformPoint(pivot));
                    left = new Vector3(local.z, -local.x, local.y);
                    tip = trace.Socket(_face, _joints[_zRight]);
                }
                if (!(left.sqrMagnitude < 100)) return false;
                if (Ordinal == 1) tip = left;
                else other = left;
            }
            if (!(tip.sqrMagnitude < 100)) return false;
            sample = new PaintedPose(trace, move, tip, frame, phase, BrushChest, gathering, Ordinal, path, other);
            return true;
        }
    }
}
