using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>A single local ink key, hard cut to colour, then a dry lift. Time on the game clock is never held.</summary>
    public sealed partial class InkCanvas
    {
        // The first drawing is deliberately held. The next sample jumps to a different silhouette.
        // No full-screen exposure, repeated inversion, hit pause or camera change.
        void Contact(InkMove move, float p, Set paint) => ContactAt(move, p, paint, Lift(.99f));

        void ContactAt(InkMove move, float p, Set paint, Vector3 c)
        {
            bool crit = move == InkMove.Critical;
            float scale = crit ? 1.22f : move == InkMove.Glance ? .51f : .82f;
            if (_reduced || move == InkMove.Glance)
            {
                Splint(c + V(.45f, .09f), .54f, scale * .66f, scale * .17f, paint.Deep, paint.Light);
                Splint(c + V(.45f, .09f), .54f, scale * .59f, scale * .075f, paint.Tip, Paper);
                return;
            }
            float beat = crit ? .044f / MoveBook.Seconds(move) : .142f;
            if (p < beat)
            {
                Key(c, scale, crit, paint);
                return;
            }
            float t = Phase(beat, 1, p);
            float speed = Ease(t * 1.24f);
            Splash(c, .37f, 2.94f, scale * 1.55f, t, paint, true, crit ? 10 : 6);
            int n = crit ? 13 : 8;
            if (_low) n = 6;
            for (int i = 0; i < n; i++)
            {
                float a = (i + Dice(i + 1) * .83f) * Tau / n;
                if (i % 3 == 1) a *= .21f;
                float length = scale * (.44f + Dice(81 + i) * 1.21f);
                if (i == 0) { a = .19f; length = 2.13f * scale; }
                float width = (.119f + Dice(51 + i) * .123f) * scale * (1 - t * .94f);
                var start = c + Ray(a, (.16f + speed * .77f) * length);
                var end = c + Ray(a, (.65f + speed * .53f) * length, (1 - t) * .12f);
                var bend = Ray(a + 1.57f, i % 2 == 0 ? .17f : -.084f);
                Bow(start, end, bend, width * 1.35f, paint.Deep, paint.Body);
                Bow(start, end, bend, width * .72f, paint.Light, paint.Tip);
                if (i % 3 == 0) Bow(start, end, bend, width * .28f, Paper, White);
            }
            if (crit)
            {
                var root = c - V(.92f * scale, .61f);
                var peak = c + V(1.83f * scale, .76f);
                Bow(root, peak, V(.14f, -.45f), .29f * (1 - t), paint.Deep, paint.Body, speed);
                Bow(root, peak, V(.15f, -.45f), .1f * (1 - t), paint.Tip, Paper, speed);
            }
            Glint(c, .18f, .71f * scale * Fade(t, 0), paint.Light);
            Scatter(c, 0, Tau, 1.84f * scale, .115f, crit ? 21 : 13, t, paint, .71f);
        }

        void Key(Vector3 c, float s, bool heavy, Set col)
        {
            if (!heavy)
            {
                // A pair of broken pigment cuts. Keep the black-and-white hold for the strongest blows.
                var a = c - V(.71f, .27f) * s;
                var b = c + V(1.44f, .29f) * s;
                var bend = V(.13f, -.18f, .04f);
                Bow(a, b, bend, s * .37f, col.Deep, col.Body, dry: .91f);
                Bow(a, b, bend, s * .19f, col.Light, col.Tip, dry: .28f);
                Bow(a + V(.08f, .09f), b, bend, s * .057f, col.Tip, White, .13f, .82f);
                float twist = Dice(63) > .5f ? 1 : -1;
                for (int i = 0; i < (_low ? 3 : 6); i++)
                {
                    float tilt = twist * (i % 2 == 0 ? 1 : -1) * (.39f + .94f * Dice(i + 79));
                    var edge = c + Ray(tilt, s * (.51f + .56f * Dice(i + 34)));
                    var dir = Ray(tilt, s * (.19f + .25f * Dice(i + 5)));
                    Nib(edge, dir, Ray(tilt + 1.57f, .075f * s), col.Deep, col.Light);
                    if (!_low) Splint(edge + dir * 1.1f, tilt, .099f * s, .037f * s, col.Body, col.Tip);
                }
                return;
            }
            int rays = _low ? 7 : 11;
            for (int j = 0; j < rays; j++)
            {
                float a = (j + .45f * Dice(j * 5)) * Tau / rays;
                float len = s * (.42f + .75f * Dice(j + 21));
                var point = c + Ray(a, len);
                Face(c + Ray(a - .47f, s * .31f), c + Ray(a + .61f, s * .37f), point, Coal);
                if (!_low && (j & 1) == 1)
                    Splint(c + Ray(a, len + .17f), a, .26f, .064f, Coal, White);
            }
            Nib(c, V(1.81f, .19f) * s, V(-.08f, .36f) * s, Coal, Coal);
            Nib(c, V(.45f, 1.57f) * s, V(.21f, -.11f) * s, Coal, Coal);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Tau / 5;
                Splint(c, a + .14f, s * (.43f + Dice(i + 16) * .36f), s * .16f,
                    Coal, White);
            }
            Nib(c, V(1.61f, .15f) * s, V(-.06f, .16f) * s, Paper, White);
            Nib(c, V(.39f, 1.31f) * s, V(.127f, -.06f) * s, White, Paper);
            {
                Vector3 a = c - V(1.66f, 1.09f), b = c + V(2.44f, 1.34f);
                Bow(a, b, V(0, -.28f), .42f, Coal, Coal, dry: .89f);
                Bow(a + V(-.32f, .04f), b - V(.35f, 0), V(0, -.16f), .13f, Coal, Paper, dry: .89f);
                Dash(a + V(.53f, -.08f), b + V(.31f, -.25f), .073f, Coal, .94f);
                Bow(a, b, V(0, -.28f), .15f, Coal, White);
                Bow(a, b, V(0, -.28f), .071f, Paper, White);
            }
        }

        void Deflect(float p, Set col) => DeflectAt(p, col, 1.01f);

        void DeflectAt(float p, Set col, float height)
        {
            float t = Ease(1.63f * p);
            var c = V(-.41f - .26f * t, 0, height);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var end = c + V(-.79f, sign * (.33f + .89f * t), sign * .3f);
                var bend = V(.47f, sign * .18f);
                Bow(c, end, bend, .28f, col.Deep, col.Body, p * .58f);
                Bow(c, end, bend, .17f, White, col.Light, p * .73f);
                Dash(c + V(-.24f, 0), c + V(-1, sign * .51f), .083f * (1 - p), col.Tip);
            }
            if (!_reduced && p < .16f) Glint(c, .16f, .67f, col.Light);
            Scatter(c, Mathf.PI, 2.25f, 1.39f, .092f, 14, p, col);
        }

        // Delivered SigHit has a victim and kind, but no impact normal or direction.
        // Draw one small screen-facing key on the visible victim without inventing either.
        public static bool SupportsSignatureImpact(byte kind) =>
            (kind >= 1 && kind <= 4) || (kind >= 16 && kind <= 20);

        public bool SignatureImpact(byte kind, Vector3 at, float phase, float scale, uint seed)
        {
            if (!SupportsSignatureImpact(kind)) return false;
            if (!(phase >= 0 && phase < 1)) return false;
            float p = _reduced ? .42f : phase;
            if (!Frame(at, 0, scale, seed, _reduced ? .78f : Fade(p))) return true;
            SignatureAt(kind, p, Lift(.96f));
            return true;
        }

        void SignatureAt(byte kind, float p, Vector3 c)
        {
            // The dark key holds briefly before a single luminous pigment change.
            bool key = !_reduced && p < .13f;
            float t = _reduced ? .42f : Phase(.13f, 1, p);
            switch (kind)
            {
                case 1: EmberImpact(c, t, key, Fire); break;
                case 2: SporeImpact(c, t, key); break;
                case 3: RecoilImpact(c, t, key); break;
                case 4: MarkImpact(c, t, key); break;
                case 16: IceImpact(c, t, key); break;
                case 17: SwarmImpact(c, t, key); break;
                case 18: TrialImpact(c, t, key); break;
                case 19: BlazeImpact(c, t, key); break;
                case 20: SunImpact(c, t, key); break;
            }
        }

        void ImpactLine(Vector3 a, Vector3 b, Vector3 bend, float width, Set ink, bool key)
        {
            Bow(a, b, bend, width * 1.35f, Coal, key ? Coal : ink.Deep, dry: .86f);
            Bow(a, b, bend, width * .78f, key ? Paper : ink.Body, key ? White : ink.Light, dry: .56f);
            if (!key && !_low)
                Bow(a, b, bend, width * .24f, ink.Tip, Paper, .12f, .86f);
        }

        void EmberImpact(Vector3 c, float t, bool key, Set ink)
        {
            float drift = Ease(t) * .38f;
            for (int j = -1; j <= 1; j++)
            {
                var root = c + V(j * .28f, -.20f, -.19f);
                var tip = c + V(j * (.61f + drift) + .17f, .17f, .94f - .23f * Mathf.Abs(j) + drift);
                ImpactLine(root, tip, V(-.25f, .04f), .20f - .035f * Mathf.Abs(j), ink, key);
            }
            if (!key) Splint(c + Lift(.13f), .32f, .37f, .09f, ink.Body, Paper);
        }

        void SporeImpact(Vector3 c, float t, bool key)
        {
            for (int j = 0; j < 3; j++)
            {
                float a = j * 2.094f + t * .37f;
                var pod = c + Ray(a, .39f + .48f * Ease(t), .09f * j);
                ImpactLine(c + Ray(a - .8f, .21f), pod, Ray(a + 1.57f, .17f), .13f, Moss, key);
                Nib(pod, Ray(a + .53f, .20f), Ray(a + 1.57f, .13f),
                    key ? Coal : Moss.Deep, key ? Paper : Moss.Light);
                if (!key && !_low) Drop(pod + Ray(a, .19f), Ray(a, .08f), Ray(a + 1.57f, .05f), Moss.Tip);
            }
        }

        void RecoilImpact(Vector3 c, float t, bool key)
        {
            for (int j = -1; j <= 1; j += 2)
            {
                var a = c + V(j * .12f, -.12f);
                var b = c + V(j * (.71f + .29f * Ease(t)), .24f, .45f);
                ImpactLine(a, b, V(-j * .12f, -.34f), .23f, Dusk, key);
                if (!key) Splint(b, j * .73f, .18f, .06f, Dusk.Deep, Dusk.Light);
            }
            ImpactLine(c - V(.31f, 0), c + V(.31f, 0), V(0, .12f), .12f, Dusk, key);
        }

        void MarkImpact(Vector3 c, float t, bool key)
        {
            float s = .48f + .16f * Ease(t);
            Vector3 top = c + Lift(s), bottom = c - Lift(s * .69f);
            Vector3 left = c + V(-s, 0), right = c + V(s, 0);
            ImpactLine(top, left, V(-.06f, .02f), .13f, Dusk, key);
            ImpactLine(right, bottom, V(.06f, -.02f), .13f, Dusk, key);
            ImpactLine(left + V(.08f, 0), bottom, V(-.04f, 0), .095f, Dusk, key);
            ImpactLine(top, right - V(.08f, 0), V(.04f, 0), .095f, Dusk, key);
            if (!key) Splint(c, 1.57f, .25f, .07f, Dusk.Body, Paper);
        }

        void IceImpact(Vector3 c, float t, bool key)
        {
            for (int j = -2; j <= 2; j++)
            {
                float k = Mathf.Abs(j);
                var root = c + V(j * .09f, -.13f, -.20f);
                var tip = c + V(j * (.26f + .12f * Ease(t)), .06f, 1.02f - .21f * k);
                ImpactLine(root, tip, V(-j * .08f, .02f), .19f - .027f * k, Frost, key);
            }
        }

        void SwarmImpact(Vector3 c, float t, bool key)
        {
            for (int j = 0; j < (_low ? 2 : 3); j++)
            {
                float a = .42f + j * 2.094f + .5f * t;
                var pod = c + Ray(a, .49f + .48f * Ease(t), .13f);
                if (key)
                {
                    Nib(pod, Ray(a + .6f, .22f), Ray(a + 2.17f, .13f), Coal, Paper);
                }
                else
                {
                    Moth(pod, a + .69f, .25f, .66f, false);
                    ImpactLine(c + Ray(a - .5f, .26f), pod, Ray(a + 1.57f, .15f), .08f, Moss, false);
                }
            }
        }

        void TrialImpact(Vector3 c, float t, bool key)
        {
            float spread = .49f + .40f * Ease(t);
            for (int j = -1; j <= 1; j += 2)
            {
                var top = c + Lift(.55f);
                var tip = c + V(j * spread, .05f, -.33f);
                ImpactLine(top, tip, V(j * .22f, -.12f), .23f, Dusk, key);
                var baseAt = c + V(j * .28f, -.13f, -.27f);
                ImpactLine(baseAt, tip, V(j * .14f, .04f), .10f, Sun, key);
            }
            ImpactLine(c - V(.35f, 0), c + V(.35f, 0), V(0, .07f), .12f, Sun, key);
        }

        void BlazeImpact(Vector3 c, float t, bool key)
        {
            // A compact pair of swept wings, not the caster's blink trail.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int j = 0; j < (_low ? 2 : 3); j++)
                {
                    float k = j * .22f;
                    var root = c + V(side * .10f, -.04f, -.10f + k * .23f);
                    var tip = c + V(side * (.57f + k + .20f * Ease(t)),
                        .02f, .53f + k * .76f);
                    ImpactLine(root, tip, V(side * .05f, -.06f, -.31f), .16f - k * .07f, Fire, key);
                }
            }
            if (!key) Splint(c, 1.57f, .32f, .09f, Fire.Body, Paper);
        }

        void SunImpact(Vector3 c, float t, bool key)
        {
            int n = _low ? 5 : 8;
            for (int j = 0; j < n; j++)
            {
                float a = j * Tau / n + .17f;
                var root = c + Ray(a, .18f);
                var tip = c + Ray(a, .62f + .27f * Ease(t), .15f);
                ImpactLine(root, tip, Ray(a + 1.57f, .12f), .13f, Sun, key);
            }
            if (!key) Glint(c, .17f, .27f, Sun.Tip);
        }

        void Reaction(InkMove move, float p)
        {
            var c = Lift(.89f);
            float t = Ease(p);
            switch (move)
            {
                case InkMove.Stagger:
                    for (int i = 0; i < 3; i++)
                    {
                        var start = V(-.69f, .49f * (i - 1), 1.39f - i * .15f);
                        var end = start + V(.84f + .77f * t, -.35f, -.27f);
                        Dash(start, end, .23f * (1 - p), Coal);
                        Dash(start, end, .12f * (1 - p), i == 1 ? Fire.Body : Sun.Tip);
                    }
                    break;
                case InkMove.Heal:
                case InkMove.Absolve:
                    var light = move == InkMove.Heal ? Jade : Sun;
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * Tau / 3 + t * 2;
                        Arc(Lift(.083f), .74f, a, 2.13f, .163f, Thin(light.Deep, .25f), light.Light, 1.37f * t, -.15f);
                        Arc(Lift(.123f), .75f, a, 2.22f, .064f, light.Light, Paper, 1.47f * t, -.17f);
                        Glint(Ray(a + 2.18f, .61f, 1.5f * t), .16f, .16f, light.Tip);
                    }
                    if (move == InkMove.Absolve) Halo(c + Lift(.64f * t), .76f, t, 8, Sun, .64f);
                    break;
                case InkMove.Fall:
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * 2.4f, r = Dice(12 + i);
                        var at = Ray(a, (.42f + r) * t, .24f + (1 - p) * r);
                        Nib(at, Ray(a + p, .13f, .17f + .31f * t), Ray(a + 1.57f, .08f), Coal, Thin(Dusk.Deep, .62f));
                    }
                    Arc(Lift(.06f), .64f, t, -4.7f, .29f * (1 - p), Coal, Thin(Dusk.Deep, .3f), drift: .47f);
                    break;
                case InkMove.Burn:
                    c.x += .46f;
                    for (int i = -1; i <= 1; i++)
                    {
                        var foot = V(.46f, i * .34f, .26f);
                        var tip = foot + V(.28f + i * .27f, .22f, t * (i == 0 ? 1.91f : 1.36f));
                        Brush(foot, c + V(.67f, i * .31f), tip - V(.61f, .16f), tip, .35f, Fire.Body, Fire.Light, p * .54f, standing: true);
                        Brush(foot, c + V(.67f, i * .31f), tip - V(.61f, .16f), tip, .12f, Fire.Tip, Paper, p * .54f, .87f, standing: true);
                    }
                    break;
                case InkMove.Disease:
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 2.094f + t;
                        float radius = .66f + .51f * t;
                        var focus = c + Ray(a, radius, .51f * t);
                        Arc(c, radius, a - 1.53f, 1.51f, .13f * (1 - p), Moss.Deep, Moss.Light, .51f * t);
                        Moth(focus, a + .93f, .305f, .29f + .28f * Wave(p), false);
                        Drop(focus + Ray(a + .37f, .213f), Ray(a, .057f), Ray(a + 1.57f, .064f), Moss.Tip);
                    }
                    break;
                case InkMove.Mark:
                    c += V(.39f, .12f, .78f);
                    Seal(c, .62f, .42f - t, .2f, Dusk.Deep, Dusk.Echo, .66f);
                    Splint(c, 1.57f, .63f, .118f, Dusk.Deep, Dusk.Light, .45f);
                    Splint(c, 0, .34f, .06f, Dusk.Echo, Dusk.Tip);
                    break;
                case InkMove.Backlash:
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 2.094f - t;
                        Arc(c, .89f, a, 1.71f, .197f, Dusk.Echo, Dusk.Light, drift: -.64f);
                    }
                    break;
                case InkMove.Bleed:
                    for (int i = 0; i < 3; i++)
                    {
                        var a = c + V(.14f + i * .23f, .57f - i * .14f, .67f - .13f * i);
                        var b = c + V(1.21f + i * .15f, -.45f - i * .19f, -.38f - p * .43f);
                        var bend = V(.27f, -.03f, -.17f);
                        Bow(a, b, bend, .209f, Coal, Fire.Deep, p * .72f);
                        Bow(a, b, bend, .121f, Fire.Echo, Fire.Body, p * .72f, .97f);
                        if (!_low)
                        {
                            Dash(b + Lift(.25f), b - Lift(.126f * t), .049f, Fire.Echo);
                            Drop(b - Lift(.22f * t), Lift(.077f), V(.052f, .043f), Fire.Deep);
                        }
                    }
                    break;
                case InkMove.Unbind:
                    for (int j = -1; j <= 1; j += 2)
                    {
                        var start = c + V(j * (.16f + t * .84f), 0);
                        Chain(start, start + V(j * .7f, .4f * j, .44f * t), V(0, -.13f), .115f, 4, p * 4, Dusk.Light);
                    }
                    Scatter(c, 0, Tau, 1.29f, .087f, 14, p, Dusk);
                    break;
            }
        }
    }
}
