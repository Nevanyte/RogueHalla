using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Transient personal invocations and persistent, independently delivered world objects.</summary>
    public sealed partial class InkCanvas
    {
        // Unlike a cast, a field is sampled only while its current row exists. No inferred endpoints.
        public void Marker(InkMove move, Vector3 at, float angle, float seconds, float scale, uint seed, bool active)
        {
            if (!Finite(seconds) || !Frame(at, angle, scale, seed, active ? 1 : .69f)) return;
            float cycle = _reduced ? .25f : Mathf.Repeat(seconds * .76f + Dice(5), 1);
            var center = Lift(move == InkMove.ScoutFalcon ? 1.14f : move == InkMove.Hook || move == InkMove.Bolas ? .62f : .18f);
            if (move == InkMove.Smuggler || move == InkMove.CrownPower || move == InkMove.Bounty ||
                move == InkMove.Fort || move == InkMove.StillMind) center += Lift(1.76f);
            Emblem(move, center, cycle, 1, true);
        }

        // Three dissimilar glints stay above the health bar with a gap between
        // them even at rest. The shared brush has a hard cap, so retain a fallback.
        internal bool Dazed(Vector3 at, float seconds, uint seed, bool frozen)
        {
            if (!Finite(seconds) || _n + 140 > VertexLimit || _i + 360 > IndexLimit ||
                !Frame(at + Vector3.up * 3.15f, 0, 1, seed)) return false;
            var ink = frozen ? Frost : Sun;
            float turn = _reduced ? 0 : seconds * 2.1f;
            for (int k = 0; k < 3; k++)
            {
                float a = k * 2.0944f + turn;
                float spin = .89f + .42f * Mathf.Cos(a);
                float width = .205f + .038f * Mathf.Cos(a);
                var c = V((k - 1) * .42f, .125f * Mathf.Sin(a));
                Splint(c, spin, width * 1.29f, .089f, ink.Deep, ink.Body);
                Splint(c, spin + 1.57f, width, .078f, ink.Deep, ink.Body);
                Glint(c, spin, width, ink.Light);
            }
            return true;
        }

        // Owner notices have no public aim point. Keep their symbols upright in
        // screen space and draw an accent only from the matching performed action.
        internal void Receipt(InkMove move, Vector3 at, float side, float phase, uint seed, Vector3? hand, bool largePotion)
        {
            if (move < InkMove.WardensCage || move > InkMove.Bounty || !(phase >= 0 && phase < 1)) return;
            float p = _reduced ? .36f : phase;
            if (!Frame(at, 0, .91f, seed, _reduced ? .78f : Fade(p))) return;
            Vector3? socket = null;
            if (!_spatial && !_reduced && hand.HasValue)
            {
                Vector3 offset = hand.Value - at;
                if (offset.sqrMagnitude < 16) socket = V(offset.x / _dx.x, offset.y / _dy.y);
            }
            Invoke(move, p, socket, side < 0 ? -1 : 1, true, largePotion);
        }

        void Invoke(InkMove move, float p, Vector3? wrist = null, float side = 1, bool live = false, bool largePotion = false)
        {
            float press = Ease(p * 3.9f);
            float lift = Ease(Phase(.08f, .79f, p));
            // Offset to the side of the owner. Never place a quest mark on a guessed victim.
            var center = V(side * ((live ? .91f : .69f) + .26f * press), .12f, .82f + lift * .61f);
            if (live && SkillReceipt(move, center, p, side, wrist, largePotion)) return;
            if (!_low)
            {
                Set ink = move switch
                {
                    InkMove.Smite or InkMove.Warhorn or InkMove.RebirthEgg or InkMove.LanternWard => Sun,
                    InkMove.BlindRage or InkMove.WallBuster or InkMove.ShoulderCharge => Fire,
                    InkMove.Bolas or InkMove.SwapStick or InkMove.Bounty or InkMove.Stasis => Dusk,
                    InkMove.ForgetMeNotSeed or InkMove.FeedOrHuntDamage or InkMove.StillMind => Moss,
                    InkMove.WardensCage or InkMove.Turret or InkMove.Hook => Steel,
                    _ => Jade
                };
                // A stroke leads from the wrist to the seal. Stationary live markers
                // skip this gesture and never replay it on a new snapshot.
                float open = Phase(0, .41f, p);
                if (open < 1 && (!live || wrist.HasValue))
                {
                    var from = wrist ?? V(.22f, -.17f, .97f);
                    var tip = center + V(side * .19f * press, .22f, .29f);
                    var bend = V(side * .33f, -.34f, -.29f);
                    float start = live ? Phase(.62f, 1, open) : open;
                    float end = live ? .23f + .77f * Ease(open * 2) : 1;
                    Bow(from, tip, bend, .33f, Thin(ink.Deep, .38f), ink.Body, start, end);
                    Bow(from, tip, bend, .119f, ink.Light, ink.Tip, start, end);
                }
                Scatter(center, .23f, 4.5f, 1.11f, .067f, 10, p, ink, .56f);
            }
            Emblem(move, center, p, press, false);
        }

        void Emblem(InkMove move, Vector3 c, float p, float write, bool loop)
        {
            float pulse = Wave(p);
            float spread = loop ? .92f + pulse * .043f : .4f + .61f * write;
            float spin = loop ? Tau * p : 2.5f * Ease(p);
            float cut = loop ? 0 : Phase(.56f, 1, p);
            switch (move)
            {
                case InkMove.WardensCage: Cage(c, spread, cut); break;
                case InkMove.Hook: Grapple(c, spin, write, loop); break;
                case InkMove.ShoulderCharge: Charge(c, write, cut); break;
                case InkMove.Tornado: Vortex(c, spin, spread, loop); break;
                case InkMove.Turret: Turret(c, spread, loop ? pulse * .077f : .26f * (1 - write)); break;
                case InkMove.RebirthEgg: Hatch(c, spread, cut); break;
                case InkMove.Warhorn: Horn(c, p, spread); break;
                case InkMove.Smite: Smite(c, p, write); break;
                case InkMove.SpellShield: Shield(c, spread, false); break;
                case InkMove.ForgetMeNotSeed: Seed(c, spread, pulse); break;
                case InkMove.SwapStick: Exchange(c, spin, spread, false); break;
                case InkMove.LanternWard: Lantern(c, spread, pulse); break;
                case InkMove.Cleanse: Cleanse(c, spin, spread, cut); break;
                case InkMove.ScoutFalcon: Falcon(c, pulse, spread); break;
                case InkMove.Stasis: Hourglass(c, p, spread); break;
                case InkMove.Bolas: SpinWeights(c, spin, spread, loop); break;
                case InkMove.WallBuster: Hammer(c, write, cut); break;
                case InkMove.BlindRage: Fangs(c, spread, false); break;
                case InkMove.StillMind: Meditation(c, spin, spread); break;
                case InkMove.CrownPower: Crown(c, spread); break;
                case InkMove.TheBargain: Scales(c, spread, pulse); break;
                case InkMove.TradeUp: Exchange(c, spin, spread, true); break;
                case InkMove.ChefsKiss: Steam(c, spread, pulse); break;
                case InkMove.FeedOrHuntDamage: Fangs(c, spread, true); break;
                case InkMove.WarmCoat: Mantle(c, spread, cut); break;
                case InkMove.BreakersHelm: Helmet(c, spread); break;
                case InkMove.WindEmblem: Wind(c, spread, cut); break;
                case InkMove.Potion: Draught(c, spread, p); break;
                case InkMove.Smuggler: Parcel(c); break;
                case InkMove.Fort: Shield(c, spread, true); break;
                case InkMove.Bounty: Bounty(c, spread); break;
            }
        }

        void Cage(Vector3 c, float s, float cut)
        {
            Seal(c, .92f * s, .21f, .177f, Steel.Deep, Sun.Light);
            for (int i = 0; i < 7; i++)
            {
                var foot = c + Ray(i * Tau / 7, .85f * s);
                var tip = foot + Lift(s * (1.29f - cut * .51f));
                var bend = Ray(i * Tau / 7, .24f);
                Bow(foot, tip, bend, .27f, Coal, Steel.Deep);
                Bow(foot, tip, bend, .12f, Steel.Body, Sun.Tip);
                Nib(tip, Lift(.31f * s), Ray(i * Tau / 7 + 1.57f, .094f), Steel.Deep, Sun.Light);
            }
            Seal(c + Lift(s * (.97f - cut * .4f)), .87f * s, -.51f, .103f, Steel.Body, Sun.Light);
        }

        void Grapple(Vector3 c, float spin, float write, bool loop)
        {
            float angle = loop ? -.43f : -.74f + spin * .31f;
            var head = c + V(.11f, 0, .21f);
            float radius = .43f * (.54f + write * .46f);
            Arc(head, radius, angle + 1.62f, -4.81f, .28f, Steel.Deep, Coal, tilt: .34f);
            Arc(head, radius, angle + 1.62f, -4.81f, .17f, Steel.Body, Sun.Light, tilt: .34f);
            Arc(head, radius + .031f, angle + 1.51f, -4.38f, .063f, Paper, Steel.Tip, tilt: .34f);
            var barb = head + Ray(angle - 3.18f, radius);
            Nib(barb, Ray(angle + 1.57f, .26f), Ray(angle, .15f), Sun.Body, Paper);
            if (!loop) Chain(head + Ray(angle + 1.62f, radius), c + V(-.88f * write, .54f), V(0, .31f, .16f), .082f, 5, spin, Sun.Tip);
        }

        void Charge(Vector3 c, float t, float cut)
        {
            for (int j = -1; j <= 1; j++)
            {
                var tip = c + V(t * (.74f - .44f * Mathf.Abs(j)), .43f * j);
                var root = tip - V(1.23f + .35f * t, .26f * j);
                var bow = V(0, -.27f * j);
                Bow(root, tip, bow, .46f, Steel.Deep, Fire.Body, cut);
                Bow(root, tip, bow, .216f, Fire.Body, Sun.Tip, cut);
                Bow(root, tip, bow, .064f, Fire.Light, Paper, cut);
            }
            Arc(c, .81f * t, -1.01f, 2.1f, .184f, Fire.Body, Paper, tilt: .37f);
        }

        void Vortex(Vector3 c, float a, float s, bool loop)
        {
            for (int j = 0; j < 4; j++)
            {
                float turn = .13f + a + 2.06f * j;
                var baseAt = c + Lift(.41f * j) + V(.11f * Mathf.Sin(turn), 0);
                float r = (.19f + .182f * j) * s;
                Arc(baseAt, r, turn, 4.84f, .39f, Jade.Deep, Jade.Body, .56f, .134f, .87f);
                Arc(baseAt, r + .03f, turn, 4.73f, .22f, Jade.Light, Frost.Light, .55f, .134f, .77f);
                Arc(baseAt, r + .11f, turn, 4.69f, .065f, Jade.Tip, White, .52f, .082f);
                if (!_low && !loop) Splint(baseAt + Ray(turn, r * 1.53f), turn + 1.57f, .21f, .068f, Coal, Jade.Echo);
            }
        }

        void Turret(Vector3 c, float s, float recoil)
        {
            var mid = c + Lift(.27f);
            Seal(c, .55f * s, -.4f, .22f, Steel.Deep, Sun.Light);
            for (int j = -1; j <= 1; j += 2)
            {
                var leg = c + V(-.48f, j * .42f);
                Nib((leg + mid) * .5f, (leg - mid) * .73f, V(.15f, 0), Coal, Steel.Body);
            }
            var muzzle = mid + V(.89f * s - recoil, .18f, .37f);
            var edge = V(0, .17f, .046f);
            Panel(mid - edge, mid + edge, muzzle + edge, muzzle - edge, Steel.Deep, Sun.Body);
            Nib(mid, V(.44f, 0, .13f), V(0, .39f), Steel.Deep, Steel.Body);
            Nib(mid, V(.27f, 0, .08f), V(0, .22f), Sun.Body, Sun.Tip);
            Nib(muzzle, V(.15f, 0), V(0, .261f), Coal, Sun.Light);
        }

        void Horn(Vector3 c, float p, float s)
        {
            var mouth = c + V(.44f, .22f, .37f);
            var tail = c - V(.71f, .13f, 0);
            var heel = tail - V(.09f, .54f);
            var curve = mouth - V(.27f, .56f);
            Brush(tail, heel, curve, mouth, .71f, Coal, Sun.Deep, bias: .77f);
            Brush(tail, heel, curve, mouth, .56f, Steel.Body, Sun.Light, bias: .77f);
            Brush(tail, heel, curve, mouth, .18f, Sun.Body, Sun.Tip, bias: .91f);
            Nib(mouth, V(.1f, .38f, .32f), V(.17f, 0), Sun.Deep, Sun.Body);
            for (int i = 0; i < 3; i++)
            {
                float t = Phase(i * .12f, .73f + i * .13f, p);
                Arc(mouth, .17f + t * 1.17f, -1.14f, 2.28f, .145f * s * Bell(t), Sun.Body, Paper, tilt: .44f);
            }
        }

        void SpinWeights(Vector3 c, float a, float s, bool loop)
        {
            int n = loop ? 2 : 3;
            for (int i = 0; i < n; i++)
            {
                float turn = i * Tau / n + a * 2;
                var weight = c + Ray(turn, .75f * s, .18f * Mathf.Sin(turn));
                var arc = Ray(turn - 1.57f, .21f * s);
                Bow(c, weight, arc, .111f, Coal, Steel.Deep);
                Bow(c, weight, arc, .043f, Sun.Tip, Sun.Light);
                Nib(weight, Ray(turn, .21f), Ray(turn + 1.57f, .173f), Coal, Steel.Body);
                Glint(weight, turn, .19f, Sun.Tip);
                Arc(c, .78f * s, turn - 1.3f, 1.27f, .15f, Thin(Sun.Body, .03f), Sun.Light);
            }
        }
    }
}
