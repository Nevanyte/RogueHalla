using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Key a visible actor to the accepted preparation, release and contact clocks.</summary>
    internal sealed partial class SculptedActor
    {
        static readonly string[] Tools = { "Sword", "Bow", "Wand", "Shield", "Axe", "Fists" };
        static string Arm(WeaponId? id) => id.HasValue && (byte)id.Value < Tools.Length ? Tools[(byte)id.Value] : null;

        float _began, _release, _prep, _cueEnd, _impactAt, _impactEnd, _struck;
        float _lastRelease, _aim;
        bool _strong, _released;
        BowTravelInk _bowTravel;
        int _next;
        string _arm;
        BrushFighter.Exposure _action, _reaction, _gesture;
        FieldRig.Clip _motion, _impact;
        ShieldBrace _brace;
        float _gestureStart, _gestureEnd;
        bool Prepared => _arm != null && !_released;
        internal bool Finisher(float now) => _released && Ordinal == 2 && now - _lastRelease < .46f;

        internal void TraceLocal(uint id)
        {
            // Optional browser proof. The trace contains only the owner's displayed action and direction.
            bool stroke = _arm != null && _hero != null && Pose == _action.name;
            string tag = stroke ? (_released ? "figureFollow" : "figureWindup") :
                Pose == "Walk" || Pose == "Run" ? "figureTravel" : Pose == "Idle" ? "figureGuard" :
                Pose == "Fall" ? "figureFall" : Pose == "Draw" ? "figureDraw" : "figureGesture";
            LatencyTrace.Mark(tag, id, stroke ? Ordinal : -1, Heading, _velocity.magnitude);
            if (_cast != CastPhase.None && Pose == _performance.name)
                LatencyTrace.Mark(Gathering ? "castGather" : "castReturn", id, (int)_wish, PerformanceTime, Heading);
        }

        void ClearCues(bool keepBlink = false)
        {
            ClearCarryChange();
            EndPreparationWash();
            ClearHeroReturn();
            ForgetVisit();
            if (!keepBlink) ClearPerformance();
            _paintFrame = -1;
            _arm = null;
            _next = 0; Ordinal = 0;
            _cueEnd = _impactEnd = _gestureEnd = _lastRelease = _struck = -20;
            _strong = _released = false;
            _flinchAt = -20;
            _resumeTime = -1;
            ForgetWatch();
            _guardUntil = _unwind = -20;
        }

        public void Cancel()
        {
            ClearCarryChange();
            EndPreparationWash();
            ClearHeroReturn();
            _arm = null; _cueEnd = _flinchAt = -20; _released = false;
        }

        public void Gesture(string key, float now)
        {
            if (_hero == null || !_hero.Try(key, out var gesture)) return;
            ClearHeroReturn();
            _cast = CastPhase.None;
            _notice = InkMove.None;
            _gesture = gesture;
            _gestureStart = now; _gestureEnd = now + gesture.Duration;
        }

        public void Cue(InkMove move, float aim, float windup, float now, bool strong = false)
        {
            if (move >= InkMove.Sword && move <= InkMove.Fists)
            {
                var key = Tools[(int)move - (int)InkMove.Sword];
                if (_hero != null && Arm(_held) != key) return;
                if (windup <= 0 && _released && _arm == key && now - _lastRelease < .07f) return;
                if (float.IsNaN(aim) || float.IsInfinity(aim)) return;
                ClearHeroReturn();
                bool keep = Prepared && _arm == key && _cueEnd >= now && windup <= 0;
                ForgetVisit();
                _cast = CastPhase.None;
                _gestureEnd = _guardUntil = _unwind = -20;
                _aim = aim;
                _arm = key;
                float mark, duration;
                if (_hero != null)
                {
                    if (!keep)
                    {
                        Ordinal = _next;
                        var basis = Quaternion.Euler(0, 90 + aim * Mathf.Rad2Deg, 0);
                        _stride.Select(key, Ordinal, Quaternion.Inverse(basis) * _velocity);
                        _action = _stride.Clip;
                    }
                    if (key == "Shield")
                    {
                        _brace ??= new ShieldBrace(_hero);
                        _brace.Select(_action, Ordinal, _aim);
                    }
                    mark = _action.Release; duration = _action.Duration;
                }
                else
                {
                    if (!keep) Ordinal = _next;
                    _motion = _field.Find(Variations[Ordinal]) ?? _field.Find("Attack");
                    if (_motion == null) { Cancel(); return; }
                    mark = (_field.info.releaseFrame > 0 ? _field.info.releaseFrame : 14) / 30f;
                    duration = _motion.duration;
                }

                _paintFrame = -1;
                _flinchAt = -20;
                _began = now;
                _release = mark;
                _prep = windup;
                _released = windup <= 0;
                _cueEnd = now + (_released ? Mathf.Max(.06f, duration - mark) : windup + .08f);
                if (_released)
                {
                    _lastRelease = now;
                    if (_hero != null || _zombie || _field.info.releaseFrame > 0) _next = (Ordinal + 1) % 3;
                }
                return;
            }
            ClearHeroReturn();
            if (move == InkMove.Hit || move == InkMove.Critical || move == InkMove.Glance ||
                move == InkMove.Block || move == InkMove.Stagger)
            {
                ForgetVisit();
                if (move == InkMove.Stagger) { Cancel(); _cast = CastPhase.None; }
                if (_gesture.name == "Drink") _gestureEnd = -20;
                _unwind = -20;
                _strong = move == InkMove.Critical || strong;
                _struck = now;
                // Damage is not a cancellation. An incoming stagger already stopped
                // the action above. Do not queue a late flinch after the cast.
                if (_hero != null && move != InkMove.Stagger &&
                    ((_cast != CastPhase.None && now - _entered < _duration) ||
                     (now < _impactEnd && _reaction.name == "Stagger"))) return;
                _impactAt = now;
                if (_hero != null && _hero.Try(move.ToString(), out _reaction)) _impactEnd = now + _reaction.Duration;
                if (_hero != null && move == InkMove.Block && _held == WeaponId.Shield)
                    _guardUntil = _impactEnd + _hero.Find("GuardExit").Duration;
                if (_field != null)
                {
                    _impact = _field.Find("Hit");
                    if (_impact != null) _impactEnd = now + _impact.duration;
                }
                NoticeOverlap(move, now);
                return;
            }
            Gesture(move.ToString(), now);
        }

        void DrawBow(float facing, float amount)
        {
            ClearHeroReturn();
            // Only a public launch commits a release. The owner's private start time
            // may hold this anticipation while moving or changing aim.
            Face(facing);
            var pull = _hero.Find(WeaponPose.Pick(_hero.identity, "Bow", _next, Vector3.zero));
            Pose = "Draw";
            _hero.Show(pull, Mathf.Max(0, pull.Release - 1f / 30f) * amount);
        }

        bool ShowCue(float now, float facing, bool reduced, float bowPull)
        {
            if (_arm != null && now < _cueEnd)
            {
                // A late release can display recovery. A missing release can only
                // reach anticipation, then returns to the guard.
                float time = _released ? _release + (reduced ? 0 : Mathf.Max(0, now - _began)) :
                    Mathf.Max(0, _release - 1f / 30f) *
                    (reduced ? 1 : Mathf.Clamp01((now - _began) / Mathf.Max(.001f, _prep)));
                bool preparing = _field != null && !_released && !reduced && _prep > 0;
                if (preparing)
                    time = PreparationTime(_field.info.id, time, Mathf.Max(0, _release - 1f / 30f));
                if (!_released && !reduced && _travel != null &&
                    (_arm == "Sword" || _arm == "Axe" || _arm == "Shield"))
                    time = _travel.Approach(time, Ordinal);
                _paintFrame = 30 * time;
                Face(_aim);
                if (_zombie && !_released &&
                    ShowZombieGather(now, reduced)) return true;
                if (_hero != null)
                {
                    Pose = _action.name;
                    _hero.Show(_action, time);
                    PlaceSword(_action, time);
                    if (_arm == "Bow" && _released && !reduced)
                    {
                        var basis = Quaternion.Euler(0, 90 + _aim * Mathf.Rad2Deg, 0);
                        _bowTravel.Apply(_stride, now, _began, time, _release, _action.Duration,
                            Quaternion.Inverse(basis) * _velocity);
                    }
                    if (_arm == "Shield") _brace?.Apply(_paintFrame);
                }
                else
                {
                    Pose = _motion.key;
                    _field.Sample(_motion, time, _joints);
                    if (_field.info.id == "Archon")
                        FanWings(SculptedPinions.AngleAt(time, _release, _released, reduced));
                    if (preparing)
                    {
                        float progress = (now - _began) / _prep;
                        ChargeAccent(progress);
                        InkGather(progress);
                    }
                    if (_zombie && _released) ShowZombieReturn(time);
                }
                ShowOverlap(now, reduced);
                return true;
            }
            Face(facing);
            if (!reduced && now < _impactEnd)
            {
                if (_hero != null)
                {
                    Pose = _reaction.name;
                    // Keep shield block registration intact. Other reactions can retain
                    // their authored upper body while the observed stride continues.
                    if (_reaction.name == "Block") _hero.Show(_reaction, now - _impactAt);
                    else Act(_reaction, now - _impactAt, reduced, true);
                }
                else
                {
                    Pose = _impact.key;
                    _field.Sample(_impact, now - _impactAt, _joints);
                }
                return true;
            }
            if (_hero != null && _held == WeaponId.Bow && bowPull >= 0)
            {
                _gestureEnd = -20;
                _cast = CastPhase.None;
                return false;
            }
            if (_hero == null && !reduced && ShowVisit(now)) return true;
            if (_hero != null && ShowPerformance(now, reduced)) return true;
            if (_hero != null && now < _gestureEnd)
            {
                ShowGesture(now, reduced);
                return true;
            }
            return false;
        }
    }
}
