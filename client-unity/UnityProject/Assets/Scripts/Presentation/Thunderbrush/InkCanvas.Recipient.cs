using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Paint a delivered receipt at the moving body without shifting its row on the ground.</summary>
    public sealed partial class InkCanvas
    {
        internal static bool RecipientMove(InkMove move, byte kind)
        {
            if (kind != 0) return SupportsSignatureImpact(kind) && move == MoveBook.Signature(kind);
            return move >= InkMove.Hit && move <= InkMove.Heal;
        }

        internal bool Recipient(InkMove move, byte kind, Vector3 feet, Vector3 centre,
            float turn, float phase, float scale, int palette, uint seed)
        {
            if (_spatial || !RecipientMove(move, kind) || !(phase >= 0 && phase < 1) ||
                !Finite(centre.sqrMagnitude) || !Finite(feet.sqrMagnitude) || !Finite(turn) ||
                !(scale > 0 && scale < 100)) return false;
            bool named = kind != 0;
            float p = _reduced ? (named ? .42f : .36f) : phase;
            if (!Frame(feet, named ? 0f : turn, scale, seed, _reduced ? .78f : Fade(p))) return true;
            // BackRow belongs to feet. Only the new vertices follow the posed body.
            // Crowding may shorten the strokes but must never move their centre.
            _origin = centre;
            if (named) SignatureAt(kind, p, Vector3.zero);
            else if (move == InkMove.Heal) NewLeaves(p);
            else if (move == InkMove.Block) DeflectAt(p, Faction(palette), 0);
            else if (move == InkMove.Stagger) Splinters(p);
            else if (move == InkMove.Critical && !_reduced) FinishingImpact(p, palette);
            else ContactAt(move, p, Faction(palette), Vector3.zero);
            return true;
        }

        // Two unequal jade leaves open away from a fine upright shoot. Keep the
        // centre clear at the end so the number and the garment remain readable.
        void NewLeaves(float p)
        {
            float t = Ease(p);
            var bud = Lift(-.47f + .43f * t);
            float w = 1f - .58f * p;
            for (int i = -1; i <= 1; i += 2)
            {
                float reach = (i < 0 ? .95f : .78f) * (.35f + .65f * t);
                var tip = bud + V(i * reach, .02f, (i < 0 ? .74f : 1.04f) * t);
                var curve = V(i * .26f, -.04f, -.35f);
                Bow(bud, tip, curve, .23f * w, Jade.Deep, Jade.Body, p * .29f, .91f);
                Bow(bud + Lift(.035f), tip, curve, .135f * w, Jade.Body, Jade.Light, p * .31f, .84f);
                Bow(bud + Lift(.049f), tip, curve, .048f * w, Jade.Tip, Paper, p * .41f, .78f);
                if (!_reduced && !_low && p > .16f)
                    Dash(tip + Lift(.08f), tip + V(i * .1f, 0, .27f), .052f * w, Jade.Tip);
            }
            var peak = bud + V(-.04f, 0, .6f + .61f * t);
            Bow(bud, peak, V(-.13f, 0), .13f * w, Jade.Body, Jade.Light);
            Bow(bud, peak, V(-.13f, 0), .048f * w, Jade.Light, Jade.Tip);
            Glint(peak, .13f, .18f * w, Sun.Tip);
        }

        void Splinters(float p)
        {
            float t = Ease(p);
            for (int i = -1; i <= 1; i++)
            {
                var a = V(-.62f, i * .38f, .14f - .13f * i);
                var b = a + V(.86f + .67f * t, -.36f, -.27f);
                var bend = V(.06f, .09f * i, -.13f);
                Bow(a, b, bend, .19f * (1 - p), Coal, Steel.Deep, p * .59f);
                Bow(a, b, bend, .084f * (1 - p), i == 0 ? Fire.Body : Sun.Body, Sun.Tip, p * .54f, .84f);
            }
        }
    }
}
