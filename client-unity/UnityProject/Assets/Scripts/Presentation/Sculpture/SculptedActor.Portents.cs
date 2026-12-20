using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>
    /// Accent a visible preparation before the existing displacement lookup.
    /// A release, recovery, reduced-motion frame or unrecognised rig uses its
    /// original time. Only an observed release can advance the sequence.
    /// </summary>
    internal sealed partial class SculptedActor
    {
        static float PreparationTime(string id, float time, float limit)
        {
            if (!(time > 0 && time < limit)) return time;
            float t = time / limit;
            float cue;
            switch (id)
            {
                case "Wyrmling": cue = Mathf.Pow(t, 1.45f); break;
                case "AshDrake": cue = 1 - Mathf.Pow(1 - t, 1.7f); break;
                case "Executioner": cue = Mathf.SmoothStep(0, 1, t / .52f); break;
                case "Gaoler": cue = Mathf.SmoothStep(0, 1, t / .82f); break;
                case "RatOgre": cue = 1 - Mathf.Pow(1 - t, 1.55f); break;
                case "PoxBehemoth": cue = Mathf.Pow(t, 1.35f); break;
                case "GlacialWarden": cue = Mathf.SmoothStep(0, 1, t / .72f); break;
                case "AvalancheTroll": cue = Mathf.Pow(t, 1.85f); break;
                case "BloodSaint": cue = Mathf.SmoothStep(0, 1, t / .78f); break;
                case "Archon": cue = Mathf.Pow(t, 1.30f); break;
                default: return time;
            }
            // Retain some forward travel even in the headsman's held pose.
            return Mathf.Lerp(time, cue * limit, id == "Executioner" ? .84f : .72f);
        }

        // The fresh sample on each frame restores the rest scale and rotation.
        // Discard a cue when a bank changes its hierarchy.
        bool AccentLeaf(int i, string name, int parent)
        {
            return i < _joints.Length && i < _field.info.nodes.Length && _joints[i] &&
                _field.info.nodes[i] == name && _field.info.parents[i] == parent &&
                _joints[i].childCount == 0;
        }

        static readonly string[] WingNames =
        {
            "Wing hinge 1 0", "Wing hinge 1 1", "Wing hinge 1 2",
            "Wing hinge -1 0", "Wing hinge -1 1", "Wing hinge -1 2"
        };

        void FanWings(float angle)
        {
            if (_joints.Length != 13 || !_face) return;
            for (int i = 7; i <= 12; i++)
                if (!AccentLeaf(i, WingNames[i - 7], 5)) return;
            for (int i = 7; i <= 12; i++)
            {
                var wing = _joints[i];
                var axis = wing.parent.InverseTransformDirection(_face.up);
                // Keep the outer and inner feather groups from becoming parallel.
                float layer = 1 - .16f * ((i - 7) % 3);
                wing.localRotation = Quaternion.AngleAxis((i <= 9 ? angle : -angle) * layer, axis)
                    * wing.localRotation;
            }
        }

        void ChargeAccent(float t)
        {
            if (!(t > 0 && t < 1)) return;
            switch (_field.info.id)
            {
                case "AshDrake":
                    if (AccentLeaf(4, "Coal flare", 3))
                        _joints[4].localScale *= 1 + .16f * Pulse(t);
                    break;
                case "GlacialWarden":
                    if (AccentLeaf(5, "Locking ice fracture", 4))
                        _joints[5].localScale *= 1 - .08f * Pulse(t);
                    break;
                case "Archon":
                    FanWings(-6.5f * Pulse(t));
                    break;
            }
        }

        void EndPreparationWash()
        {
            if (_field == null || _field.Preparation == Vector3.zero || !_body) return;
            _paint.SetVector(PreparationPigment.Property, Vector4.zero);
            _body.SetPropertyBlock(_paint);
        }

        static float Pulse(float t)
        {
            float wave = Mathf.Sin(Mathf.PI * t);
            return wave * wave;
        }
    }
}
