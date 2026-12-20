using System;
using System.Collections.Generic;
using Roguehalla.Net.Protocol;

namespace Roguehalla.Client
{
    /// <summary>Recognises measured footprints in all eight orthogonal orientations.</summary>
    public sealed partial class RegionRelief
    {
        // A DIR16 bearing describes the approach. The actual floor and both blocker
        // heights determine the art transform, including mirrored caves and causeways.
        internal sealed class Plan
        {
            internal readonly string Name;
            internal readonly int Zone, Width, Height;
            internal readonly string[] Rows;
            internal readonly List<Orientation> Variants = new List<Orientation>(8);

            internal Plan(string name, int zone, string[] rows)
            {
                Name = name;
                Zone = zone;
                Rows = rows;
                Width = rows[0].Length;
                Height = rows.Length;
                var seen = new HashSet<string>(StringComparer.Ordinal);
                for (int turn = 0; turn < 8; turn++)
                {
                    var variant = new Orientation(this, turn);
                    if (seen.Add(variant.Pattern)) Variants.Add(variant);
                }
            }
        }

        internal sealed class Orientation
        {
            internal readonly int Width, Height, Turn;
            internal readonly string Pattern;
            internal readonly Plan Model;
            internal Orientation(Plan plan, int turn)
            {
                Model = plan;
                Turn = turn;
                Width = (turn & 1) == 0 ? plan.Width : plan.Height;
                Height = (turn & 1) == 0 ? plan.Height : plan.Width;
                var pattern = new char[Width * Height];
                for (int y = 0; y < plan.Height; y++)
                for (int x = 0; x < plan.Width; x++)
                {
                    int dx = (turn & 4) == 0 ? x : plan.Width - 1 - x, dy = y;
                    int stride = plan.Height;
                    for (int q = 0; q < (turn & 3); q++)
                    {
                        int prev = dx;
                        dx = stride - 1 - dy;
                        dy = prev;
                        stride = q == 0 ? plan.Width : plan.Height;
                    }
                    pattern[dy * Width + dx] = plan.Rows[y][x];
                }
                Pattern = new string(pattern);
            }

            internal bool Fits(MapBlob map, int left, int top)
            {
                if (left < 0 || top < 0 || left + Width > map.W || top + Height > map.H) return false;
                for (int y = 0, p = 0; y < Height; y++)
                {
                    int at = (top + y) * map.W + left;
                    for (int x = 0; x < Width; x++, p++)
                    {
                        char sign = Pattern[p];
                        if (sign == '_') continue;
                        byte expected = sign == '#' ? MapBlob.Wall : sign == '+' ? MapBlob.Low : MapBlob.Floor;
                        if (map.Tiles[at + x] != expected) return false;
                    }
                }
                return true;
            }
        }

        /// <summary>A public visual fit. Coordinates give the northwest tile, before centring the mesh.</summary>
        public readonly struct Site
        {
            internal readonly Orientation Fit;
            public readonly int X, Y;
            public readonly bool IsAnchor;
            public string Name => Fit.Model.Name;
            public int Width => Fit.Width;
            public int Height => Fit.Height;
            public int Turn => Fit.Turn;
            internal Site(Orientation fit, int x, int y, bool anchor)
            {
                Fit = fit;
                X = x;
                Y = y;
                IsAnchor = anchor;
            }

            internal bool Intersects(Site other)
            {
                return X < other.X + other.Width && other.X < X + Width &&
                       Y < other.Y + other.Height && other.Y < Y + Height;
            }
        }

        /// <summary>Matches only delivered layers. Missing or changed plans leave ordinary masonry intact.</summary>
        public static List<Site> Layout(MapBlob map)
        {
            var found = new List<Site>();
            if (map == null || map.Tiles == null || map.W * map.H != map.Tiles.Length) return found;
            foreach (var a in map.Anchors)
            {
                if (a == null || a.Kind == 0 || a.Kind > Signatures.Length) continue;
                var plan = Signatures[a.Kind - 1];
                if (plan.Zone != a.Zone) continue;
                var box = a.Footprint;
                foreach (var view in plan.Variants)
                {
                    if (view.Width != box.W || view.Height != box.H || !view.Fits(map, box.X, box.Y)) continue;
                    found.Add(new Site(view, box.X, box.Y, true));
                    break;
                }
            }
            if (map.Regions == null || map.Regions.Length != map.Tiles.Length) return found;

            // Smaller structures have no feature id on the wire. Recognise a complete,
            // region-specific floor plan and every doorway. Discard ambiguous overlaps.
            var candidates = new List<Site>();
            for (int i = 0; i < map.Tiles.Length; i++)
            {
                int zone = map.Regions[i];
                if (zone < 1 || zone > Buildings.Length) continue;
                int x = i % map.W, y = i / map.W;
                foreach (var view in Buildings[zone - 1].Variants)
                    if (view.Fits(map, x, y)) candidates.Add(new Site(view, x, y, false));
            }
            for (int i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                bool clear = true;
                for (int j = 0; j < candidates.Count && clear; j++)
                    if (j != i && c.Intersects(candidates[j])) clear = false;
                for (int j = 0; j < found.Count && clear; j++)
                    if (c.Intersects(found[j])) clear = false;
                if (clear) found.Add(c);
            }
            return found;
        }
    }
}
