using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Cast, arrival and release drawings. The old persistent zone, warning and timer geometry stays independent.</summary>
    public sealed partial class WishFxPresenter
    {
        void DrawCues(double now, float t, bool reduced)
        {
            for (int i = _cueCount - 1; i >= 0; i--)
            {
                var c = _cues[i];
                double age = now - c.Start;
                if (age >= c.Dur) { ExpireCue(i); continue; }
                if (age < 0) continue;
                float p = (float)(age / c.Dur);
                bool first = !c.Fired;
                _cues[i].Fired = true;
                switch (c.Type)
                {
                    case CueType.Windup:
                        if (!_actors.IsLiving(c.Caster)) { ExpireCue(i); continue; }
                        DrawWindup(c, p, reduced);
                        break;
                    case CueType.Landing: DrawLanding(c, p, t, reduced, first && age < 85); break;
                    default:
                        if (c.Target != 0 && !_actors.IsLiving(c.Target)) { RemoveCue(i); continue; }
                        var end = c.Type == CueType.Shatter ? InkMove.Shatter : c.Type == CueType.Radiant ? InkMove.Absolve : InkMove.Unbind;
                        _ink.Paint(end, c.Pos, 0, p, 1, -1, c.Seed);
                        break;
                }
                if (!reduced && LightsOn) CueLight(c, p, first && age < 85);
            }
        }

        void DrawWindup(in Cue c, float p, bool reduced)
        {
            if (!Pos(c.Caster, out var caster)) return;
            var move = MoveBook.Wish(c.Ability, FrostWish == FrostWishKind.Wall);
            int faction = WishFxModel.FactionIndex((AbilityId)c.Ability);
            var col = Fac(faction);
            var goal = Vector3.zero;
            bool hasGoal = c.Target != 0 && Pos(c.Target, out goal);
            if (!hasGoal && c.HasAnchor) { goal = W(c.X, c.Y); hasGoal = true; }
            var delta = hasGoal ? goal - caster : Vector3.right;
            float facing = Mathf.Atan2(delta.y / G, delta.x);
            if (move != InkMove.None && _actors.HasSculpture(c.Caster) &&
                _actors.TrySoundContext(c.Caster, out _, out _, out var kind, out _) && kind == ActorKind.Player)
                _ink.GatherWish(move, caster, facing, p, .94f, c.Seed, hasGoal);
            else
                _ink.Gather(move, caster, facing, p, .94f, faction, c.Seed);

            // Keep the two-tone warning, cast anchor and caster/target distinction independently of the stroke budget.
            float draw = reduced ? 1f : WishFxModel.EaseOut(p);
            float alpha = reduced ? .67f : .33f + p * .42f;
            SafeRing(WishFxArt.Band, caster, Mathf.Lerp(1.67f, .58f, draw), A(col, alpha), RingOrder);
            Ring(WishFxArt.Hairline, caster, .58f, A(Color.white, alpha), RingOrder + 1);
            if (!hasGoal || (move != InkMove.Freeze && move != InkMove.Trial)) return;

            float reach = reduced ? 1f : WishFxModel.EaseOut(Mathf.Min(1, p * 1.65f));
            var upper = Vector3.up * .64f;
            if (move == InkMove.Freeze)
            {
                var head = Vector3.Lerp(caster, goal, reach) + upper;
                Line(WishFxArt.Beam, caster + upper, head, .27f, A(Deep(col, 1), .68f), RingOrder + 2);
                Line(WishFxArt.Beam, caster + upper, head, .12f, A(Mix(col, Color.white, .57f), .92f), RingOrder + 3);
                _pen.Draw(WishFxArt.Cross, head, Vector2.one * .42f, 0, Color.white, RingOrder + 4);
            }
            else
            {
                int links = Mathf.Clamp(Mathf.CeilToInt(delta.magnitude / .42f), 2, 16);
                float turn = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                for (int j = 0; j < links; j++)
                {
                    float u = (j + .5f) / links;
                    if (u > reach) break;
                    _pen.Draw(WishFxArt.Chain, Vector3.Lerp(caster, goal, u) + upper,
                        new Vector2(.44f, (j & 1) == 0 ? .22f : .14f), turn, A(Mix(col, Color.white, .44f), .89f), RingOrder + 3);
                }
            }
            SafeRing(WishFxArt.Band, goal, Mathf.Lerp(1.41f, .71f, draw), A(col, alpha), RingOrder + 1);
        }

        void DrawLanding(in Cue c, float p, float t, bool reduced, bool fresh)
        {
            var move = MoveBook.Wish(c.Ability, FrostWish == FrostWishKind.Wall);
            int faction = WishFxModel.FactionIndex((AbilityId)c.Ability);
            Vector3 anchor = W(c.X, c.Y);
            float turn = 0;
            if (move == InkMove.Blaze)
            {
                var to = W(c.X2, c.Y2);
                var delta = to - anchor;
                turn = Mathf.Atan2(delta.y / G, delta.x);
                float life = reduced ? .44f : Mathf.Clamp01(1 - p * 1.8f);
                DrawInkTrail(anchor, to, .71f * life, life, GroundOrder + 4, t, reduced, c.Seed);
                _pen.Draw(WishFxArt.FireWash, to, new Vector2(1.17f, .56f), turn * Mathf.Rad2Deg,
                    A(new Color(1, .33f, .04f), life), GroundOrder + 7);
                _ink.Blink(anchor, to, p, c.Seed);
                if (fresh && !reduced && Quality.Particles > 0)
                {
                    var back = -delta.normalized;
                    var side = new Vector3(back.y, -back.x);
                    for (int j = 0; j < WishFxModel.Budget(5, Quality.Particles, false, 7); j++)
                    {
                        float h = WishFxModel.Hash01(c.Seed + (uint)j);
                        var velocity = back * (1.47f + h) + side * ((j % 2 == 0 ? 1 : -1) * (.68f + h));
                        _particles.Rise(to + Vector3.up * .61f, velocity, .088f + .035f * h, .23f + .13f * h,
                            new Color(1, .39f + h * .5f, .11f, .94f));
                    }
                }
                anchor = to;
            }
            else if (move == InkMove.Freeze)
            {
                float phase = reduced ? .41f : p;
                SafeRing(WishFxArt.Band, anchor, .42f + WishFxModel.EaseOut(phase), A(Fac(3), .55f * (1 - phase)), RingOrder);
                _pen.Draw(WishFxArt.Soft, anchor, new Vector2(2, 1.4f), 0, A(Fac(3), .43f * (1 - phase)), GroundOrder);
            }
            // Only the delivered tiles can locate a wall. Its rise is drawn by DrawAreas.
            if (move != InkMove.IceWall)
                _ink.Paint(move, anchor, turn, p, reduced ? .72f : .94f, faction, c.Seed);
        }
    }
}
