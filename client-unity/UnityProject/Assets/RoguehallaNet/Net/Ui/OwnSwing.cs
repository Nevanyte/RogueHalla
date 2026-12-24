using System;

namespace Roguehalla.Net.Ui
{
    /// <summary>
    /// When may the own hero's figure begin to gather for a strike? At the click, or shortly before the next strike of a held button is
    /// ready, so that the drawn blow meets the server's answer. Looks only (ADR 0008, amendment of 2026-12-23): it starts a pose and
    /// nothing else. Hit, damage, reach and cooldown stay the server's; without an answer the swing runs out into its recovery.
    /// </summary>
    public sealed class OwnSwing
    {
        /// <summary>The longest gathering before the answer: more would look like a warning the server does not give.</summary>
        public const double LongestMs = 190;
        /// <summary>How long the server keeps a press that comes too early (ATTACK_BUFFER_MS in rh-sim).</summary>
        public const double KeptMs = 150;
        /// <summary>After this long without an answer the next click counts again.</summary>
        public const double GiveUpMs = 350;

        double _pressedAt = double.NegativeInfinity, _readyAt = double.NegativeInfinity, _waitUntil = double.NegativeInfinity;
        bool _held, _spent = true;

        public bool Waiting(double nowMs) { return nowMs < _waitUntil; }

        /// <summary>The attack command has gone into the queue.</summary>
        public void Press(double nowMs) { _pressedAt = nowMs; _held = true; _spent = false; }

        /// <summary>The button is up. A press the server still keeps goes on counting.</summary>
        public void Release() { _held = false; }

        /// <summary>A snapshot of the own actor: the strike is ready in this many milliseconds.</summary>
        public void Snapshot(double nowMs, double readyInMs) { _readyAt = nowMs + Math.Max(0, readyInMs); }

        /// <summary>The server's strike of the own hero has arrived.</summary>
        public void Landed() { _waitUntil = double.NegativeInfinity; _spent = !_held; }

        /// <summary>Death, a menu, another weapon, a stun: nothing is started and nothing is remembered.</summary>
        public void Forget() { _held = false; _spent = true; _waitUntil = double.NegativeInfinity; }

        /// <summary>
        /// True once for every strike, at the moment its gathering should begin. <paramref name="expectedMs"/> is the time until the server's
        /// answer: the way there and back plus half a step of the server, or the rest of the cooldown when that is longer.
        /// </summary>
        public bool Begin(double nowMs, double rttMs, double stepMs, bool free, out double expectedMs)
        {
            expectedMs = 0;
            if (!free) { Forget(); return false; }
            if (_spent || nowMs < _waitUntil) return false;
            double rest = _readyAt - nowMs;
            if (!_held && (nowMs - _pressedAt > KeptMs || _readyAt - _pressedAt > KeptMs)) { _spent = true; return false; }
            double way = nowMs - _pressedAt < rttMs + stepMs ? rttMs - (nowMs - _pressedAt) : 0;
            double expected = Math.Max(way, rest) + stepMs * .5;
            if (expected > LongestMs && rest > way) return false;
            expectedMs = Math.Min(Math.Max(expected, 0), 400);
            _waitUntil = nowMs + expectedMs + GiveUpMs;
            _spent = !_held;
            return true;
        }
    }
}
