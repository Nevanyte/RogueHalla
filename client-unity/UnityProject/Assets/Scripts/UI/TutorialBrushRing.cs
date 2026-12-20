using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>Two tapered brush strokes and a fixed-radius hairline.
    /// The parent applies the same top-down projection as the delivered map.</summary>
    internal sealed class TutorialBrushRing
    {
        readonly Mesh _mesh;
        readonly Material _paint;
        readonly Transform _wheel;

        public static TutorialBrushRing TryAttach(Transform parent)
        {
            if (!GuidanceInk.Enabled || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            var paint = Resources.Load<Shader>("Shaders/RhThunderbrush");
            return paint && paint.isSupported ? new TutorialBrushRing(parent, paint) : null;
        }

        TutorialBrushRing(Transform parent, Shader source)
        {
            var wheel = new GameObject("Practice goal", typeof(MeshFilter), typeof(MeshRenderer));
            _wheel = wheel.transform;
            _wheel.SetParent(parent, false);
            _mesh = Draw();
            _paint = new Material(source) { name = "Practice goal ink", hideFlags = HideFlags.HideAndDontSave };
            _paint.SetFloat("_HeroTest", (float)CompareFunction.NotEqual);
            wheel.GetComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = wheel.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _paint;
            renderer.sortingOrder = 5000;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        internal void Turn(float seconds, bool reduced)
        {
            // Move only the broken ends. Never grow beyond the target radius.
            _wheel.localRotation = reduced ? Quaternion.identity : Quaternion.Euler(0, 0, 26f * seconds);
        }

        static Mesh Draw()
        {
            var points = new List<Vector3>();
            var paint = new List<Color32>();
            var uv = new List<Vector4>();
            var tris = new List<int>();
            void Band(float start, float length, float radius, float width, float seed, Color32 tint)
            {
                int count = Mathf.CeilToInt(length * 9);
                for (int i = 0; i <= count; ++i)
                {
                    float u = (float)i / count, a = start + u * length;
                    float hair = width * (seed < 1 ? 1 : 1 - .81f * u * u);
                    var axis = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    int k = points.Count;
                    points.Add(axis * (radius + hair));
                    points.Add(axis * (radius - hair));
                    paint.Add(tint); paint.Add(tint);
                    uv.Add(new Vector4(2 * u, 1, .44f, seed));
                    uv.Add(new Vector4(2 * u, -1, .44f, seed));
                    if (i == 0) continue;
                    tris.Add(k - 2); tris.Add(k - 1); tris.Add(k);
                    tris.Add(k); tris.Add(k - 1); tris.Add(k + 1);
                }
            }
            Band(0, Mathf.PI * 2, .458f, .042f, .25f, new Color32(35, 26, 47, 228));
            Band(0, Mathf.PI * 2, .483f, .012f, .76f, new Color32(255, 238, 195, 245));
            Band(.25f, 4.56f, .429f, .044f, 6, new Color32(255, 187, 52, 255));
            Band(4.89f, 1.46f, .428f, .047f, 7, new Color32(255, 219, 88, 255));
            Band(2.29f, 2.4f, .361f, .022f, 3, new Color32(68, 223, 190, 239));
            Band(4.92f, .58f, .355f, .012f, 4, new Color32(255, 225, 149, 241));
            var mesh = new Mesh { name = "Practice goal strokes", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(points);
            SrgbMeshColors.Upload(mesh, paint.ToArray(), new Color[paint.Count]);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tris, 0);
            return mesh;
        }

        public void Release()
        {
            SculptureCache.Free(_mesh);
            SculptureCache.Free(_paint);
        }
    }
}
