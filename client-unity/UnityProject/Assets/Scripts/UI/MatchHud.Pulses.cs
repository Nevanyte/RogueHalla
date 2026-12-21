using System;
using System.Text;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Roguehalla.Client
{
    /// <summary>Immediate send feedback and the separate Wish state cues.</summary>
    public sealed partial class MatchHud
    {
        // A sent press means the client knows no reason for refusal. Only the
        // public response can say whether the action was accepted.
        const float PulseSeconds = HudPulses.Seconds, PulsePop = HudPulses.Pop;
        readonly HudPulses _pulses = new HudPulses();

        void InputCue(WireCommand command)
        {
            bool hotkey = FromHotkey(command);
            switch (command.Kind)
            {
                case CommandKind.Cast:
                    int slot = command.Slot ?? 0;
                    var reading = ReadCast(slot);
                    if (reading.Line != null) PushFeedbackLine(reading.Line, NoticeTone.Warn, CastReadiness.LineKey);
                    else if (!reading.Empty)
                    {
                        _feedbackModel?.End(CastReadiness.LineKey);
                        Sent(slot == 0 ? _wishTile : slot >= 1 && slot <= 2 ? _questSlotTiles[slot - 1] : null, hotkey);
                    }
                    if (_client != null && _session != null && _client.Arena != null) _client.Arena.LocalCastCue(_session.PlayerId);
                    break;
                case CommandKind.UseConsumable: Sent(_potionButton != null ? (RectTransform)_potionButton.transform : null, hotkey); break;
                case CommandKind.Pickup: Sent(_pickup != null ? (RectTransform)_pickup.transform : null, hotkey); break;
                case CommandKind.Swap:
                    if (command.Slot.HasValue && command.Slot.Value < _slots.Length && _slots[command.Slot.Value] != null)
                        Sent((RectTransform)_slots[command.Slot.Value].transform, hotkey);
                    else for (int i = 0; i < _slots.Length; i++) if (_slots[i] != null) Sent((RectTransform)_slots[i].transform, hotkey);
                    break;
            }
        }

        // What the delivered facts say a cast key would do now (newest snapshot's time, never HudClock's).
        CastReading ReadCast(int slot)
        {
            if (_session == null || slot < 0 || slot > 2) return new CastReading(true, null);
            double now = _session.ServerTimeMs;
            ushort effects = _session.Me != null ? _session.Me.Effects : (ushort)0;
            if (slot == 0) return CastReadiness.Wish(_session.Me != null ? _session.Me.Wish : null, now, effects);
            var key = _questSlotKeys[slot - 1];
            var tile = _questTiles[slot - 1];
            if (!key.HasValue || tile == null) return new CastReading(true, null);
            return CastReadiness.Spell(true, key.Value.Charges, tile.ReadyAtMs, now, effects);
        }

        void Pulse(RectTransform rect) { _pulses.Play(rect, HudSeconds); }

        // The Wish aim's last seen state (P-UI-ABILITY-FEEDBACK-2): the line is pushed on its false-to-true edge only.
        bool _wishAimWasArmed;

        void TickPulses()
        {
            float now = HudSeconds;
            _pulses.Tick(now);
            TickEdges(now);
            var aim = _client != null ? _client.WishAim : null;
            bool armed = aim != null && aim.Aiming;
            if (armed && !_wishAimWasArmed)
            {
                var reading = ReadCast(0);
                if (reading.Line != null) PushFeedbackLine(reading.Line, NoticeTone.Warn, CastReadiness.LineKey);
            }
            _wishAimWasArmed = armed;
        }

        void ClearPulses() { _hotkeys.Clear(); _pulses.Clear(); TickEdges(0, true); _wishAimWasArmed = false; }
    }
}
