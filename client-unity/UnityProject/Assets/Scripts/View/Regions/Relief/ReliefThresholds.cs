using System.Collections.Generic;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Low, weathered limestone with a brass arc across each confirmed Grand passage.</summary>
    public sealed partial class RegionRelief
    {
        // All four sills share a single buffer and the existing stone material.
        // Draw from the public tile list. Shuffling a gate's cells must not bend the inlay.
        void ShowSills(MapColiseum area)
        {
            var points = new List<Vector3>(512);
            var colors = new List<Color32>(512);
            var indices = new List<int>(1152);
            var light = new Color32(216, 186, 131, 1);
            var rim = new Color32(123, 89, 61, 1);
            var grout = new Color32(111, 92, 82, 1);
            foreach (var gate in area.Gates)
            foreach (var cell in gate.Tiles)
            {
                float x = cell.X + .5f, y = cell.Y + .5f;
                bool side = gate.Side == 1 || gate.Side == 3;
                float centre = side ? y - area.Y - area.H * .5f : x - area.X - area.W * .5f;
                int tone = (cell.X + 3 * cell.Y) % 4;
                var face = new Color32((byte)(195 + 5 * tone), (byte)(173 + 4 * tone), (byte)(147 + 3 * tone), 1);
                float chip = .045f + .018f * tone;
                float bend = gate.Side == 0 || gate.Side == 3 ? 1 : -1;

                void Point(float u, float v, float height, Color32 shade)
                {
                    points.Add(new Vector3(x + (side ? v : u), height, y + (side ? u : v)));
                    colors.Add(shade);
                }

                void Fan(int start)
                {
                    for (int v = start + 1; v + 1 < points.Count; v++)
                    {
                        indices.Add(start);
                        indices.Add(side ? v : v + 1);
                        indices.Add(side ? v + 1 : v);
                    }
                }

                void Stone(float a, float b, float h, Color32 shade)
                {
                    int first = points.Count;
                    Point(-a + chip, -b, h, shade); Point(a - .14f, -b + .018f, h, shade);
                    Point(a, -b + chip, h, shade); Point(a, b - .11f, h, shade);
                    Point(a - chip, b, h, shade); Point(-a + .13f, b - .023f, h, shade);
                    Point(-a + .016f, b - chip, h, shade); Point(-a, -b + .13f, h, shade);
                    Fan(first);
                }

                float Arc(float u) => bend * (.15f - .082f * (centre + u) * (centre + u));
                void Inlay(float left, float right, float width, float h, Color32 shade)
                {
                    int first = points.Count;
                    Point(left, Arc(left) - width, h, shade); Point(right, Arc(right) - width, h, shade);
                    Point(right, Arc(right) + width, h, shade); Point(left, Arc(left) + width, h, shade);
                    Fan(first);
                }

                Stone(.493f, .425f, .014f, grout);
                Stone(.465f, .383f, .022f, face);
                Inlay(-.446f, .443f, .056f, .030f, rim);
                Inlay(-.42f, .412f - .4f * chip, .024f, .036f, light);
            }
            var mesh = Own(new Mesh { name = "Grand/Thresholds" });
            mesh.SetVertices(points);
            mesh.SetTriangles(indices, 0);
            var up = new Vector3[points.Count];
            for (int i = 0; i < up.Length; i++) up[i] = Vector3.up;
            mesh.normals = up;
            mesh.uv = new Vector2[points.Count];
            SrgbMeshColors.Upload(mesh, colors.ToArray(), new Color[points.Count], points.Count);
            Show(mesh, Vector3.zero, Quaternion.identity, Vector3.one, _stone);
        }
    }
}
