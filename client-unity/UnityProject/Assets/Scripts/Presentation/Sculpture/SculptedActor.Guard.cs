using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Occasional guard gestures layered onto the freshly sampled spine, head and hair.</summary>
    internal sealed partial class SculptedActor
    {
        float _watchTime, _watchWeight;

        // Turning motion back on can land in the middle of a different breathing
        // key. Let the eyes pick up that key gradually, without delaying a turn.
        Quaternion _quietHead;
        float _resumeTime = -1;
        Roguehalla.Net.WeaponId? _quietGrip;

        void ResumeLook(float dt, bool reduced, bool visible)
        {
            if (_hero == null || _stride == null || !visible || Pose != "Idle" || !_stride.head)
            {
                _resumeTime = -1;
                return;
            }
            var head = _stride.head;
            if (reduced)
            {
                _quietHead = head.localRotation;
                _quietGrip = _held;
                _resumeTime = 0;
            }
            else if (_resumeTime >= 0)
            {
                if (_quietGrip != _held || _resumeTime >= .14f) { _resumeTime = -1; return; }
                _resumeTime += dt;
                head.localRotation = Quaternion.Slerp(_quietHead, head.localRotation,
                    Mathf.SmoothStep(0, 1, _resumeTime / .14f));
            }
        }

        void ForgetWatch() => _watchTime = _watchWeight = 0;

        // Each glance leads with the head. The back and the loose pieces finish
        // later. Leave a quiet interval before the next, smaller turn away.
        static float Glance(float t, float start, float peak, float end) =>
            t < peak ? Mathf.SmoothStep(0, 1, (t - start) / (peak - start)) :
                       Mathf.SmoothStep(1, 0, (t - peak) / (end - peak));

        void Watch(float dt, Transform spine, Transform head, Vector3 tilt)
        {
            bool waiting = Pose == "Idle";
            if (waiting)
            {
                _watchTime += dt;
                _watchWeight = Mathf.Min(1, _watchWeight + dt * 5);
            }
            else
            {
                // Settle over the start of a step. A commitment, cut or hidden
                // figure instead discards the gesture on that very frame.
                _watchWeight = Mathf.Max(0, _watchWeight - dt * 7);
                if (_watchWeight == 0) { _watchTime = 0; return; }
            }

            int role = _hero.identity;
            float t = _watchTime - (role switch { 1 => 1.85f, 2 => 1.2f, 3 => 2.05f, 4 => 1.65f, _ => 1.5f });
            if (t <= 0) return;
            float cycle = 7.4f + .41f * role;
            t = Mathf.Repeat(t, 2 * cycle);
            bool returning = t > cycle;
            if (returning) t -= cycle;
            if (t >= 3.1f) return;

            float weight = Mathf.SmoothStep(0, 1, _watchWeight) * (returning ? .77f : 1);
            float side = returning ? -1 : 1;
            // Give the player's own steering priority over the automatic glance.
            float scan = side * weight * (1 - .82f * Mathf.SmoothStep(0, 1, Mathf.Abs(tilt.x) / 5f));
            float breath = weight * (Glance(t, 0, 1.08f, 2.54f) - .15f * Glance(t, 2.28f, 2.63f, 3.08f));
            float tail = side * weight * Glance(t, .52f, 1.32f, 2.95f);
            float look = scan * Glance(t, .25f, .83f, 1.91f);
            float pitch, yaw, bank, lift, lean, lag;
            switch (role)
            {
                case 0: // Eldra lifts her chin before looking over one shoulder.
                    pitch = -4.5f * breath; yaw = 11 * look; bank = -3.5f * look;
                    lift = -2.5f * breath; lean = 3 * tail; lag = -7 * tail;
                    break;
                case 1: // A low, patient scan under the hood.
                    pitch = 4 * breath; yaw = -10 * scan * Glance(t, .12f, .94f, 2.28f); bank = 2 * look;
                    lift = 1.8f * breath; lean = -3.5f * tail; lag = 5 * tail;
                    break;
                case 2: // Moss checks both sides in quick succession.
                    float dart = scan * (Glance(t, .15f, .49f, 1.04f) - .68f * Glance(t, .85f, 1.21f, 1.95f));
                    pitch = -2 * breath; yaw = 14 * dart; bank = 3.5f * dart;
                    lift = -1.9f * breath; lean = 2 * look; lag = -4 * tail;
                    break;
                case 3: // Torven draws a slower, heavier breath.
                    pitch = -6 * breath; yaw = 7.5f * scan * Glance(t, .23f, 1.14f, 2.41f); bank = -1.1f * look;
                    lift = -3.3f * breath; lean = 1.5f * tail; lag = -3 * tail;
                    break;
                case 4: // Solvi's floating ring drifts back after her head settles.
                    pitch = -3.2f * breath; yaw = -9 * look; bank = -5 * look;
                    lift = -2 * breath; lean = -2 * tail; lag = 5 * tail;
                    if (_hero.joints.Length > 9 && _hero.joints[9].parent == head)
                        _hero.joints[9].localRotation *= Quaternion.Euler(4 * breath, 0, 8 * tail);
                    break;
                default: return;
            }

            // Rotate the shoulders together so both grips stay registered.
            spine.rotation = Quaternion.AngleAxis(lean, _face.up) * Quaternion.AngleAxis(lift, _face.right) * spine.rotation;
            head.rotation = Quaternion.AngleAxis(yaw, _face.up) * Quaternion.AngleAxis(pitch, _face.right) *
                Quaternion.AngleAxis(bank, _face.forward) * head.rotation;
            var hair = _hero.joints[5];
            if (hair.parent == head) hair.localRotation *= Quaternion.Euler(lag, 0, lag * .6f);
        }
    }
}
