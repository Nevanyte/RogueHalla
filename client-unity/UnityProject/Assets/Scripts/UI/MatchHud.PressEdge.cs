using System.Collections.Generic;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Light a control on send. Leave its labels and hit area in place during rapid input.</summary>
    public sealed partial class MatchHud
    {
        readonly List<InputSender.PendingCommand> _hotkeys = new List<InputSender.PendingCommand>(6);

        // MatchClient reads the keys once before flushing. An identity cannot
        // match a later press, even after a dropped input or a sequence wrap.
        internal void RememberHotkeys(InputSender source, int first)
        {
            _hotkeys.Clear();
            for (int i = first; i < source.PendingCount; i++) _hotkeys.Add(source.PendingAt(i));
        }

        bool FromHotkey(WireCommand sent)
        {
            foreach (var key in _hotkeys) if (key.Matches(sent)) return true;
            return false;
        }

        sealed class PressEdge
        {
            internal RectTransform Tile;
            internal Image Ring;
            internal float Last = -10;
            internal bool Quiet;
        }

        // At most one child per command target. The shared rounded frame has
        // a clear centre so countdowns and charges remain readable.
        readonly List<PressEdge> _edges = new List<PressEdge>(7);
        const float RepeatSeconds = .9f;

        PressEdge EdgeFor(RectTransform tile)
        {
            foreach (var edge in _edges)
                if (edge.Tile == tile && edge.Ring) return edge;
            var ring = HudUi.Fill(tile, "Sent command", new Color(1, .84f, .57f, .96f));
            ring.sprite = UiSprites.Frame(UiTheme.Current, 5f);
            ring.type = Image.Type.Sliced;
            ring.fillCenter = false;
            ring.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var made = new PressEdge { Tile = tile, Ring = ring };
            _edges.Add(made);
            return made;
        }

        void Sent(RectTransform tile, bool hotkey)
        {
            if (!tile) return;
            float now = HudSeconds;
            var edge = EdgeFor(tile);
            bool quiet = UiMotion.Reduced;
            bool repeat = !edge.Quiet && now >= edge.Last && now - edge.Last < RepeatSeconds;
            // Keys light the border immediately. A pointer or unclassified
            // press can also pop once. Ready and accepted cues are independent.
            if (!quiet && !hotkey && !repeat) _pulses.Play(tile, now);
            edge.Quiet = quiet;
            edge.Last = now;
            edge.Ring.enabled = true;
        }

        void TickEdges(float now, bool clear = false)
        {
            for (int i = _edges.Count - 1; i >= 0; i--)
            {
                var edge = _edges[i];
                if (!edge.Tile || !edge.Ring) { _edges.RemoveAt(i); continue; }
                if (clear || now < edge.Last || !edge.Tile.gameObject.activeInHierarchy) edge.Last = -10;
                if (now - edge.Last >= PulseSeconds && edge.Ring.enabled) edge.Ring.enabled = false;
            }
        }
    }
}
