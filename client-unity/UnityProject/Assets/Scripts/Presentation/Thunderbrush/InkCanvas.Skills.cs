using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Cut the owner marks in the upright face of the brush frame.</summary>
    public sealed partial class InkCanvas
    {
        // These are owner-receipt drawings, never target, damage, or world markers.
        internal static bool HasSkillReceipt(InkMove move) => move is
            InkMove.Potion or InkMove.CrownPower or InkMove.TheBargain or InkMove.TradeUp or
            InkMove.ChefsKiss or InkMove.FeedOrHuntDamage or InkMove.WarmCoat or InkMove.BreakersHelm or
            InkMove.Smite or InkMove.Cleanse or InkMove.Warhorn;

        // Called inside the existing receipt frame. The centre and clock are owned by Invoke.
        bool SkillReceipt(InkMove move, Vector3 c, float p, float side, Vector3? wrist, bool camp)
        {
            if (!HasSkillReceipt(move)) return false;
            float open = Ease(Phase(0, .34f, p));
            float lift = Ease(Phase(.38f, .93f, p));
            Set ink = move switch
            {
                InkMove.Potion => Jade,
                InkMove.CrownPower or InkMove.TheBargain or InkMove.Smite => Sun,
                InkMove.TradeUp or InkMove.Cleanse => Jade,
                InkMove.ChefsKiss or InkMove.Warhorn => Fire,
                InkMove.FeedOrHuntDamage or InkMove.BreakersHelm => Moss,
                _ => Frost
            };
            if (!_low && wrist.HasValue && p < .43f)
            {
                var from = wrist.Value;
                var bend = V(side * .22f, -.16f, -.20f);
                float start = Phase(.22f, .43f, p);
                float end = .24f + .76f * Ease(Phase(0, .18f, p));
                CutStroke(from, c, bend, .23f, ink, start, end);
            }

            switch (move)
            {
                case InkMove.Potion: SkillFlask(c, open, lift, camp); break;
                case InkMove.CrownPower: SkillCrown(c, open, lift); break;
                case InkMove.TheBargain: SkillBalance(c, open, lift); break;
                case InkMove.TradeUp: SkillExchange(c, open, lift); break;
                case InkMove.ChefsKiss: SkillSteam(c, open, lift); break;
                case InkMove.FeedOrHuntDamage: SkillFangs(c, open, lift); break;
                case InkMove.WarmCoat: SkillMantle(c, open, lift); break;
                case InkMove.BreakersHelm: SkillHelm(c, open, lift); break;
                case InkMove.Smite: SkillBolt(c, open, lift); break;
                case InkMove.Cleanse: SkillCleanse(c, open, lift); break;
                case InkMove.Warhorn: SkillHorn(c, open, lift); break;
            }
            return true;
        }

        // Quests sit in world space beside the hand. Write the symbol itself upright
        // in the lens so the 0.626 height projection cannot flatten a crossbar.
        Vector3 Stamp(float x, float height = 0) => _spatial ? V(x, 0, height) : V(x, height / .78f);

        void CutStroke(Vector3 a, Vector3 b, Vector3 bend, float width, Set col, float start = 0, float end = 1)
        {
            var third = (b - a) / 3;
            var first = a + third + bend;
            var second = b - third + bend;
            Brush(a, first, second, b, width * 1.26f, Coal, col.Deep, start, end, .84f, steps: 10, standing: _spatial);
            Brush(a, first, second, b, width * .84f, col.Body, col.Light, start, end, .65f, steps: 10, standing: _spatial);
            if (_low) return;
            float lo = Mathf.Lerp(start, end, .12f), hi = Mathf.Lerp(start, end, .82f);
            Brush(a, first, second, b, width * .23f, col.Light, col.Tip, lo, hi, .78f, steps: 8, standing: _spatial);
        }

        void SkillFlask(Vector3 c, float open, float lift, bool camp)
        {
            float w = (camp ? .34f : .255f) * (.77f + .23f * open);
            var foot = c + Stamp(0, -.39f);
            var neck = c + Stamp(.03f, .21f);
            var lip = neck + Stamp(.02f, .17f + .10f * open);
            if (camp)
                for (int j = -1; j <= 1; j += 2)
                    CutStroke(neck + Stamp(j * .04f, .03f), foot + Stamp(j * .2f, .07f),
                        Stamp(j * .47f, .05f), .145f, Sun);
            for (int j = -1; j <= 1; j += 2)
            {
                var rim = c + Stamp(j * w, .02f);
                var toe = foot + Stamp(j * w * .69f, .035f);
                Panel(foot, toe, rim, neck, Jade.Deep, j < 0 ? Jade.Body : Jade.Light);
                CutStroke(neck, toe, Stamp(j * w * 1.02f, .09f), .12f, Jade);
            }
            CutStroke(foot - Stamp(w, .01f), foot + Stamp(w, .03f), Stamp(0, -.04f), .13f, Jade);
            CutStroke(neck - Stamp(0, .08f), lip + Stamp(0, .05f), Stamp(-.03f), .26f, Jade);
            CutStroke(lip - Stamp(.24f), lip + Stamp(.23f, .04f), Stamp(0, -.03f), .145f, Sun);
            Nib(c + Stamp(0, -.10f), Stamp(.02f, .17f), Stamp(.115f), Sun.Light, Paper);
            if (!_low) Glint(c + Stamp(-w, .08f + .06f * lift), .2f, .14f * open, Paper);
        }

        void SkillCrown(Vector3 c, float open, float lift)
        {
            var cap = c + Stamp(0, .23f + open * .23f);
            var root = c - Stamp(0, .23f);
            for (int j = -1; j <= 1; j += 2)
            {
                var side = c + Stamp(.49f * j, .23f);
                var baseAt = root + Stamp(.32f * j);
                var gap = c + Stamp(.20f * j, -.02f);
                Face(baseAt, side, root, Sun.Body);
                Panel(root, baseAt, gap, cap, Sun.Light, j < 0 ? Sun.Tip : Ink(0xff9525));
                CutStroke(side, baseAt - Stamp(0, .1f), Stamp(-j * .05f), .145f, Sun);
                Nib(side, Stamp(j * .035f, .083f), Stamp(.068f), Sun.Body, Sun.Tip);
            }
            CutStroke(root - Stamp(.50f, .04f), root + Stamp(.46f, -.08f), Stamp(0, .06f), .18f, Sun);
            Nib(root + Stamp(0, .15f), Stamp(.025f, .17f), Stamp(.12f), Jade.Deep, Jade.Light);
            if (!_low) Glint(cap, .20f, .14f * open, Paper);
        }

        void SkillBalance(Vector3 c, float open, float lift)
        {
            var pivot = c + Stamp(0, .28f * open);
            CutStroke(c - Stamp(.03f, .48f), pivot + Stamp(0, .16f), Stamp(-.046f), .19f, Sun);
            CutStroke(pivot - Stamp(.57f, .10f * lift), pivot + Stamp(.56f, .10f * lift), Stamp(.04f, .07f), .15f, Sun);
            for (int j = -1; j <= 1; j += 2)
            {
                var peg = pivot + Stamp(j * .38f, j * .10f * lift);
                var pan = peg - Stamp(0, .37f);
                var hue = j < 0 ? Dusk : Jade;
                Dash(peg, pan - Stamp(.14f), .067f, Sun.Tip);
                Dash(peg, pan + Stamp(.14f), .067f, Sun.Light);
                Face(pan - Stamp(.20f), pan + Stamp(.20f), pan - Stamp(0, .25f), hue.Body);
                CutStroke(pan - Stamp(.23f), pan + Stamp(.23f), Stamp(0, -.09f), .14f, hue);
            }
            Glint(pivot, .2f, .18f * open, Sun.Tip);
        }

        void SkillExchange(Vector3 c, float open, float lift)
        {
            for (int j = -1; j <= 1; j += 2)
            {
                var a = c + Stamp(-j * .49f, .10f * j);
                var b = c + Stamp(j * (.19f + .08f * open), j * (.22f + .04f * lift));
                var tip = b + Stamp(j * .32f, .018f * j);
                var col = j < 0 ? Sun : Jade;
                CutStroke(a, b + Stamp(j * .10f), Stamp(0, j * .08f), .233f, col);
                Face(tip, b + Stamp(-j * .04f, .25f), b - Stamp(j * .04f, .23f), Coal);
                Face(tip - Stamp(.06f * j), b + Stamp(0, .20f), b - Stamp(0, .175f), col.Light);
                Face(tip - Stamp(.06f * j), b, b + Stamp(0, .19f), col.Tip);
            }
        }

        void SkillSteam(Vector3 c, float open, float lift)
        {
            var rim = c - Stamp(0, .055f);
            var foot = c - Stamp(0, .375f);
            Panel(foot - Stamp(.17f), foot + Stamp(.14f), rim + Stamp(.41f), rim - Stamp(.4f), Fire.Deep, Fire.Body);
            CutStroke(foot - Stamp(.24f), foot + Stamp(.24f), Stamp(0, .014f), .105f, Fire);
            for (int j = -1; j <= 1; j++)
            {
                var a = rim + Stamp(j * .235f);
                var b = a + Stamp(.096f * open, (j == 0 ? .63f : .44f) * (.86f + .14f * lift));
                CutStroke(a, b, Stamp(-.11f, .04f), .145f, j == 0 ? Sun : Fire);
            }
            CutStroke(rim - Stamp(.51f), rim + Stamp(.5f), Stamp(0, -.08f), .16f, Sun);
        }

        void SkillFangs(Vector3 c, float open, float lift)
        {
            for (int j = -1; j <= 1; j += 2)
            {
                var a = c + Stamp(j * .38f, .32f);
                var b = c + Stamp(j * (.10f + .09f * lift), -.44f * open);
                Face(a - Stamp(j * .23f), a + Stamp(j * .07f), b, Moss.Light);
                CutStroke(a, b - Stamp(j * .04f, .04f), Stamp(j * .16f), .245f, Moss);
                Face(b, b + Stamp(j * .14f, .28f), b + Stamp(-j * .045f, .23f), Paper);
            }
            Nib(c + Stamp(0, .14f), Stamp(.02f, .31f), Stamp(.127f), Moss.Body, Moss.Tip);
        }

        void SkillMantle(Vector3 c, float open, float lift)
        {
            for (int j = -1; j <= 1; j += 2)
            {
                var top = c + Stamp(j * .12f, .30f);
                var hem = c + Stamp(j * (.40f + .13f * open), -.32f);
                var inner = c + Stamp(j * .07f, -.40f);
                Face(top, hem, inner, Frost.Body);
                CutStroke(top, hem, Stamp(j * .13f), .23f, Frost);
                CutStroke(top, inner, Stamp(-j * .04f), .165f, Jade);
                CutStroke(top - Stamp(j * .19f, .10f), top + Stamp(j * .21f, .05f), Stamp(0, .093f), .145f, Frost);
            }
            Nib(c + Stamp(0, .21f), Stamp(0, .16f), Stamp(.12f), Sun.Body, Sun.Tip);
        }

        void SkillHelm(Vector3 c, float open, float lift)
        {
            var crest = c + Stamp(0, .37f * open);
            var chin = c - Stamp(.01f, .34f);
            for (int j = -1; j <= 1; j += 2)
            {
                var cheek = c + Stamp(j * .33f, -.32f);
                var brow = c + Stamp(j * .32f, .14f);
                Panel(crest, brow, cheek, chin, j < 0 ? Frost.Light : Steel.Light, Steel.Deep);
                CutStroke(crest, cheek, Stamp(j * .18f), .145f, Steel);
                var horn = brow + Stamp(j * .21f, .22f + .10f * lift);
                CutStroke(brow - Stamp(j * .095f), horn, Stamp(j * .10f), .178f, Sun);
            }
            Dash(c - Stamp(.34f), c + Stamp(.34f, .03f), .155f, Coal);
            Nib(c + Stamp(0, -.05f), Stamp(.018f, -.31f), Stamp(.087f), Sun.Body, Sun.Tip);
        }

        void SkillBolt(Vector3 c, float open, float lift)
        {
            // Opposing corners read as a bolt at game size. The dark backing
            // separates the two tips from the gold of a Last Stand landing.
            var top = c + Stamp(.22f, .32f + .22f * open);
            var tip = c + Stamp(-.22f, -.54f);
            Face(top + Stamp(.12f, .14f), c + Stamp(-.50f, -.16f), c + Stamp(.14f, -.16f), Coal);
            Face(tip - Stamp(.12f, .14f), c + Stamp(.50f, .16f), c + Stamp(-.14f, .16f), Coal);
            Face(top, c + Stamp(-.34f, -.088f), c + Stamp(.055f, -.088f), Paper);
            Face(tip, c + Stamp(.34f, .088f), c + Stamp(-.055f, .088f), Sun.Light);
            Nib(c, Stamp(.118f, .30f), Stamp(.06f, -.03f), White, Paper);
            if (!_low) Glint(top, .2f, .158f * open, Paper);
        }

        void SkillCleanse(Vector3 c, float open, float lift)
        {
            for (int j = -1; j <= 1; j += 2)
            {
                var a = c - Stamp(0, .35f);
                var b = c + Stamp(j * (.40f + .07f * lift), .31f * open);
                Face(a, b, c + Stamp(0, .025f), Jade.Body);
                CutStroke(a, b, Stamp(j * .15f, -.075f), .24f, Jade);
            }
            Nib(c + Stamp(0, .08f), Stamp(.04f, .40f), Stamp(.171f), Jade.Light, Jade.Tip);
            Glint(c + Stamp(0, .45f), .08f, open * .16f, Paper);
        }

        void SkillHorn(Vector3 c, float open, float lift)
        {
            var mouth = c + Stamp(.30f, .12f);
            var tail = c - Stamp(.49f, .24f);
            CutStroke(tail, mouth, Stamp(0, -.31f), .28f, Fire);
            var upper = mouth + Stamp(-.105f, .29f * open);
            var lower = mouth + Stamp(.106f, -.24f * open);
            Face(tail, upper, lower, Fire.Body);
            Face(tail, upper, mouth, Fire.Light);
            CutStroke(lower - Stamp(0, .09f), upper + Stamp(0, .07f), Stamp(.08f), .20f, Sun);
            CutStroke(tail + Stamp(.07f, -.11f), tail - Stamp(.06f, -.13f), Stamp(.01f), .118f, Sun);
            if (!_low) CutStroke(upper + Stamp(.16f, -.13f), upper + Stamp(.39f, .111f * lift),
                Stamp(.04f, .02f), .09f, Sun);
        }
    }
}
