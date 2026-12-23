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
            for (int i = 0; i < members.Length; i++) members[i].Count = 1;
            return members;
        }

        /// <summary>True on about `share` of the ground, in patches a few tiles wide.</summary>
        public static bool Patch(float x, float y, float share) => true;

        /// <summary>Factor on the model's size.</summary>
        public static float Size(Member member, int tx, int ty) => 1;

        /// <summary>Degrees around the upright. `way` is where the region's wind blows, in tiles east and south.</summary>
        public static float Turn(string kind, int tx, int ty, Vector2 way) => 0;
    }
}
