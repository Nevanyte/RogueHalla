using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>
    /// The presentation clock releases a cue after actor interpolation. Own only the scalars needed
    /// for that drawing. No input, targeting, cooldown or hit inference occurs in this layer.
    /// </summary>
    public sealed partial class ArenaView
    {
        struct StrokeCue
        {
            public uint Actor, Seed;
            public byte SigKind;
            public InkMove Move;
            public bool Gather, Personal, LargePotion;
            public float Start, Duration, Turn, Side;
            public int Palette;
        }

        const int StrokeLimit = 64;
        readonly StrokeCue[] _strokes = new StrokeCue[StrokeLimit];
        int _strokeCount;
        uint _inkSerial;
        InkCanvas _actions, _flight, _objects, _seeds;

        void SetupBrush()
        {
            // The actor's silhouette and bars always sort over large gestures. A privately
            // delivered seed alone can show through fog. Rebirth eggs keep their existing layer.
            var root = Child("Combat brush");
            _actions = new InkCanvas(root, false, 1530);
            _flight = new InkCanvas(root, false, 28999);
            _objects = new InkCanvas(root, false, 1570);
            _seeds = new InkCanvas(root, false, VisionFog.SortingOrder + 1);
        }

        void ClearBrush()
        {
            _fieldwork?.ForgetQuestMotion();
            _inkSerial = 0;
            _strokeCount = 0;
            _actions?.Clear();
            _objects?.Clear();
            _flight?.Clear();
            _seeds?.Clear();
        }

        void DisposeBrush()
        {
            _actions?.Dispose();
            _objects?.Dispose();
            _seeds?.Dispose();
            _flight?.Dispose();
            _wishFx?.Dispose();
        }

        void ForgetStroke(int index)
        {
            _strokeCount--;
            for (int j = index; j < _strokeCount; j++) _strokes[j] = _strokes[j + 1];
        }

        // A mark on a creature goes with it to its renewed id (SpriteActorPresenter.VisibleMotion.cs).
        void CarryStrokes()
        {
            for (int i = 0; i < _strokeCount; i++)
                if (_actors.TryRenewed(_strokes[i].Actor, out uint next)) _strokes[i].Actor = next;
        }

        void StartStroke(uint actor, InkMove move, int palette, float turn, float windup = 0, bool personal = false, bool strong = false)
            => BeginStroke(actor, move, palette, turn, windup, personal, strong, 0);

        void BeginStroke(uint actor, InkMove move, int palette, float turn, float windup, bool personal, bool strong,
            byte sigKind, bool largePotion = false)
        {
            if (move == InkMove.None || float.IsInfinity(turn) || float.IsNaN(turn)) return;
            var now = Time.unscaledTime;
            bool gathering = windup > 0;
            bool contact = move == InkMove.Hit || move == InkMove.Critical;
            for (int i = _strokeCount - 1; i >= 0; i--)
            {
                ref var other = ref _strokes[i];
                if (other.Actor != actor) continue;
                if (contact && (other.Move == InkMove.Hit || other.Move == InkMove.Critical) && now - other.Start < .12f)
                {
                    // Combine simultaneous contacts without replaying their high-contrast first frame.
                    if ((move == InkMove.Critical || strong) && other.Move != InkMove.Critical)
                    {
                        other.Move = InkMove.Critical;
                        other.Duration = MoveBook.Seconds(InkMove.Critical);
                        other.Start = now;
                        other.Turn = turn;
                        other.Palette = palette;
                        _actors.SculptureCue(actor, InkMove.Critical, -turn, 0, true);
                    }
                    return;
                }
                if (other.Move == move || (personal && other.Personal) || (other.Gather && gathering)) ForgetStroke(i);
            }
            if (!personal) _actors.SculptureCue(actor, move, -turn, windup, strong);
            // Keep the actual Hit response on the rig. The stronger third contact reuses
            // the ink and light timing of a critical without changing the delivered receipt.
            if (strong && move == InkMove.Hit) move = InkMove.Critical;
            if (_strokeCount == StrokeLimit) ForgetStroke(0);
            _strokes[_strokeCount++] = new StrokeCue
            {
                Move = move, Actor = actor, Palette = palette, SigKind = sigKind, Seed = actor * 3727u + ++_inkSerial,
                Turn = turn, Start = now, Duration = gathering ? windup : MoveBook.Seconds(move),
                Gather = gathering, Personal = personal, LargePotion = largePotion,
                Side = personal ? _actors.NoticeSide(actor) : 1
            };
        }

        int PigmentOf(uint actor)
        {
            return _actors.VisibleBody(actor) && _actors.TrySoundContext(actor, out _, out var faction, out _, out _) ? (int)faction : -1;
        }

        // Validate before removing the currently displayed weapon stroke.
        internal static bool AcceptWeaponStroke(bool gather, ushort windup, float age, bool living, bool wrongWeapon) =>
            (!gather || windup != 0) && age < .35f && living && !wrongWeapon;

        void StrokeFromFx(in PendingFx f, Vector3 at)
        {
            if (!_actors.VisibleBody(f.Subject)) return;
            if (f.Kind == FxKind.Windup || f.Kind == FxKind.Swing)
            {
                bool living = _actors.IsLiving(f.Subject);
                bool wrong = living && _actors.TrySoundContext(f.Subject, out var held, out _, out var kind, out _) &&
                    kind == ActorKind.Player && (byte)held != f.Weapon;
                if (!AcceptWeaponStroke(f.Kind == FxKind.Windup, f.WindupMs,
                    Time.unscaledTime - f.CreatedAt, living, wrong)) return;
            }
            if (f.Kind == FxKind.Cancel || f.Kind == FxKind.Swing || f.Kind == FxKind.Stagger || f.Kind == FxKind.Windup)
                for (int i = _strokeCount - 1; i >= 0; i--)
                    if (_strokes[i].Actor == f.Subject && _strokes[i].Move >= InkMove.Sword && _strokes[i].Move <= InkMove.Fists)
                        ForgetStroke(i);

            switch (f.Kind)
            {
                case FxKind.Windup:
                case FxKind.Swing:
                    bool gather = f.Kind == FxKind.Windup;
                    StartStroke(f.Subject, MoveBook.Weapon(f.Weapon), PigmentOf(f.Subject), -f.A,
                        gather ? f.WindupMs * .001f : 0);
                    break;
                case FxKind.Hit:
                case FxKind.Block:
                    var dir = _actors.VisibleBody(f.By) && _actors.TryPosition(f.By, out var from) ? at - from : Vector3.right;
                    var move = f.Kind == FxKind.Block ? InkMove.Block :
                        f.Passive ? InkMove.Glance : f.Crit ? InkMove.Critical : InkMove.Hit;
                    var painter = f.Kind == FxKind.Block ? f.Subject : f.By;
                    StartStroke(f.Subject, move, PigmentOf(painter), Mathf.Atan2(dir.y / GroundSquash, dir.x),
                        strong: move == InkMove.Hit && _actors.IsFinishingStroke(f.By));
                    break;
                case FxKind.Stagger: StartStroke(f.Subject, InkMove.Stagger, -1, 0); break;
                case FxKind.SigHit: BeginStroke(f.Subject, MoveBook.Signature(f.SigKind), -1, 0, 0, false, false, f.SigKind); break;
                case FxKind.Heal: StartStroke(f.Subject, InkMove.Heal, -1, 0); break;
            }
        }

        void RangedRelease(uint actor, WeaponId weapon, float angle)
        {
            StartStroke(actor, MoveBook.Weapon((byte)weapon), PigmentOf(actor), -angle);
        }

        void StrokeFromEvent(WireEvent ev)
        {
            if (ev.Kind == EventKind.Death)
            {
                if (_actors.Contains(ev.Id)) StartStroke(ev.Id, InkMove.Fall, PigmentOf(ev.Id), 0);
                return;
            }
            // Spell and award notices carry no entity ID or public aim point.
            if (_localId == 0 || _visionSession == null || _visionSession.PlayerId != _localId || !_actors.IsLiving(_localId)) return;
            InkMove cue = InkMove.None;
            if (ev.Kind == EventKind.Toast)
            {
                _fieldwork?.AwardNotice(ev.ToastText, Time.unscaledTime);
                cue = MoveBook.OwnerNotice(ev.ToastText);
            }
            else if (ev.Kind == EventKind.WindEmblem) cue = InkMove.WindEmblem;
            else if (ev.Kind == EventKind.PotionNotice &&
                    (ev.PotionNotice == (byte)PotionNotice.Used || ev.PotionNotice == (byte)PotionNotice.LargeUsed))
                cue = InkMove.Potion;
            if (cue == InkMove.None) return;
            bool largePotion = ev.Kind == EventKind.PotionNotice && ev.PotionNotice == (byte)PotionNotice.LargeUsed;
            BeginStroke(_localId, cue, PigmentOf(_localId), 0, 0, true, false, 0, largePotion);
            _actors.PersonalAction(_localId, cue, largePotion);
        }

        void DrawStrokes(bool reduced)
        {
            bool crowded = _strokeCount > 12;
            _actions.Begin(reduced, crowded || Quality.Particles <= .5f);
            float now = Time.unscaledTime;
            for (int i = _strokeCount - 1; i >= 0; i--)
            {
                var cue = _strokes[i];
                float p = (now - cue.Start) / cue.Duration;
                bool weapon = cue.Move >= InkMove.Sword && cue.Move <= InkMove.Fists;
                if (!(p >= 0 && p < 1) || !_actors.VisibleBody(cue.Actor) || !_actors.TryPosition(cue.Actor, out var at) ||
                    (cue.Personal && (cue.Actor != _localId || _visionSession?.PlayerId != cue.Actor)) || ((cue.Personal || weapon) && !_actors.IsLiving(cue.Actor)))
                {
                    ForgetStroke(i);
                    continue;
                }
                if (cue.Move == InkMove.Fall && _actors.HasVisibleFigure(cue.Actor))
                {
                    _actions.FallFigure(at, p, cue.Palette, cue.Seed);
                    continue;
                }
                if (cue.Personal && _actors.PaintSkillNotice(_actions, cue.Actor, cue.Move,
                        at, cue.Side, p, cue.Seed, cue.LargePotion)) continue;
                if (weapon && _actors.PaintFigure(_actions, cue.Actor, cue.Move, at, cue.Turn, p,
                        cue.Gather, cue.Palette, cue.Seed, crowded && cue.Actor != _localId)) continue;
                float scale = cue.Personal ? .91f : crowded && cue.Actor != _localId ? .72f : .91f;
                if (!cue.Gather && !cue.Personal && _actors.PaintResponse(_actions, cue.Actor, cue.Move,
                        cue.SigKind, at, cue.Turn, p, scale, cue.Palette, cue.Seed)) continue;
                if (cue.Gather) _actions.Gather(cue.Move, at, cue.Turn, p, scale, cue.Palette, cue.Seed);
                else _actions.Paint(cue.Move, at, cue.Turn, p, scale, cue.Palette, cue.Seed);
            }
            if (!reduced && _localId != 0 && _visionSession?.PlayerId == _localId)
                _actors.PaintDrawnBow(_actions, _localId);
            _actions.End();
            _actors.PlaceGesture(_actions);
        }
    }
}
