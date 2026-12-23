using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Reads the groups the server laid out from how close props stand, and gives each member its size and turn.</summary>
    public static class SceneryGroups
    {
        public const int Least = 3, Most = 14, Link = 2, Near = 6;

        /// <summary>Count: how many stand together, 1 for a prop alone. Rank: 0 nearest the middle of the group, 1 at its rim.</summary>
        public struct Member { public int Count; public float Rank; public bool Grouped => Count >= Least && Count <= Most; }

        /// <summary>One member for each placement, in order. A placement `shown` refuses is alone and links nothing.</summary>
        public static Member[] Read(IReadOnlyList<RegionProps.Placement> props, Func<int, bool> shown)
        {
            var members = new Member[props.Count];
            var open = new Dictionary<Vector2Int, List<int>>();
            for (int i = 0; i < members.Length; i++)
            {
                members[i].Count = 1;
                if (!shown(i)) continue;
                var tile = new Vector2Int(props[i].Tx, props[i].Ty);
                if (!open.TryGetValue(tile, out var here)) open[tile] = here = new List<int>(1);
                here.Add(i);
            }
            var group = new List<int>();
            var seen = new bool[members.Length];
            foreach (var first in open.Values)
            {
                if (seen[first[0]]) continue;
                group.Clear();
                Take(first);
                for (int next = 0; next < group.Count; next++)
                {
                    var from = props[group[next]];
                    for (int dy = -Link; dy <= Link; dy++)
                    for (int dx = -Link; dx <= Link; dx++)
                        if (open.TryGetValue(new Vector2Int(from.Tx + dx, from.Ty + dy), out var there) && !seen[there[0]]) Take(there);
                }
                Rank(props, group, members);
            }
            return members;

            void Take(List<int> here)
            {
                foreach (int i in here) { seen[i] = true; group.Add(i); }
            }
        }

        static void Rank(IReadOnlyList<RegionProps.Placement> props, List<int> group, Member[] members)
        {
            var middle = Vector2.zero;
            foreach (int i in group) middle += new Vector2(props[i].X, props[i].Y);
            middle /= group.Count;
            float From(int i) => Vector2.Distance(new Vector2(props[i].X, props[i].Y), middle);
            float near = float.MaxValue, far = 0;
            foreach (int i in group) { near = Mathf.Min(near, From(i)); far = Mathf.Max(far, From(i)); }
            foreach (int i in group)
                members[i] = new Member { Count = group.Count, Rank = far - near > .001f ? (From(i) - near) / (far - near) : 0 };
        }

        /// <summary>True on about `share` of the ground, in patches a few tiles wide.</summary>
        public static bool Patch(float x, float y, float share) =>
            Ground(x / PatchWide, y / PatchWide) < Levels[Mathf.Clamp((int)(share * Levels.Length), 0, Levels.Length - 1)];

        const float PatchWide = 5;
        const int PatchPeriod = 64, PatchSeed = 911;
        static float Ground(float x, float y) => RegionNoise.Periodic(x, y, PatchPeriod, PatchSeed);

        // The noise bunches round its middle: its sorted values turn a share of the ground into a threshold.
        static readonly float[] Levels = Sample();
        static float[] Sample()
        {
            var levels = new float[PatchPeriod * PatchPeriod * 4];
            for (int i = 0; i < levels.Length; i++)
                levels[i] = Ground((i % (PatchPeriod * 2) + .5f) * .5f, (i / (PatchPeriod * 2) + .5f) * .5f);
            Array.Sort(levels);
            return levels;
        }

        /// <summary>Factor on the model's size.</summary>
        public static float Size(Member member, int tx, int ty)
        {
            float roll = RegionNoise.Hash01(tx, ty, 217);
            return member.Grouped ? Mathf.Lerp(1.09f, .78f, member.Rank) + Mathf.Lerp(-.05f, .05f, roll) : Mathf.Lerp(.8f, .98f, roll);
        }

        const float BelowCover = .86f;

        /// <summary>The same for a kind of prop. Greenery that hides nobody stays smaller than the bushes that do, so it is not taken for cover.</summary>
        public static float Size(string kind, Member member, int tx, int ty) =>
            Greenery(kind) ? Mathf.Min(BelowCover, Size(member, tx, ty)) : Size(member, tx, ty);

        static bool Greenery(string kind) => kind == "holy.shrub" || kind == "holy.hedge" || kind != null && kind.EndsWith(".bush", StringComparison.Ordinal);

        public static bool Grave(string kind) => kind == "sent.tomb" || kind == "sent.cross" || kind == "sent.slab" || kind == "sent.grave";

        /// <summary>Degrees around the upright. `way` is where the region's wind blows, in tiles east and south.</summary>
        public static float Turn(string kind, int tx, int ty, Vector2 way)
        {
            float roll = Mathf.Lerp(-1, 1, RegionNoise.Hash01(tx, ty, 249));
            switch (kind)
            {
                // The long side is the model's x axis and z runs south, so a turn toward the south is negative.
                case "frost.drift": case "frost.drift2": case "frost.snowbank": case "frost.flurry":
                case "fire.ash": case "fire.ashheap":
                    return -Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg + 10 * roll;
                case "fire.rocks": case "fire.boulder": case "frost.rock": case "frost.rock2": case "frost.crag":
                case "plague.rubble": case "holy.rock":
                    return 60 * roll;
                default:
                    return (Grave(kind) ? 4 : 21) * roll;
            }
        }
    }
}
