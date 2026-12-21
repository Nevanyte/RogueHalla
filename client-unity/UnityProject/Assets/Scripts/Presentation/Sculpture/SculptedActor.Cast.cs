using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>One visible performance per actor. The last anticipation key and the release
    /// key belong to different receipts. An elapsed warning cannot authorize a release.</summary>
    internal sealed partial class SculptedActor
    {
        enum CastPhase { None, Gather, Return }
        CastPhase _cast;
        BrushFighter.Exposure _performance;
        InkMove _wish;
        float _entered, _duration;
        double _record = -1;
        FxKind _receipt;

        InkMove _notice;

        internal void Notice(InkMove move, float now, bool campPotion)
        {
            if (move == InkMove.Potion) Drink(now, campPotion);
            else Gesture(move.ToString(), now);
            _notice = move;
        }

        internal Vector3? NoticeGrip(InkMove move)
        {
            if (_hero == null || !_ready || _deathAt >= 0 || _hidden <= 0 || _opacity <= 0 ||
                _notice != move || Pose != _gesture.name) return null;
            return _hero.right.position;
        }

        internal float PerformanceTime { get; private set; }
        internal bool Gathering => _cast == CastPhase.Gather;
        internal bool Recovering => _cast == CastPhase.Return;

        // Keep one snapshot of the last drawn upper body, in the visible
        // actor's facing basis. Even Fists has a held guard. A bare walk
        // sample is a different pose and can place the wrist a tile away.
        PoseKey[] _entryGrip;
        bool _entryValid;

        void CaptureGrip(bool gather)
        {
            _entryValid = gather && _ready && _hidden >= .99f && _opacity >= .99f &&
                _velocity.sqrMagnitude > .01f && (Pose == "Walk" || Pose == "Run");
            if (!_entryValid) return;
            int n = _hero.upper.Length;
            _entryGrip ??= new PoseKey[n];
            for (int i = 0; i < n; i++)
            {
                var joint = _hero.joints[_hero.upper[i]];
                _entryGrip[i].Point = joint.localPosition;
                // HeroStride turns the hips and counterturns the spine. Do not
                // transfer the old counterturn to an unposed pelvis.
                _entryGrip[i].Turn = _hero.upper[i] == 1
                    ? Quaternion.Inverse(_face.rotation) * joint.rotation : joint.localRotation;
            }
        }

        void EnterFromGrip(float elapsed)
        {
            if (!_entryValid) return;
            float window = Mathf.Min(.20f, _duration * .64f);
            if (elapsed >= window) { _entryValid = false; return; }
            float progress = elapsed / Mathf.Max(.001f, window);
            float w = Mathf.Lerp(progress, Mathf.SmoothStep(0, 1, progress), .46f);
            for (int i = 0; i < _entryGrip.Length; i++)
            {
                var joint = _hero.joints[_hero.upper[i]];
                var source = _entryGrip[i];
                if (_hero.upper[i] == 1)
                    source.Turn = Quaternion.Inverse(joint.parent.rotation) * (_face.rotation * source.Turn);
                joint.SetLocalPositionAndRotation(
                    Vector3.LerpUnclamped(source.Point, joint.localPosition, w),
                    Quaternion.SlerpUnclamped(source.Turn, joint.localRotation, w));
            }
        }

        internal void ClearPerformance()
        {
            _cast = CastPhase.None;
            _entryValid = false;
            _record = -1;
            _receipt = default;
            _wish = InkMove.None;
            PerformanceTime = 0;
            _notice = InkMove.None;
        }

        // Retire only a pending warning. The associated burst can still finish if a
        // genuine landing replaced it, and an older cue cannot remove a newer one.
        internal bool OwnsWish(InkMove move) =>
            _hero != null && _hero.Try(move.ToString(), out _);

        internal bool RetireWarning(byte ability, double stamp)
        {
            if (!Gathering || stamp != _record || MoveBook.Wish(ability, _wish == InkMove.IceWall) != _wish)
                return false;
            _cast = CastPhase.None;
            return true;
        }

        internal void ObserveCast(WireFx fx, InkMove move, double sourceMs, float now)
        {
            if (_hero == null || move == InkMove.None || fx.EventTime < _record) return;
            if (fx.EventTime == _record && (_receipt != FxKind.WishStarted || fx.Kind == FxKind.WishStarted)) return;
            if (fx.Kind == FxKind.WishEnded)
            {
                if (_wish != move || _receipt != FxKind.WishStarted) return;
                _record = fx.EventTime;
                _receipt = fx.Kind;
                if (Gathering) Gesture("Interrupt", now);
                return;
            }
            if (!_hero.Try(move.ToString(), out var pose)) return;
            bool gather = fx.Kind == FxKind.WishStarted;
            double span = gather ? fx.Duration * .001 : pose.Duration - pose.Release;
            double age = System.Math.Max(0, sourceMs - fx.EventTime) * .001;
            if (span <= 0 || age >= span || span > float.MaxValue)
            {
                if (!gather && _wish == move && Gathering) _cast = CastPhase.None;
                return;
            }
            // Only a live pose replaces the returning hand. An actual
            // interruption takes ownership through Gesture above.
            ClearHeroReturn();
            CaptureGrip(gather);
            _record = fx.EventTime;
            _receipt = fx.Kind;
            _wish = move;
            _performance = pose;
            _entered = now - (float)age;
            _duration = (float)span;
            // An accepted action replaces a previous flinch. The hit colour uses
            // its own clock, so the recipient stays identifiable during the warning.
            _impactEnd = -20;
            _cast = gather ? CastPhase.Gather : CastPhase.Return;
            _gestureEnd = -20;
        }

        bool ShowPerformance(float now, bool reduced)
        {
            if (_cast == CastPhase.None) return false;
            float elapsed = Mathf.Max(0, now - _entered);
            if (elapsed >= _duration)
            {
                _cast = CastPhase.None;
                return false;
            }
            float hold = Mathf.Max(0, _performance.Release - 1f / 30f);
            PerformanceTime = Gathering ?
                hold * (reduced ? 1 : Mathf.Clamp01(elapsed / _duration)) :
                _performance.Release + (reduced ? 0 : elapsed);
            Act(_performance, PerformanceTime, reduced);
            if (Gathering && !reduced) EnterFromGrip(elapsed);
            return true;
        }

        // The hips and legs follow the observed walk while the spine and hands retain
        // the painted action. A planted actor keeps the full authored pose.
        void Act(BrushFighter.Exposure pose, float time, bool reduced, bool positions = false)
        {
            ClearHeroReturn();
            if (!reduced && _velocity.sqrMagnitude > .01f && pose.name != "Rise")
            {
                Overlay(pose, time, false, positions: positions);
                // A planted cast keeps its whole-body key until the feet begin to move.
                float planted = 1 - BrushFighter.StartWeight(_velocity.magnitude);
                if (planted > 0) _hero.BlendPose(pose, time, planted);
                return;
            }
            Pose = pose.name;
            _hero.Show(pose, time);
        }
    }
}
