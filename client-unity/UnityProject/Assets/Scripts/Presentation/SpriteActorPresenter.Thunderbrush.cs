using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Time a whole painted pose before its hand sockets are sampled. Never offset the observed actor root.</summary>
    public sealed partial class SpriteActorPresenter
    {
        // A gesture belongs in the scenery at its recipients' feet. Reserve the lowest
        // intersecting actor's shadow, weapon, silhouette and overheads as one stack.
        internal void PlaceGesture(InkCanvas brush)
        {
            if (brush.Used == 0) return;
            Bounds area = brush.Envelope;
            int order = 28800;
            area.Expand(new Vector3(1.6f, 1.1f, 1f));
            foreach (var pair in _active)
            {
                var a = pair.Value;
                if (!a.Root.activeSelf || !area.Intersects(a.Body.bounds)) continue;
                order = Mathf.Min(order, a.Body.sortingOrder);
            }
            if (order == 28800)
            {
                float row = -brush.BackRow / (ArenaView.Scale * ArenaView.GroundSquash);
                order = Mathf.Clamp(2000 + Mathf.RoundToInt(row * .5f), 2000, 28800);
            }
            brush.Sort(order - 10);
        }

        internal void PersonalGesture(uint id, InkMove gesture) => PersonalAction(id, gesture, false);

        internal void PersonalAction(uint id, InkMove gesture, bool campPotion)
        {
            if (!_active.TryGetValue(id, out var art) || !art.VisibleForCombatCue) return;
            float now = Time.unscaledTime;
            if (art.AttackUntil > now || art.BlockUntil > now || art.WindupUntil > now) return;
            byte clip = gesture switch
            {
                InkMove.Hook or InkMove.WallBuster or InkMove.Smite or InkMove.ShoulderCharge or InkMove.Bolas => 1,
                InkMove.SpellShield or InkMove.Stasis or InkMove.BlindRage or InkMove.BreakersHelm => 2,
                _ => 0
            };
            art.Gesture = gesture;
            art.Figure?.Notice(gesture, Now(), campPotion);
            art.WishClip = clip;
            art.WishAt = now;
            art.WishUntil = now + MoveBook.Seconds(gesture);
        }

        static float Fraction(float now, float start, float end) => Mathf.Clamp01((now - start) / Mathf.Max(.001f, end - start));

        static float Press(float t)
        {
            float u = 1 - Mathf.Clamp01(t);
            return 1 - u * u * u;
        }

        // Keep the impact drawing for one beat and spend more drawings on the follow-through.
        // Preserve per-direction sheets and the server-triggered start and end, including short clips.
        static int GestureFrame(Art a, float now, float elapsed, float fps, int count, bool dead, bool loop)
        {
            int steps = Mathf.Max(1, count);
            int raw = Mathf.Max(0, Mathf.FloorToInt(elapsed * Mathf.Max(1, fps)));
            if (loop) return raw % steps;
            if (steps < 2) return 0;
            float phase = Mathf.Clamp01(elapsed * Mathf.Max(1, fps) / steps);
            if (dead) phase = Press(Mathf.Max(0, phase - .076f) * 1.1f);
            else if (a.WishUntil > now)
            {
                float t = Fraction(now, a.WishAt, a.WishUntil);
                phase = t < .35f ? .24f * Press(t / .35f) : .24f + .76f * Press((t - .35f) / .65f);
            }
            else if (a.HitUntil > now || a.BlockUntil > now) phase = Press((phase - .13f) * 1.15f);
            return Mathf.Min(steps - 1, (int)(steps * phase));
        }

        // The body layer and weapon take the same displacement through BodySocket. Bars, ground marks,
        // selection, walking and impact locations continue to use the unmodified transform on the parent.
        static void DrawGesture(Art a, float now, float facing, StormInkWeaponMotion.Phase phase, float progress,
            bool reduced, bool neutral)
        {
            if (reduced || neutral || !a.VisibleForCombatCue) return;
            bool walking = a.Gait.Walking;
            float press = 0, raise = 0;
            float right = Mathf.Cos(facing);
            float mass = a.Faction == FactionId.Frost ? .73f : a.Faction == FactionId.Fire ? 1.14f : 1;
            if (a.WishUntil > now)
            {
                float t = Fraction(now, a.WishAt, a.WishUntil);
                float opening = Mathf.Sin(Mathf.PI * t);
                float reach = t <= .29f ? -Press(t / .29f) : t <= .44f ?
                    -1 + 2 * Press((t - .29f) / .15f) : 1 - Mathf.SmoothStep(0, 1, (t - .44f) / .56f);
                switch (a.Gesture)
                {
                    case InkMove.LastStand:
                    case InkMove.Cleanse:
                    case InkMove.Swarm:
                    case InkMove.StillMind: raise = .117f * opening; press = -.27f * reach; break;
                    case InkMove.Trial:
                    case InkMove.Hook:
                    case InkMove.WallBuster: press = 1.14f * reach; raise = -.06f * Mathf.Abs(reach); break;
                    case InkMove.Blaze:
                    case InkMove.ShoulderCharge: press = 1.25f * opening; raise = -.07f * opening; break;
                    default: press = .66f * reach; raise = .049f * opening; break;
                }
            }
            else if (phase == StormInkWeaponMotion.Phase.Strike)
                press = a.WeaponId == WeaponId.Bow ? -.44f : a.WeaponId == WeaponId.Axe ? 1.24f : 1;
            else if (a.HitUntil > now || a.BlockUntil > now)
            {
                bool guard = a.BlockUntil > now;
                float t = guard ? Fraction(now, a.BlockAt, a.BlockUntil) : Fraction(now, a.HitAt, a.HitUntil);
                press = (guard ? -.45f : -.86f) * (1 - Press((t - .16f) / .84f));
                raise = -.028f * (1 - t);
            }
            else if (phase == StormInkWeaponMotion.Phase.Ready || a.WindupUntil > now)
            {
                float t = phase == StormInkWeaponMotion.Phase.Ready ? progress : Fraction(now, a.WindupAt, a.WindupUntil);
                press = -.53f * Press(t);
                raise = -.063f * Press(t);
            }
            else if (phase == StormInkWeaponMotion.Phase.Follow || (a.AttackUntil > now && !a.LocalCue))
            {
                float t = phase == StormInkWeaponMotion.Phase.Follow ? progress : Fraction(now, a.AttackAt, a.AttackUntil);
                press = (a.WeaponId == WeaponId.Bow ? -.44f : 1) * (1 - Mathf.SmoothStep(0, 1, t));
                raise = (a.WeaponId == WeaponId.Axe ? -.073f : .026f) * Mathf.Sin(t * Mathf.PI);
            }
            else if (walking)
            {
                int n = a.Appearance?.Walk != null ? Mathf.Max(2, a.Appearance.Walk.Length / 8) : 6;
                float t = a.Gait.Phase * (2 * Mathf.PI / n);
                raise = .041f * Mathf.Abs(Mathf.Sin(t));
                press = .18f * Mathf.Sin(t);
            }
            else return;
            var body = a.Body.transform;
            body.localPosition += mass * new Vector3(right * press * .082f, raise - Mathf.Sin(facing) * press * .036f);
        }
    }
}
