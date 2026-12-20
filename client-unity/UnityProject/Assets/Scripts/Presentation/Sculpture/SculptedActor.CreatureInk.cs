using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Small windup motions on independently skinned details of regional enemies.</summary>
    internal sealed partial class SculptedActor
    {
        // Call only after a fresh FieldRig.Sample during a delivered windup.
        // The pivot stays fixed. Never rotate a branch carrying a weapon or a foot.
        void InkGather(float progress)
        {
            if (_field == null || !_face || !(progress > 0 && progress < 1)) return;

            void Leaf(int i, string name, int parent, Vector3 direction, float degrees)
            {
                if (!AccentLeaf(i, name, parent)) return;
                var joint = _joints[i];
                var axis = joint.parent.InverseTransformDirection(_face.TransformDirection(direction));
                joint.localRotation = Quaternion.AngleAxis(degrees, axis) * joint.localRotation;
            }

            float Envelope(float bias)
            {
                float s = Mathf.Sin(Mathf.PI * Mathf.Pow(progress, bias));
                return s * s;
            }

            void Panels(float degrees, float bias)
            {
                float open = degrees * Envelope(bias);
                Leaf(11, "Coat tail 1", 10, Vector3.forward, open);
                Leaf(12, "Coat tail -1", 10, Vector3.forward, -open);
            }

            switch (_field.info.id)
            {
                case "EmberImp":
                    Leaf(8, "Imp tail", 3, Vector3.up, 24 * Envelope(0.80f));
                    break;
                case "CinderHound":
                    Leaf(10, "Whiplike tail", 3, Vector3.up, -25 * Envelope(1.35f));
                    break;
                case "FlameCaller":
                    if (AccentLeaf(7, "Brand flame", 6))
                        _joints[7].localScale *= 1 + .24f * Envelope(1.64f);
                    break;
                case "Bailiff":
                    Leaf(11, "Neck and mask", 10, Vector3.right, 10 * Envelope(1.14f));
                    break;
                case "ChainWarden":
                    Leaf(11, "Dragging chain 1", 10, Vector3.forward, 17 * Envelope(1.32f));
                    Leaf(12, "Dragging chain -1", 10, Vector3.forward, -12 * Envelope(.91f));
                    break;
                case "Inquisitor":
                    Panels(27, 1.28f);
                    break;
                case "Pardoner":
                    Panels(14, .83f);
                    break;
                case "PlagueRat":
                    Leaf(17, "Tail base", 16, Vector3.up, -31 * Envelope(1.19f));
                    break;
                case "Bloatfly":
                    Leaf(11, "Wing hinge", 4, Vector3.forward, -27 * Envelope(.80f));
                    Leaf(12, "Wing hinge.001", 4, Vector3.forward, 27 * Envelope(.80f));
                    break;
                case "RotMonk":
                    Leaf(11, "Neck and mask", 10, Vector3.right, 12 * Envelope(.76f));
                    break;
                case "MiasmaWitch":
                    Leaf(11, "Coat tail 1", 10, Vector3.up, -29 * Envelope(1.62f));
                    Leaf(12, "Coat tail -1", 10, Vector3.up, 21 * Envelope(.90f));
                    break;
                case "FrostbowSentry":
                    // Thicken the pigment across the cord. The Y axis runs
                    // from the nock to the limb and keeps its sampled length.
                    if (AccentLeaf(6, "Draw string", 5) && AccentLeaf(7, "Draw string.001", 5))
                    {
                        float wet = 1 + .74f * Envelope(1.50f);
                        var weight = new Vector3(wet, 1, wet);
                        _joints[6].localScale = Vector3.Scale(_joints[6].localScale, weight);
                        _joints[7].localScale = Vector3.Scale(_joints[7].localScale, weight);
                    }
                    break;
                case "Penitent":
                    Leaf(3, "Burden halo", 2, Vector3.right, -14 * Envelope(1.32f));
                    break;
                case "Zealot":
                    Leaf(6, "Heavy arm", 3, Vector3.right, -16 * Envelope(1.43f));
                    break;
                case "BloodSaint":
                    // The first prayer closes both palms. The third leaves
                    // a wider pocket. Follow the existing centre through
                    // all three and meet the pre-release sample at frame 13.
                    if (AccentLeaf(8, "Red pearl", 5) && _field.info.releaseFrame == 14)
                    {
                        float room = Ordinal == 0 ? .17f : Ordinal == 1 ? .28f : .62f;
                        float open = Mathf.SmoothStep(0, room, progress / .52f);
                        float glow = Mathf.Lerp(open, .381f, _paintFrame - 12);
                        var pearl = _joints[8];
                        pearl.localScale = Vector3.Max(pearl.localScale, Vector3.one * glow);
                    }
                    break;
                case "RimeStalker":
                    Leaf(9, "Long plume tail", 3, Vector3.up, 22 * Envelope(1.50f));
                    break;
                case "FrostWisp":
                    Leaf(4, "Broken ice ring", 3, Vector3.up, 16 * Envelope(0.85f));
                    break;
                case "SeraphShard":
                    Leaf(4, "Marble wing hinge", 3, Vector3.forward, -30 * Envelope(0.72f));
                    Leaf(5, "Marble wing hinge.001", 3, Vector3.forward, 30 * Envelope(0.72f));
                    break;
                case "Acolyte":
                    Leaf(7, "Scarf fall", 3, Vector3.right, -22 * Envelope(0.90f));
                    break;
                case "MagmaBrute":
                    Leaf(3, "Basalt arm", 2, Vector3.right, 18 * Envelope(1.65f));
                    Leaf(4, "Basalt arm.001", 2, Vector3.right, 18 * Envelope(1.65f));
                    break;
                case "IceGolem":
                    Leaf(5, "Glacier arm", 3, Vector3.right, 17 * Envelope(1.30f));
                    Leaf(6, "Glacier arm.001", 3, Vector3.right, 17 * Envelope(1.30f));
                    break;
            }
        }
    }
}
