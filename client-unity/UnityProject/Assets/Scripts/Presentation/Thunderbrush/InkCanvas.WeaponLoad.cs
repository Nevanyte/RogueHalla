using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Small strokes at the current grip for a held draw or a confirmed release.</summary>
    public sealed partial class InkCanvas
    {
        bool ChampionLoad(in PaintedPose pose, Set col, float w, float p)
        {
            if (_spatial || _reduced || !(p >= 0 && p < 1)) return false;
            string who = pose.Trace.Body;
            if (who != "Eldra" && who != "Varr" && who != "Moss" && who != "Torven" && who != "Solvi")
                return false;
            if (pose.Weapon == InkMove.Wand) return false;
            float side = pose.Index == 1 ? -1 : 1;
            float size = Mathf.Min(1.18f, w) * (.72f + .28f * Ease(p));
            Vector3 center = pose.Tip;
            switch (pose.Weapon)
            {
                case InkMove.Sword:
                    LoadStroke(center, side, size, V(-.47f, -.17f, -.06f), V(-.3f, -.13f, .03f),
                        V(-.13f, .08f, .1f), V(.09f, .03f, .05f), .115f, col, p);
                    LoadStroke(center, side, size, V(-.37f, -.22f, -.03f), V(-.24f, -.2f, .02f),
                        V(-.14f, -.09f, .06f), V(-.01f, -.04f, .06f), .044f, col, p);
                    break;
                case InkMove.Axe:
                    LoadStroke(center, side, size, V(-.46f, -.18f, -.04f), V(-.35f, -.18f, .07f),
                        V(-.19f, -.04f, .2f), V(.05f, .04f, .06f), .2f, col, p);
                    LoadStroke(center, side, size, V(-.39f, .08f, -.02f), V(-.26f, .12f, .04f),
                        V(-.13f, .14f, .13f), V(.02f, .06f, .07f), .105f, col, p);
                    LoadStroke(center, side, size, V(-.36f, -.24f, -.05f), V(-.3f, -.21f, .03f),
                        V(-.23f, -.17f, .08f), V(-.18f, -.1f, .11f), .05f, col, p);
                    break;
                case InkMove.Shield:
                    LoadStroke(center, side, size, V(-.22f, -.37f, 0), V(-.11f, -.29f, .07f),
                        V(.05f, -.14f, .1f), V(.08f, 0, .06f), .12f, col, p);
                    LoadStroke(center, side, size, V(-.25f, .33f, 0), V(-.13f, .27f, .06f),
                        V(.05f, .15f, .1f), V(.08f, .02f, .06f), .12f, col, p);
                    LoadStroke(center, side, size, V(-.29f, -.26f, -.03f), V(-.21f, -.12f, .04f),
                        V(-.21f, .15f, .04f), V(-.31f, .25f, -.02f), .055f, col, p);
                    break;
                case InkMove.Fists:
                    LoadStroke(center, side, size, V(-.32f, -.13f, -.03f), V(-.23f, -.11f, .05f),
                        V(-.13f, -.08f, .09f), V(.04f, -.04f, .07f), .15f, col, p);
                    LoadStroke(center, side, size, V(-.25f, .06f, -.02f), V(-.17f, .11f, .05f),
                        V(-.08f, .14f, .1f), V(.06f, .09f, .06f), .12f, col, p);
                    LoadStroke(center, side, size, V(-.39f, -.07f, -.03f), V(-.36f, .01f, 0),
                        V(-.31f, .07f, .04f), V(-.28f, .08f, .04f), .045f, col, p);
                    break;
                case InkMove.Bow:
                    LoadStroke(center, side, size, V(-.33f, -.32f, -.03f), V(-.18f, -.3f, .05f),
                        V(-.02f, -.15f, .1f), V(.07f, -.02f, .04f), .087f, col, p);
                    LoadStroke(center, side, size, V(-.36f, .3f, -.02f), V(-.19f, .27f, .05f),
                        V(-.02f, .13f, .1f), V(.07f, .01f, .04f), .087f, col, p);
                    LoadStroke(center, side, size, V(-.31f, -.17f, -.02f), V(-.25f, -.08f, .03f),
                        V(-.25f, .08f, .03f), V(-.34f, .18f, -.02f), .035f, col, p);
                    break;
                default: return false;
            }
            if (!_low)
            {
                center += V(-.19f, 0, .055f) * size;
                switch (who)
                {
                    case "Eldra":
                        LoadStroke(center, side, size, V(-.14f, -.06f, 0), V(-.13f, .02f, .03f),
                            V(-.02f, .06f, .09f), V(-.01f, .17f, .1f), .09f, col, p);
                        LoadStroke(center, side, size, V(-.04f, -.05f, .01f), V(.02f, 0, .06f),
                            V(.06f, .05f, .09f), V(.06f, .11f, .1f), .058f, col, p);
                        break;
                    case "Varr":
                        LoadStroke(center, side, size, V(-.1f, .12f, .02f), V(-.09f, .04f, .04f),
                            V(-.09f, -.03f, .05f), V(-.06f, -.13f, .02f), .075f, col, p);
                        LoadStroke(center, side, size, V(-.15f, -.07f, .02f), V(-.08f, -.11f, .05f),
                            V(0, -.1f, .05f), V(.06f, -.06f, .02f), .058f, col, p);
                        LoadStroke(center, side, size, V(.02f, .12f, .02f), V(.02f, .06f, .04f),
                            V(.03f, 0, .04f), V(.05f, -.07f, .02f), .045f, col, p);
                        break;
                    case "Moss":
                        LoadStroke(center, side, size, V(-.15f, -.02f, 0), V(-.06f, .04f, .05f),
                            V(-.06f, .13f, .08f), V(-.12f, .15f, .07f), .085f, col, p);
                        LoadStroke(center, side, size, V(-.1f, -.03f, 0), V(-.02f, -.11f, .03f),
                            V(.05f, -.09f, .07f), V(.08f, -.01f, .08f), .07f, col, p);
                        break;
                    case "Torven":
                        LoadStroke(center, side, size, V(-.15f, -.1f, 0), V(-.12f, -.02f, .04f),
                            V(-.07f, .01f, .06f), V(-.03f, .12f, .08f), .082f, col, p);
                        LoadStroke(center, side, size, V(-.03f, -.09f, 0), V(-.01f, -.03f, .05f),
                            V(.02f, .02f, .06f), V(.08f, .05f, .08f), .065f, col, p);
                        break;
                    case "Solvi":
                        LoadStroke(center, side, size, V(-.15f, -.01f, 0), V(-.12f, .13f, .05f),
                            V(.01f, .16f, .08f), V(.08f, .04f, .07f), .074f, col, p);
                        LoadStroke(center, side, size, V(-.1f, -.1f, 0), V(-.05f, -.13f, .04f),
                            V(.03f, -.11f, .06f), V(.07f, -.06f, .05f), .051f, col, p);
                        LoadStroke(center, side, size, V(-.04f, -.02f, .02f), V(-.04f, .03f, .04f),
                            V(-.02f, .06f, .05f), V(0, .08f, .05f), .061f, col, p);
                        break;
                }
            }
            return true;
        }

        void LoadStroke(Vector3 center, float side, float size, Vector3 a, Vector3 b, Vector3 c,
            Vector3 d, float width, Set col, float p)
        {
            Vector3 Place(Vector3 v) => center + V(v.x, v.y * side, v.z) * size;
            float alpha = Mathf.Sqrt(Mathf.Max(0, Mathf.Sin(Mathf.PI * p)));
            float start = .32f * (1 - Ease(p));
            Brush(Place(a), Place(b), Place(c), Place(d), width * size,
                Thin(col.Deep, .85f * alpha), Thin(col.Body, alpha), start, 1, .88f, -.52f, 8);
            if (!_low)
                Brush(Place(a), Place(b), Place(c), Place(d), width * size * .39f,
                    Thin(col.Light, alpha), Thin(col.Tip, alpha), start, 1, .62f, -.38f, 8);
        }
    }
}
