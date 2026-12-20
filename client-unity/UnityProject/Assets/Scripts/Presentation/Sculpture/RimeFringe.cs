using System.Collections.Generic;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Two banks of glacial splinters bracketing a visible frozen actor.
    /// The centre always stays open, even at the peak of the ring effect.</summary>
    internal static class RimeFringe
    {
        internal static Mesh Carve()
        {
            var vertices = new List<Vector3>();
            var colour = new List<Color>();
            var light = new List<Vector3>();
            var index = new List<int>();

            void Face(Vector3 a, Vector3 b, Vector3 c, Color root, Color edge, Color top, float glint)
            {
                int n = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                index.Add(n); index.Add(n + 1); index.Add(n + 2);
                colour.Add(root.linear); colour.Add(edge.linear); colour.Add(top.linear);
                var glimmer = new Vector3(.21f, .87f, 1) * glint;
                light.Add(Vector3.zero); light.Add(glimmer * .36f); light.Add(glimmer);
            }

            void Prism(float x, float z, float rise, float width, float lean, float twist, float cut)
            {
                var ink = new Color(.045f, .09f, .31f);
                var blue = new Color(.12f, .37f, .94f);
                var rim = new Color(.24f, .88f, .99f);
                var tip = new Color(.97f, 1f, 1f);
                var foot = new Vector3(x, .012f, z);
                var crown = new Vector3(lean, rise, .085f);
                var point = foot + crown;
                const int sides = 5;
                Vector3 Ray(int k)
                {
                    float angle = twist + (k % sides) * (Mathf.PI * 2 / sides);
                    return new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * width;
                }
                Vector3 Edge(int k) => foot + crown * (cut + .11f * Ray(k).x / width) + Ray(k);
                for (int j = 0; j < sides; j++)
                {
                    var u = foot + Ray(j) * .61f;
                    var v = foot + Ray(j + 1) * .61f;
                    var l = Edge(j);
                    var r = Edge(j + 1);
                    var mid = j == 2 ? ink : j == 4 ? rim : blue;
                    var top = j % 2 == 0 ? rim : tip;
                    Face(u, l, r, ink, mid, mid, .08f);
                    Face(u, r, v, ink, mid, blue, .045f);
                    Face(l, point, r, mid, tip, top, .27f);
                    // Each slanted fracture catches a single interrupted, dry white edge.
                    if (j != 1 && j != 3) continue;
                    var lift = Ray(j).normalized * .003f;
                    Face(l + lift, Vector3.Lerp(l, point, .79f) + lift,
                        Vector3.Lerp(l, r, .24f) + lift, tip, rim, tip, .32f);
                }
            }

            Prism(-.57f,  .28f, 1.04f, .122f, -.18f, .77f, .66f);
            Prism(-.66f, -.03f,  .55f, .102f, -.17f, .36f, .53f);
            Prism(-.48f, -.24f,  .37f, .066f, -.08f, .52f, .61f);
            Prism( .55f,  .21f,  .91f, .118f,  .15f, .35f, .56f);
            Prism( .71f,  .12f,  .63f, .084f,  .21f, .85f, .67f);
            Prism( .54f, -.27f,  .29f, .093f,  .04f, .96f, .49f);

            var mesh = new Mesh { name = "Rime at the feet" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(index, 0);
            mesh.SetUVs(0, light);
            SrgbMeshColors.UploadLinear(mesh, colour.ToArray());
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
