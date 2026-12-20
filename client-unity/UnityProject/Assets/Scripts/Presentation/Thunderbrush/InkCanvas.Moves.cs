using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Public sampling surface. Angles are radians measured from world east towards north.</summary>
    public sealed partial class InkCanvas
    {
        public void Paint(InkMove move, Vector3 at, float angle, float phase, float size, int pigment, uint seed)
        {
            if (move == InkMove.None || !(phase >= 0 && phase < 1)) return;
            float p = _reduced ? .36f : phase;
            bool travelling = move == InkMove.Arrow || move == InkMove.Orb;
            if (!Frame(at, angle, size, seed, travelling ? 1 : _reduced ? .78f : Fade(p))) return;
            if (move >= InkMove.Freeze && move <= InkMove.LastStand) Crest(move, p);
            switch (move)
            {
                case >= InkMove.Sword and <= InkMove.Fists: Release(move, p, Faction(pigment)); break;
                case InkMove.Arrow:
                case InkMove.Orb: Flight(move == InkMove.Arrow, p, Faction(pigment)); break;
                case InkMove.Hit:
                case InkMove.Critical:
                case InkMove.Glance: Contact(move, p, Faction(pigment)); break;
                case InkMove.Block: Deflect(p, Faction(pigment)); break;
                case InkMove.Blaze: Firebird(p); break;
                case InkMove.Freeze: Avalanche(p, false); break;
                case InkMove.IceWall: Avalanche(p, true); break;
                case InkMove.Swarm: Bloom(p); break;
                case InkMove.Trial: Verdict(p); break;
                case InkMove.LastStand: Sanctuary(p); break;
                case InkMove.Shatter: Shards(p); break;
                case >= InkMove.WardensCage and <= InkMove.Bounty: Invoke(move, p); break;
                default: Reaction(move, p); break;
            }
        }
    }
}
