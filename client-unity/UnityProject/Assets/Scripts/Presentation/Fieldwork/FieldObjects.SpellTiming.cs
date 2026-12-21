using System.Collections.Generic;
using Roguehalla.Net;
using UnityEngine;
using Shape = Roguehalla.Client.SpellForms.Shape;
using Motion = Roguehalla.Client.SpellForms.Motion;
using MarkKey = System.ValueTuple<Roguehalla.Net.AreaKind, float, float, double>;

namespace Roguehalla.Client
{
    /// <summary>Local motion of anonymous standing marks. Visibility and stage changes come from the public rows.</summary>
    internal sealed partial class FieldObjects
    {
        struct Display
        {
            internal float Seen, Deadline;
            internal bool Quiet, Landed;
        }

        // A renderer slot is reused across unrelated rows. Share only the local
        // clock of an identical stationary mark present in consecutive frames.
        Dictionary<MarkKey, Display> _currentMarks = new Dictionary<MarkKey, Display>();
        Dictionary<MarkKey, Display> _priorMarks = new Dictionary<MarkKey, Display>();

        void NextMarks(bool reset)
        {
            var swap = _priorMarks;
            _priorMarks = _currentMarks;
            _currentMarks = swap;
            _currentMarks.Clear();
            if (reset) _priorMarks.Clear();
        }

        Display SeeMark(in AreaView cue, bool visible)
        {
            var key = (cue.Kind, cue.X, cue.Y, cue.EndsAt);
            if (_currentMarks.TryGetValue(key, out var same)) return same;
            if (!_priorMarks.TryGetValue(key, out var mark))
            {
                mark.Seen = _clock;
                mark.Deadline = _clock + (float)((cue.EndsAt - _serverMs) * .001);
            }
            // A view of an established mark never catches up on a suppressed entrance.
            if (!visible || _calm) mark.Quiet = true;
            if (cue.Kind == AreaKind.QuestTornado && cue.EndsAt <= _serverMs && !mark.Landed)
            {
                mark.Landed = true;
                mark.Deadline = _clock;
            }
            _currentMarks.Add(key, mark);
            return mark;
        }

        void OutsideMark(in AreaView cue)
        {
            if (cue.Kind == AreaKind.QuestWard || cue.Kind == AreaKind.QuestTurret || cue.Kind == AreaKind.QuestSeed)
                SeeMark(in cue, false);
        }

        float StandingRow(Shape shape, in AreaView cue)
        {
            var mark = SeeMark(in cue, true);
            var form = _spellForms[shape];
            if (_calm) return form.Rest;
            var open = form.Tracks[(int)Motion.Reveal];
            var loop = form.Tracks[(int)Motion.Hold];
            var end = form.Tracks[(int)Motion.Finish];
            float age = _clock - mark.Seen;
            // There is no observed creation time. The opening is a one-shot
            // flourish on first display, never an indication of who cast it.
            bool timed = cue.EndsAt > 0 && shape != Shape.ForgetMeNotSeed;
            float span = mark.Deadline - mark.Seen - end.Seconds;
            bool reveal = !mark.Quiet && (!timed || span >= open.Seconds);
            if (timed)
            {
                float left = (float)((cue.EndsAt - _serverMs) * .001);
                if (left <= end.Seconds) return end.Row(end.Seconds - left, false);
            }
            if (reveal)
            {
                if (age < open.Seconds) return open.Row(age, false);
                age -= open.Seconds;
                span -= open.Seconds;
            }
            if (!timed) return loop.Row(age, true);
            // The hold joins both endpoints exactly at phase zero. Fit whole
            // breaths between them, or hold the common key on a late arrival.
            if (span < .5f * loop.Seconds) return loop.Start;
            float cycles = Mathf.Max(1, Mathf.Round(span / loop.Seconds));
            return loop.Row(Mathf.Min(1, age / span) * cycles * loop.Seconds, true);
        }

        float TornadoRow(in AreaView cue)
        {
            var mark = SeeMark(in cue, true);
            var form = _spellForms[Shape.Tornado];
            if (_calm) return form.Rest;
            // Flight ends on the same pose that Hold starts with. A stalled
            // observation can wait there, but cannot initiate a landing.
            float offset = _clock - mark.Deadline;
            return mark.Landed ? form.Tracks[(int)Motion.Hold].Row(offset, true) :
                form.Tracks[(int)Motion.Flight].Row(Mathf.Min(-.000001f, offset), true);
        }

        float RailRow(Shape shape, in AreaView wall, int variant)
        {
            var form = _spellForms[shape];
            if (_calm) return form.Rest;
            if (wall.EndsAt > wall.StartedAt && wall.StartedAt > 0)
            {
                float age = (float)((_serverMs - wall.StartedAt) * .001);
                float left = (float)((wall.EndsAt - _serverMs) * .001);
                // Never fold an active wall flat. Keep at least half its height
                // even on the first and last observations of the solid tiles.
                if (left < .22f)
                {
                    var finish = form.Tracks[(int)Motion.Finish];
                    return finish.Row(finish.Seconds * Mathf.Lerp(0, .46f, 1 - left / .22f), false);
                }
                if (age < .24f)
                {
                    var rise = form.Tracks[(int)Motion.Reveal];
                    return rise.Row(rise.Seconds * Mathf.Lerp(.36f, 1, age / .24f), false);
                }
            }
            return form.Tracks[(int)Motion.Hold].Row(_clock + variant * .25f, true);
        }
    }
}
