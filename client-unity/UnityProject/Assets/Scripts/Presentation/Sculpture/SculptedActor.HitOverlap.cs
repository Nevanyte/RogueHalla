using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Use a free joint when a brief impact would end entirely under an active stroke.</summary>
    internal sealed partial class SculptedActor
    {
        float _flinchAt = -20, _flinchFrom;

        float Flinch(float now)
        {
            float age = now - _flinchAt;
            if (age < 0 || age >= .24f) return 0;
            return age < .065f ? Mathf.SmoothStep(_flinchFrom, 1, age / .065f) :
                                 Mathf.SmoothStep(1, 0, (age - .065f) / .175f);
        }

        void NoticeOverlap(InkMove move, float now)
        {
            // A shorter remaining stroke will show the existing reaction itself.
            if (!_released || (move != InkMove.Hit && move != InkMove.Critical && move != InkMove.Glance) ||
                _impactEnd <= now || _impactEnd > _cueEnd + .001f)
            {
                _flinchAt = -20;
                return;
            }
            _flinchFrom = Flinch(now);
            _flinchAt = now;
        }

        void ShowOverlap(float now, bool reduced)
        {
            if (reduced) { _flinchAt = -20; return; }
            if (!_released || _flinchAt < _began || now >= _impactEnd) return;
            float f = Flinch(now) * (_strong ? 1.18f : 1);
            if (f <= 0) return;
            if (_hero != null)
            {
                var head = _stride.head;
                head.rotation = Quaternion.AngleAxis(-7 * f, _face.right) *
                    Quaternion.AngleAxis((Ordinal == 1 ? 5 : -5) * f, _face.forward) * head.rotation;
                return;
            }

            void Bend(int index, string node, Vector3 axis, float degrees)
            {
                if (index < _joints.Length && _field.info.nodes[index] == node)
                    _joints[index].localRotation *= Quaternion.AngleAxis(f * degrees, axis);
            }
            switch (_field.info.id)
            {
                case "Bailiff": Bend(11, "Neck and mask", Vector3.right, -11); break;
                case "Inquisitor": Bend(13, "Neck and mask", Vector3.right, -10); break;
                case "MiasmaWitch": Bend(13, "Neck and mask", Vector3.forward, 12); break;
                case "PlagueRat": Bend(17, "Tail base", Vector3.up, -15); break;
                case "Bloatfly":
                    Bend(11, "Wing hinge", Vector3.forward, 15);
                    Bend(12, "Wing hinge.001", Vector3.forward, -12);
                    break;
            }
        }
    }
}
