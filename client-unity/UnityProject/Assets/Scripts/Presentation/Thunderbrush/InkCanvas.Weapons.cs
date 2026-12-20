using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Brush pressure follows the displayed weapon. Damage and the optional hit guide have separate owners.</summary>
    public sealed partial class InkCanvas
    {
        static readonly Set Garnet = new Set(0x350d32, 0xad1343, 0xfa3755, 0xffc9a6, 0xda78ff);
        static readonly Set Crimson = new Set(0x53122a, 0xb10934, 0xff3851, 0xfff6c7, 0xffba46);
        static readonly Set Acid = new Set(0x18272f, 0x247340, 0xa1f02d, 0xfaff85, 0x31ffe1);

        static Set WashOf(string body, int fallback) => body switch
        {
            "Eldra" or "EmberImp" or "CinderHound" or "MagmaBrute" or "FlameCaller" or "Wyrmling" or "AshDrake" => Fire,
            "Varr" or "Inquisitor" or "Pardoner" => Dusk,
            "Gaoler" or "ChainWarden" or "Bailiff" or "Executioner" => Garnet,
            "Moss" or "RotMonk" or "MiasmaWitch" or "PoxBehemoth" => Moss,
            "Bloatfly" or "PlagueRat" or "RatOgre" => Acid,
            "Torven" or "FrostWisp" or "IceGolem" or "RimeStalker" or "FrostbowSentry" or
                "GlacialWarden" or "AvalancheTroll" => Frost,
            "Solvi" or "Acolyte" or "Zealot" or "Archon" or "Penitent" or "SeraphShard" => Sun,
            "BloodSaint" => Crimson,
            _ => Faction(fallback)
        };

        internal void Wield(in PaintedPose pose, Vector3 at, float angle, int palette, uint seed, bool crowd)
        {
            float p = pose.Phase;
            if (!(p >= 0 && p < 1) || pose.Trace == null || (pose.Preparing && _reduced)) return;
            float alpha = pose.Preparing ? .35f + .55f * Ease(p) : _reduced ? .78f : Fade(p, .5f);
            if (!Frame(at, angle, 1, seed, crowd ? alpha * .77f : alpha)) return;
            var col = WashOf(pose.Trace.Body, palette);
            float weight = (pose.Third ? 1.25f : pose.Index == 1 ? .96f : 1f) * (crowd ? .77f : 1);
            if (pose.Preparing)
            {
                SocketCharge(pose, col, weight, p);
                if (!crowd && !_low && pose.Weapon == InkMove.Wand && pose.OtherPalm.HasValue)
                    WandGather(pose, col, weight, p);
                return;
            }
            int first = _n;
            float age = _reduced ? .38f : p;
            if (!Creature(pose, col, weight, age)) Champion(pose, col, weight, age);
            if (!_reduced)
            {
                if (pose.Weapon == InkMove.Bow || pose.Weapon == InkMove.Wand) Discharge(pose, col, weight, age);
                else if (_spatial || pose.Trace.Body != "Varr" || pose.Weapon != InkMove.Sword ||
                         !WeaponShapes.TryGet((byte)(pose.Weapon - InkMove.Sword), out _))
                    ReleaseHeel(pose, col, weight, age);
            }
            // Player melee lands without a preparatory cue. Keep the accent at
            // the visible socket on release, then clip it with the rest of the hit.
            if (!_reduced && !_low && !crowd && age < .31f &&
                pose.Weapon != InkMove.Bow && pose.Weapon != InkMove.Wand)
                ChampionLoad(pose, col, weight * .91f, .48f + age * 1.66f);
            if (!_low && pose.Third)
                Glint(pose.Tip, -.63f, .39f * weight * Fade(age, .15f), col.Tip);

            // Limit the projected release to the same observed sector as the melee guide.
            // Projectile launches have no sector. With no Welcome row we paint only local art.
            byte tool = (byte)(pose.Weapon - InkMove.Sword);
            if (!_spatial && WeaponShapes.TryGet(tool, out var shape))
            {
                LimitToGuide(first, pose.Chest, shape, pose.Tip);
                if (!_reduced && p < .36f && _n > first)
                    FinishStroke(first, pose, shape, col, weight, p);
            }
        }

        // A short outward accent keeps the release legible at angles where the moving
        // weapon points into the lens. Its ends break up before the end of the stroke.
        void ReleaseHeel(in PaintedPose pose, Set col, float w, float p)
        {
            var tip = pose.Tip;
            float lag = Ease(Phase(.07f, .97f, p));
            float stride = .63f * w;
            var nose = tip + V(stride * (1 + .38f * lag), 0, -.09f);
            float spread = (pose.Index == 1 ? -1 : 1) * .21f;
            float strength = w * (1 - .79f * lag);
            Bow(tip - V(.11f, 0), nose, V(.05f, spread * .47f), strength * .138f,
                col.Light, col.Tip, .89f * lag, 1, .83f);
            if (_low) return;
            for (int k = 0; k < (pose.Third ? 7 : 4); k++)
            {
                float handed = k % 2 == 0 ? -1 : 1;
                float offset = (.16f + .38f * Dice(k + 38)) * handed;
                var point = tip + V(stride * (.36f + .57f * Dice(k + 49) + .36f * lag),
                    offset * (.44f + .73f * lag), .24f * (Dice(k + 53) - .5f));
                var ray = V(.059f + Dice(k + 112) * .072f, offset * .19f, .01f) * strength;
                Nib(point, ray, Across(ray) * (.044f * strength), k < 2 ? col.Body : col.Echo, col.Tip);
            }
        }

        void LimitToGuide(int first, float chest, WeaponShape shape, Vector3 tip)
        {
            float reach = shape.Reach * ArenaView.Scale;
            float s = _dx.y / ArenaView.GroundSquash, c = _dx.x;
            float cos = Mathf.Cos(shape.HalfArc), sin = Mathf.Sin(shape.HalfArc);
            float r2 = reach * reach;
            // The same lifted blade can project behind the old foot-centred wedge when facing
            // the camera. Slide a brush whose tip falls outside as a unit before trimming stray
            // fibres. Projecting every fibre to the border alone turns the stroke into a line.
            float up = tip.z * _dz.y / ArenaView.GroundSquash - chest;
            float head = tip.x + up * s, lateral = tip.y + up * c;
            float margin = Mathf.Min(.225f, .12f * reach);
            float spill = Mathf.Abs(lateral) * cos - head * sin;
            float push = 0, lean = 0;
            if (cos >= -.00001f && spill > -margin && sin > .00001f)
            {
                float shift = Mathf.Max(0, spill + margin);
                float side = Mathf.Max(0, Mathf.Abs(lateral) - shift * cos);
                push = Mathf.Max(shift * sin, Mathf.Min(reach * .4f, margin / sin) - head);
                lean = Mathf.Sign(lateral) * side - lateral;
            }
            float ramp = Mathf.Clamp01(spill / Mathf.Max(.0001f, spill + margin));
            for (int i = first; i < _n; i++)
            {
                Vector3 q = _position[i] - _origin;
                float y = q.y / ArenaView.GroundSquash - chest;
                float ahead = q.x * c + y * s, side = y * c - q.x * s;
                if (push != 0 || lean != 0)
                {
                    // Pin the leading bristle to the closest allowed point on the actual blade.
                    // Leave enough room for pressure behind it even at the foot-centred origin.
                    float a = ahead - head, b = side - lateral;
                    float width = Mathf.Clamp01((a * a + b * b) * 4.8f);
                    float pull = ramp + (1 - ramp) * width;
                    ahead += push * pull;
                    side += lean * pull;
                }
                float length2 = ahead * ahead + side * side;
                // An orthogonal projection keeps the near part of a stroke near the grip.
                if (Mathf.Abs(side) * cos > ahead * sin)
                {
                    float radius = Mathf.Max(0, Mathf.Min(reach, ahead * cos + Mathf.Abs(side) * sin));
                    ahead = radius * cos;
                    side = Mathf.Sign(side) * radius * sin;
                }
                else if (length2 > r2)
                {
                    float fraction = reach / Mathf.Sqrt(length2);
                    ahead *= fraction;
                    side *= fraction;
                }
                else if (push == 0 && lean == 0) continue;
                _position[i] = _origin + _dx * ahead + _dy * side + Vector3.up * (chest * ArenaView.GroundSquash);
            }
        }

        void SocketCharge(in PaintedPose pose, Set col, float w, float p)
        {
            if (ChampionLoad(pose, col, w, p)) return;
            var point = pose.Tip;
            float spread = .18f + (1 - p) * .42f;
            float side = pose.Index == 1 ? -1 : 1;
            float a = side * (.24f + p * 1.27f);
            float ink = w * (.43f + .57f * p);
            string body = pose.Trace.Body;
            if (pose.Weapon == InkMove.Bow)
            {
                Bow(point + V(-spread, .43f, .35f), point, V(.16f, .06f), ink * .075f, col.Body, col.Tip);
                Bow(point + V(-spread, -.43f, -.35f), point, V(.16f, -.06f), ink * .075f, col.Body, col.Tip);
            }
            else if (body == "GlacialWarden" || body == "Torven" && pose.Weapon == InkMove.Wand)
            {
                float t = Ease(Phase(.42f, .95f, p));
                if (t > 0) SplitIce(point, col, t * w);
            }
            else if (body == "Executioner")
            {
                // One still silhouette before the drop.
                if (p < .66f) return;
                Glint(point, .62f, .32f * Phase(.66f, 1, p), col.Echo);
            }
            else if (body == "AshDrake" || body == "BloodSaint")
            {
                float radius = (.09f + .21f * p * p) * w;
                Arc(point, radius, a, 5.52f, .12f * w, col.Deep, col.Body, tilt: .44f);
                Arc(point, radius * .8f, a + 2, 4.9f, .12f * w, col.Light, col.Tip, tilt: .44f);
            }
            else
            {
                Arc(point, spread, a, side * 3.2f, ink * .103f, Thin(col.Deep, .3f), col.Light, .12f, -.16f);
                if (!_low)
                    Arc(point, spread * .8f, a + 3, side * 2.55f, ink * .051f, col.Body, col.Tip, -.14f, -.1f);
            }
            if (p > .54f) Glint(point, a, ink * .26f * Ease(Phase(.54f, 1, p)), col.Tip);
        }
    }
}
