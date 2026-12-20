using UnityEngine;
using Roguehalla.Net.Protocol;

namespace Roguehalla.Client
{
    /// <summary>Give existing hit lights priority over new glows at release or status contact.</summary>
    public sealed class CombatContactLight
    {
        public struct Request
        {
            public uint Actor;
            public byte Kind; // 0 = melee release, 1–5 = published status signature
            public int Pigment;
            public Vector2 Reach;
            public byte Weapon;
        }

        struct Stamp
        {
            public bool Valid;
            public uint Actor;
            public uint? Source;
            public byte Kind;
            public Vector3 Position;
            public float Time;
        }

        readonly Request[] _queue = new Request[8];
        readonly Stamp[] _hits = new Stamp[32], _lights = new Stamp[32];
        int _count, _read, _hitNext, _lightNext;
        const float ContactWindow = .12f, RepeatWindow = .24f;

        public static bool Signature(byte kind) => kind >= WireFx.HitKindBurn && kind <= WireFx.HitKindBleed;

        public void ObserveHit(uint actor, uint? source, Vector3 at, float time)
        {
            _hits[_hitNext] = new Stamp { Valid = true, Actor = actor, Source = source, Position = at, Time = time };
            _hitNext = (_hitNext + 1) % _hits.Length;
        }

        public void Offer(uint actor, byte kind, int pigment) => Queue(actor, kind, pigment, Vector2.zero, 0);

        public void Release(uint actor, int pigment, float aim, byte weapon)
        {
            // Follow the delivered strike rather than the current walk vector.
            // This is a small hilt glow. Only an observed hit lights a victim.
            var reach = new Vector2(Mathf.Cos(aim), -Mathf.Sin(aim) * ArenaView.GroundSquash);
            Queue(actor, 0, pigment, reach * .38f, weapon);
        }

        void Queue(uint actor, byte kind, int pigment, Vector2 reach, byte weapon)
        {
            if (kind != 0 && !Signature(kind)) return;
            for (int i = 0; i < _count; i++)
                if (_queue[i].Actor == actor)
                {
                    // Prefer a delivered status to a simultaneous release on
                    // the same figure. Never pile several glows on one body.
                    if (_queue[i].Kind == 0 && kind != 0)
                        _queue[i] = new Request { Actor = actor, Kind = kind, Pigment = pigment };
                    return;
                }
            if (_count < _queue.Length)
                _queue[_count++] = new Request { Actor = actor, Kind = kind, Pigment = pigment, Reach = reach, Weapon = weapon };
        }

        // Called after intake, so a hit arriving before OR after a signature
        // in the same presentation pass suppresses the extra light.
        public bool TryTake(float now, Vector3 position, out Request request)
        {
            request = default;
            if (_read >= _count) return false;
            var r = _queue[_read++];
            if (!Allowed(r, now, position)) return false;
            request = r;
            _lights[_lightNext] = new Stamp { Valid = true, Actor = r.Actor, Kind = r.Kind, Position = position, Time = now };
            _lightNext = (_lightNext + 1) % _lights.Length;
            return true;
        }

        bool Allowed(Request r, float now, Vector3 at)
        {
            for (int i = 0; i < _hits.Length; i++)
            {
                var h = _hits[i];
                if (!h.Valid || now < h.Time || now - h.Time > ContactWindow) continue;
                if (h.Actor == r.Actor) return false;
                if (r.Kind == 0)
                {
                    if (h.Source.HasValue && h.Source.Value == r.Actor) return false;
                    float dx = at.x - h.Position.x;
                    float dy = (at.y - h.Position.y) / ArenaView.GroundSquash;
                    if (dx * dx + dy * dy < 1.8f * 1.8f) return false;
                }
            }
            for (int i = 0; i < _lights.Length; i++)
            {
                var l = _lights[i];
                if (l.Valid && l.Actor == r.Actor && now >= l.Time &&
                    now - l.Time <= (l.Kind == r.Kind ? RepeatWindow : ContactWindow)) return false;
            }
            return true;
        }

        // One item at a time lets the caller revalidate visibility and position.
        public bool Peek(out Request request)
        {
            if (_read < _count) { request = _queue[_read]; return true; }
            request = default; return false;
        }

        public void Skip() { if (_read < _count) _read++; }
        public void EndFrame() { _count = 0; _read = 0; }
        public void Clear()
        {
            EndFrame(); _hitNext = 0; _lightNext = 0;
            System.Array.Clear(_hits, 0, _hits.Length);
            System.Array.Clear(_lights, 0, _lights.Length);
        }
    }
}
