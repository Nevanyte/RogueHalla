using Roguehalla.Net;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Facts visible at this actor's presentation time. The arena timer can anticipate, but never commit, a transition.</summary>
    internal struct ObservedHands
    {
        public bool Carrier, Immune, Coliseum, Known;
        public float Departure;
        public ActorStatus Status;
        public ushort Effects;
    }

    /// <summary>Layer gestures onto the current stride. An attack, draw or reaction always owns both hands first.</summary>
    internal sealed partial class SculptedActor
    {
        readonly Transform[] _props;
        Transform _shownProp;
        ObservedHands _seen;
        float _carryAt, _castAt, _landUntil, _guardUntil;
        bool _sampled, _largeDrink, _raiseShield;
        float _propScale, _sip;
        string _propKey;

        Transform[] Fit(SculptureCache art)
        {
            var pieces = new Transform[_hero.fittings.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                var fit = _hero.fittings[i];
                var t = art.Ornament(_hero.joints[fit.joint], fit.key).transform;
                t.SetLocalPositionAndRotation(fit.pos, fit.turn * Quaternion.Euler(0, 180, 0));
                pieces[i] = t;
                t.gameObject.SetActive(false);
            }
            return pieces;
        }

        void SetProp()
        {
            Transform next = null;
            if (_propKey != null && _propScale > .001f)
            {
                for (int i = 0; i < _props.Length; i++)
                {
                    var fit = _hero.fittings[i];
                    if (fit.key != _propKey) continue;
                    next = _props[i];
                    float hand = Key == "Torven" ? 1.29f : Key == "Moss" ? .93f : 1;
                    float size = hand * _propScale;
                    if (_propKey is "SmallPotion" or "CampPotion")
                    {
                        bool large = _propKey == "CampPotion";
                        size *= large ? 1.35f : 1.59f;
                        float neck = large ? .1035f : .075f;
                        var previous = fit.pos + next.localRotation * Vector3.up * (neck * (1.2f - size));
                        var mouth = _stride.head.TransformPoint(.015f, .075f, .105f);
                        var sip = next.parent.InverseTransformPoint(mouth) - next.localRotation * Vector3.up * (neck * size);
                        // Seat the open lip against the mouth through the sip. The bottle stays in the palm on release.
                        next.localPosition = Vector3.Lerp(previous, Vector3.ClampMagnitude(sip, .16f), _sip);
                    }
                    if (_propKey == "ChannelSpark")
                    {
                        size *= 2.31f;
                        next.localPosition = fit.pos * 1.43f * hand;
                    }
                    if (_propKey == "CarryParcel") size *= 1.71f;
                    next.localScale = Vector3.one * size;
                    if (_propKey == "CarryParcel")
                    {
                        // Hold the parcel between the palms when the shoulders twist in motion.
                        var mid = (_hero.right.position + _hero.left.position) * .5f;
                        var target = next.parent.InverseTransformPoint(mid);
                        next.localPosition = fit.pos + Vector3.ClampMagnitude(target - fit.pos, .034f);
                    }
                    break;
                }
            }
            if (_shownProp == next) return;
            if (_shownProp) _shownProp.gameObject.SetActive(false);
            if (next) next.gameObject.SetActive(true);
            _shownProp = next;
        }

        void ClearHands()
        {
            _sampled = _largeDrink = _raiseShield = false;
            _landUntil = _guardUntil = -20;
            _propKey = null;
            _seen = default;
            SetProp();
        }

        internal void Drink(float now, bool large)
        {
            if (_hero == null || _deathAt >= 0 || (_arm != null && now < _cueEnd)) return;
            Gesture("Drink", now);
            _largeDrink = large;
        }

        internal void StopChannel(float now)
        {
            // A cancelled weapon windup is not a cancelled channel.
            if (_hero != null && Pose == "Channel") Gesture("Interrupt", now);
        }

        void ObserveHands(float now, ObservedHands facts, bool dead)
        {
            _propKey = null;
            _propScale = 1;
            if (dead) { ClearHands(); return; }
            bool alive = facts.Status == ActorStatus.Alive;
            bool wasLive = _sampled && _seen.Status == ActorStatus.Alive;
            if (facts.Carrier && (!_sampled || !_seen.Carrier))
                _carryAt = now - (wasLive ? 0 : 1); // already carrying when revealed
            if ((facts.Effects & Indicators.Casting) != 0 && (!_sampled || (_seen.Effects & Indicators.Casting) == 0))
                _castAt = now;
            if (wasLive && alive && _seen.Known && facts.Known && !_seen.Coliseum && facts.Coliseum)
                _landUntil = now + .45f;
            if (!facts.Known || !facts.Coliseum || !alive) _landUntil = -20;
            if (now < _landUntil && facts.Immune)
            {
                _landUntil = -20;
                ClearCues();
                Gesture("TeleportIn", now);
            }
            else if (_sampled && _seen.Status == ActorStatus.Lobby && alive && _cast == CastPhase.None && now >= _gestureEnd)
                Gesture("Arrival", now);
            else if (_raiseShield && wasLive && alive && _cast == CastPhase.None && now >= _gestureEnd)
                Gesture("GuardEnter", now);
            _raiseShield = false;
            _sampled = true;
            _seen = facts;
        }

        void Overlay(BrushFighter.Exposure move, float time, bool reduced, bool guard = false, float weight = 1, bool positions = false)
        {
            ClearHeroReturn();
            float speed = _velocity.magnitude;
            if (guard)
            {
                _hero.Show(_hero.Find("Shield"), 0);
                _hero.CarryTravel(_clock, speed, reduced);
            }
            else if (reduced) _hero.Show(_hero.Find("Idle"), 0);
            else _hero.Travel(_clock, speed);
            _hero.Upper(move, time, weight, positions);
            if (guard)
            {
                // The inner grip turns with the wrist. Lead with the shield's front along the facing axis.
                var target = _face.rotation * Quaternion.Euler(-14, -7, 5);
                float settle = move.name == "GuardExit" ? 1 - time / move.Duration : time / move.Duration;
                _hero.left.rotation = Quaternion.Slerp(_hero.left.rotation, target, .85f + .15f * settle);
            }
            Pose = move.name;
            if (_hero.flame && _hero.flame.gameObject.activeSelf) _hero.flame.gameObject.SetActive(false);
        }

        void ShowGesture(float now, bool reduced)
        {
            float t = reduced ? _gesture.Release : now - _gestureStart;
            bool guard = _gesture.name == "GuardEnter" || _gesture.name == "GuardExit";
            if (_gesture.name == "Drink")
            {
                if (reduced) t = .5f;
                _propKey = _largeDrink ? "CampPotion" : "SmallPotion";
                _sip = Mathf.SmoothStep(0, 1, (t - .29f) * 5) * Mathf.SmoothStep(0, 1, (1.19f - t) * 5);
                _propScale = Mathf.SmoothStep(0, 1, t * 7) * Mathf.SmoothStep(0, 1, (_gesture.Duration - t) * 7);
            }
            if (_gesture.name is "Drink" or "Interrupt" or "Arrival" or "TeleportIn" || guard)
                Overlay(_gesture, t, reduced, guard && _held == WeaponId.Shield);
            else Act(_gesture, t, reduced);
        }

        bool Occupied(float now, bool reduced)
        {
            if (_seen.Status != ActorStatus.Alive) return false;
            if (_seen.Known && !_seen.Coliseum && _seen.Departure > 0 && _seen.Departure <= 16f / 30)
            {
                var departure = _hero.Find("TeleportOut");
                Overlay(departure, reduced ? departure.Release : departure.Duration - _seen.Departure, reduced);
            }
            else if ((_seen.Effects & Indicators.Casting) != 0)
            {
                var cast = _hero.Find("Channel");
                float t = Mathf.Max(0, now - _castAt);
                _propKey = "ChannelSpark";
                _propScale = reduced ? 1 : Mathf.SmoothStep(0, 1, t * 8);
                Overlay(cast, reduced ? cast.Release : Mathf.Repeat(t, cast.Duration), reduced, weight: _propScale);
            }
            else if (_seen.Carrier)
            {
                var carry = _hero.Find("PickCarry");
                float t = reduced ? carry.Release : Mathf.Max(0, now - _carryAt);
                Overlay(carry, t, reduced);
                _propKey = "CarryParcel";
                _propScale = Mathf.SmoothStep(0, 1, (t - .36f) * 5);
            }
            else if (_held == WeaponId.Shield && now < _guardUntil && !reduced)
            {
                var recover = _hero.Find("GuardExit");
                Overlay(recover, recover.Duration - (_guardUntil - now), false, true);
            }
            else return false;
            return true;
        }
    }
}
