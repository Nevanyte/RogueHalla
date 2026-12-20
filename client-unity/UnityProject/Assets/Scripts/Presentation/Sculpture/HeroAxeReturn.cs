using Roguehalla.Net;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Turns a moving hero through axe recovery in facing space without changing the root or attack cues.</summary>
    internal sealed partial class SculptedActor
    {
        Vector3 _axeReturnDrive;
        float _axeReturnAt = -20f;
        const float AxeProtected = 2f / 30f;

        void ClearAxeReturn()
        {
            _axeReturnDrive = Vector3.zero;
            _axeReturnAt = -20f;
        }

        static bool AxeFinite(float x) => !float.IsNaN(x) && !float.IsInfinity(x);

        // Keep all work local to a moving hero. The frame has a single
        // delivered aperture and a single chest origin for the four checks.
        readonly struct AxeWindow
        {
            readonly Vector3 _fromFeet;
            readonly float _chest, _c, _s, _reach, _sn, _cs;

            public AxeWindow(Vector3 feet, Vector3 pivot, float chest, float heading, WeaponShape row)
            {
                _fromFeet = pivot - feet;
                _chest = chest;
                _c = Mathf.Cos(heading);
                _s = Mathf.Sin(heading);
                _reach = row.Reach * ArenaView.Scale;
                _cs = Mathf.Cos(row.HalfArc);
                _sn = Mathf.Sin(row.HalfArc);
            }

            // Test the distance against the existing margin of this point.
            // Compare squared lengths in the repeated search.
            public bool Fits(Vector3 offset, float allowance)
            {
                Vector3 d = _fromFeet + offset;
                float y = -d.y / ArenaView.GroundSquash + _chest;
                float u = _c * d.x + _s * y, v = _c * y - _s * d.x;
                float radius = _reach + allowance;
                return Mathf.Abs(v) * _cs - u * _sn <= allowance &&
                    u * u + v * v <= radius * radius;
            }

            public float Margin(Vector3 offset)
            {
                Vector3 d = _fromFeet + offset;
                float y = -d.y / ArenaView.GroundSquash + _chest;
                float u = _c * d.x + _s * y, v = _c * y - _s * d.x;
                float side = Mathf.Abs(v) * _cs - u * _sn;
                float radial = Mathf.Sqrt(u * u + v * v) - _reach;
                return Mathf.Max(0f, Mathf.Max(side, radial)) + .00001f;
            }
        }

        // Stack values avoid adding scratch arrays to every character in a room.
        readonly struct AxeExtent
        {
            readonly AxeWindow _window;
            readonly Vector3 _tip, _bit, _high, _low;
            readonly float _endMargin, _bitMargin, _highMargin, _lowMargin;

            public AxeExtent(AxeWindow window, Vector3 pivot, Vector3 tip, Transform hand)
            {
                _window = window;
                _tip = tip - pivot;
                _bit = hand.TransformPoint(new Vector3(-.43f, .75f, 0)) - pivot;
                _high = hand.TransformPoint(new Vector3(-.19f, 1.048f, 0)) - pivot;
                _low = hand.TransformPoint(new Vector3(-.19f, .432f, 0)) - pivot;
                _endMargin = window.Margin(_tip);
                _bitMargin = window.Margin(_bit);
                _highMargin = window.Margin(_high);
                _lowMargin = window.Margin(_low);
            }

            public bool Fits(Quaternion q) =>
                _window.Fits(q * _tip, _endMargin) &&
                _window.Fits(q * _bit, _bitMargin) &&
                _window.Fits(q * _high, _highMargin) &&
                _window.Fits(q * _low, _lowMargin);
        }

        void AxeReturnFrame(float now, float dt, bool cut, bool dead, bool reduced,
                            float hidden, float opacity)
        {
            if (_hero == null) return;
            if (_stride == null || !_released || _arm != "Axe" ||
                Pose != _action.name || now >= _cueEnd || dead || reduced || cut ||
                hidden < .99f || opacity < .99f || !AxeFinite(dt) || !AxeFinite(now) ||
                dt < 0f || dt > .12f)
            { ClearAxeReturn(); return; }

            float age = now - _began, tail = _action.Duration - _release;
            if (age <= AxeProtected + .00001f || age >= tail || !AxeFinite(age) || !AxeFinite(tail))
            { ClearAxeReturn(); return; }

            Transform chest = _stride.chest, head = _stride.head;
            Transform spine = chest ? chest.parent : null;
            if (!spine || !head || !_hero.right ||
                !WeaponShapes.TryGet((byte)WeaponId.Axe, out var shape))
            { ClearAxeReturn(); return; }

            Quaternion facing = Quaternion.Euler(0, 90 + Heading * Mathf.Rad2Deg, 0);
            Vector3 drive = Quaternion.Inverse(facing) * _velocity;
            if (!AxeFinite(drive.x) || !AxeFinite(drive.z))
            { ClearAxeReturn(); return; }
            drive.y = 0;
            drive = Vector3.ClampMagnitude(drive / 3.2f, 1);
            if (_axeReturnAt != _began)
            { _axeReturnAt = _began; _axeReturnDrive = Vector3.zero; }
            _axeReturnDrive = Vector3.Lerp(_axeReturnDrive, drive, 1 - Mathf.Exp(-dt * 18));

            // Eldra, Varr, Moss, Torven, Solvi. Pitch, yaw and roll in degrees.
            Vector3 profile = _hero.identity switch
            {
                0 => new Vector3(4.2f, 3.0f, 2.6f),
                1 => new Vector3(3.1f, 4.1f, 1.6f),
                2 => new Vector3(5.6f, 2.4f, 3.4f),
                3 => new Vector3(2.7f, 5.0f, 2.2f),
                4 => new Vector3(4.9f, 2.8f, 3.6f),
                _ => Vector3.zero
            };
            float enter = Mathf.SmoothStep(0, 1, (age - AxeProtected) / .08f);
            float leave = 1 - Mathf.SmoothStep(0, 1, (age - (tail - .10f)) / .10f);
            float load = Ordinal == 1 ? .87f : Ordinal == 2 ? 1.10f : 1f;
            Vector3 tilt = new Vector3(-_axeReturnDrive.x * profile.x,
                _axeReturnDrive.z * profile.y, -_axeReturnDrive.x * profile.z) * (enter * leave * load);
            if (tilt.sqrMagnitude < .000001f) return;

            Quaternion turn = Quaternion.AngleAxis(tilt.x, _face.up) *
                Quaternion.AngleAxis(tilt.y, _face.right) * Quaternion.AngleAxis(tilt.z, _face.forward);
            Vector3 pivot = spine.position;
            var window = new AxeWindow(Root.position, pivot, BrushChest, Heading, shape);
            var blade = new AxeExtent(window, pivot, _stride.Tip, _hero.right);
            float weight = 1;
            if (!blade.Fits(turn))
            {
                float lo = 0, hi = 1;
                for (int i = 0; i < 6; ++i)
                {
                    float mid = (lo + hi) * .5f;
                    if (blade.Fits(Quaternion.Slerp(Quaternion.identity, turn, mid))) lo = mid;
                    else hi = mid;
                }
                weight = lo;
            }
            if (weight <= 0) return;
            Quaternion look = head.rotation;
            spine.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * spine.rotation;
            head.rotation = Quaternion.Slerp(head.rotation, look, .86f);
        }
    }
}
