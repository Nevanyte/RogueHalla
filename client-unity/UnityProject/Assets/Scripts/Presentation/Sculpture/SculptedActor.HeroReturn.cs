using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Cancel a displayed windup without sampling its release or delaying the next observation.</summary>
    internal sealed partial class SculptedActor
    {
        // A true Cancel retraces the displayed preparation. It cannot sample a release.
        const float HeroSettle = .065f;
        BrushFighter.Exposure _heroReturnClip;
        float[] _tipDistances;
        int _tipSteps;
        Vector3[] _returnPoints;
        Quaternion[] _returnTurns;
        float _heroReturnAt = -20, _heroReturnTime, _heroReturnAim;

        void ClearHeroReturn()
        {
            _heroReturnAt = -20;
        }

        bool CaptureHeroReturn()
        {
            if (_hero == null || !_ready || _hidden < .99f || _opacity < .99f ||
                !Prepared || _paintFrame < 0 || Pose != _action.name ||
                Arm(_held) != _arm) return false;

            _tipSteps = 0;
            _heroReturnClip = _action;
            _heroReturnAim = _aim;
            _heroReturnTime = Mathf.Clamp(_paintFrame / 30f, 0, Mathf.Max(0, _action.Release - 1f / 30f));
            return true;
        }

        void Retrace(float time)
        {
            _hero.Show(_heroReturnClip, time);
            PlaceSword(_heroReturnClip, time);
            if (_heroReturnClip.arm == "Shield") _brace?.Apply(time * 30);
        }

        // Compute a short cumulative length table only for an actual withdrawal.
        // Each sample stays inside the visible preparation. Even a stationary tip
        // gets a small share of time for the shoulder, elbow and off hand to turn.
        float ReturnTime(float phase)
        {
            if (_tipSteps == 0)
            {
                _tipSteps = Mathf.Clamp(Mathf.CeilToInt(_heroReturnTime * 60), 1, 32);
                _tipDistances ??= new float[33];
                Vector3 last = default;
                for (int i = 0; i <= _tipSteps; i++)
                {
                    Retrace(_heroReturnTime * ((float)i / _tipSteps));
                    var tip = _stride.root.InverseTransformPoint(_stride.Tip);
                    if (i > 0) _tipDistances[i] = _tipDistances[i - 1] + Vector3.Distance(tip, last) + .017f;
                    last = tip;
                }
            }
            float distance = _tipDistances[_tipSteps] * (1 - Mathf.Lerp(phase, Mathf.SmoothStep(0, 1, phase), .42f));
            int k = 1;
            while (k < _tipSteps && _tipDistances[k] < distance) k++;
            float t = Mathf.InverseLerp(_tipDistances[k - 1], _tipDistances[k], distance);
            return _heroReturnTime * ((k - 1 + t) / _tipSteps);
        }

        void EaseHeroReturn(float now, bool reduced)
        {
            if (_heroReturnAt == -20) return;
            float age = now - _heroReturnAt;
            // Do not carry a wound-up pose into an unrelated live heading.
            float turn = Mathf.Abs(Mathf.DeltaAngle(_heroReturnAim * Mathf.Rad2Deg, Heading * Mathf.Rad2Deg));
            if (reduced || age < 0 || turn > 15 || _hidden < .99f || _opacity < .99f)
            {
                ClearHeroReturn();
                return;
            }
            float retrace = _heroReturnTime > 1f / 60f
                ? Mathf.Clamp(_heroReturnTime * .62f, .065f, .17f) : 0;
            if (age >= retrace + HeroSettle)
            {
                ClearHeroReturn();
                return;
            }
            if (age < retrace)
            {
                Retrace(ReturnTime(age / retrace));
            }
            else
            {
                // Walk has already supplied the current carry pose. Blend from the
                // authored first key into it, preserving the current travel clock.
                int n = _hero.joints.Length;
                if (_returnPoints == null)
                {
                    _returnPoints = new Vector3[n];
                    _returnTurns = new Quaternion[n];
                }
                for (int i = 0; i < n; i++)
                {
                    _returnPoints[i] = _hero.joints[i].localPosition;
                    _returnTurns[i] = _hero.joints[i].localRotation;
                }
                _hero.Show(_heroReturnClip, 0);
                float blend = Mathf.SmoothStep(0, 1, (age - retrace) / HeroSettle);
                for (int i = 0; i < n; i++)
                {
                    var joint = _hero.joints[i];
                    joint.SetLocalPositionAndRotation(
                        Vector3.LerpUnclamped(joint.localPosition, _returnPoints[i], blend),
                        Quaternion.SlerpUnclamped(joint.localRotation, _returnTurns[i], blend));
                }
            }
            Pose = "Cancel";
        }
    }
}
