using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>Quiet, untextured edge washes for the game camera. The world and its facts are untouched.</summary>
    public sealed class PaintedAir : System.IDisposable
    {
        const int Columns = 49, Rows = 29;
        const float PaintInterval = 1f / 12f;
        readonly GameObject _root;
        readonly Mesh _mesh;
        readonly MeshRenderer _renderer;
        readonly Material _material;
        readonly Color32[] _colors = new Color32[Columns * Rows];
        readonly Color[] _linear = new Color[Columns * Rows];
        readonly float[] _coverage = new float[Columns * Rows];
        readonly float[] _sin = new float[Columns * Rows], _cos = new float[Columns * Rows];
        Camera _camera;
        Color _tint;
        float _clock, _age;
        bool _visible, _painted, _disposed;

        public PaintedAir(Transform parent)
        {
            _root = new GameObject("Daylight / edge pigment");
            _root.transform.SetParent(parent, false);
            _root.layer = parent.gameObject.layer;
            _mesh = new Mesh { name = "Edge pigment / vertex wash", hideFlags = HideFlags.HideAndDontSave };
            _mesh.MarkDynamic();
            var vertices = new Vector3[Columns * Rows];
            var triangles = new System.Collections.Generic.List<int>(Columns * Rows * 3);
            for (int y = 0; y < Rows; y++)
            for (int x = 0; x < Columns; x++)
            {
                int i = y * Columns + x;
                float u = x * 2f / (Columns - 1) - 1f;
                float v = y * 2f / (Rows - 1) - 1f;
                vertices[i] = new Vector3(u * .5f, v * .5f, 0);
                _coverage[i] = Coverage(u, v);
                float phase = 2.1f * u + 3.8f * v;
                _sin[i] = Mathf.Sin(phase); _cos[i] = Mathf.Cos(phase);
            }
            for (int y = 0; y < Rows - 1; y++)
            for (int x = 0; x < Columns - 1; x++)
            {
                int i = y * Columns + x, j = i + Columns;
                if (_coverage[i] == 0 && _coverage[i+1] == 0 && _coverage[j] == 0 && _coverage[j+1] == 0) continue;
                triangles.Add(i); triangles.Add(j); triangles.Add(i+1);
                triangles.Add(i+1); triangles.Add(j); triangles.Add(j+1);
            }
            _mesh.vertices = vertices; SrgbMeshColors.Upload(_mesh, _colors, _linear);
            _mesh.SetTriangles(triangles, 0); _mesh.RecalculateBounds();
            _root.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _root.AddComponent<MeshRenderer>();
            // Reuse the existing URP unlit sprite shader and Unity's built-in white texture.
            // The pigment is entirely vertex colour; no texture is generated or imported.
            _material = new Material(ShowcaseSprites.Unlit) { name = "Edge pigment / unlit", hideFlags = HideFlags.HideAndDontSave };
            _material.mainTexture = Texture2D.whiteTexture;
            _renderer.sharedMaterial = _material;
            _renderer.sortingOrder = 1200; // ground -100, scenery 1100, particles 1500, actors 2000+
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _renderer.enabled = false;
            RenderPipelineManager.beginCameraRendering += BeginCamera;
            RenderPipelineManager.endCameraRendering += EndCamera;
        }

        static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x-a)/(b-a));
            return t*t*(3f-2f*t);
        }

        /// <summary>Static pigment density in normalized viewport coordinates. The centre is clear.</summary>
        public static float Coverage(float x, float y)
        {
            float edge = Smooth(.66f, .99f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)));
            float wash = .48f + .18f*Mathf.Sin(5f*x+2f*y) + .15f*Mathf.Sin(9f*y-3f*x)
                + .11f*Mathf.Sin(17f*x+11f*y);
            float split = Smooth(.72f, .98f, .5f+.5f*Mathf.Sin(22f*x+13f*y));
            return edge * Mathf.Clamp01(wash) * (1f-.24f*split);
        }

        /// <summary>Move the existing wash very slowly. Reduced motion holds its current phase.</summary>
        public void Follow(Camera camera, Color haze, bool visible, bool reduced, float dt)
        {
            if (_disposed) return;
            _camera = camera;
            _visible = visible && haze.a > 0f && camera != null;
            if (!_visible) { _renderer.enabled = false; return; }
            var c = camera.transform.position;
            float hh = camera.orthographicSize;
            _root.transform.SetPositionAndRotation(new Vector3(c.x, c.y, 20f), Quaternion.identity);
            _root.transform.localScale = new Vector3(2.02f * hh * camera.aspect, 2.02f * hh, 1f);
            float step = Mathf.Clamp(dt, 0f, .1f);
            if (!reduced) _clock += step;
            _age = Mathf.Min(PaintInterval, _age + step);
            if (_painted && (_age < PaintInterval || (reduced && haze.Equals(_tint)))) return;
            _age = 0f; _painted = true; _tint = haze;
            float phase = _clock * .22f;
            float sn = Mathf.Sin(phase), cs = Mathf.Cos(phase);
            Color pigment = Color.Lerp(haze, new Color(.88f, .82f, .69f, 1f), .36f);
            float opacity = Mathf.Clamp(haze.a * .82f, 0f, .10f);
            byte r = (byte)Mathf.RoundToInt(Mathf.Clamp01(pigment.r)*255f);
            byte g = (byte)Mathf.RoundToInt(Mathf.Clamp01(pigment.g)*255f);
            byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(pigment.b)*255f);
            for (int i = 0; i < _colors.Length; i++)
            {
                float drift = .94f + .06f * (_sin[i]*cs - _cos[i]*sn);
                byte a = (byte)Mathf.RoundToInt(255f * opacity * _coverage[i] * drift);
                _colors[i] = new Color32(r, g, b, a);
            }
            SrgbMeshColors.Upload(_mesh, _colors, _linear);
        }

        public static bool AllowsCamera(Camera camera)
        {
            return camera != null && camera.cameraType == CameraType.Game &&
                camera.targetTexture == null && camera.orthographic && camera.CompareTag("MainCamera");
        }

        // SRP callbacks keep this world object out of other cameras, including offscreen hall,
        // reflection, preview and capture cameras. It is disabled outside the owned camera render.
        void BeginCamera(ScriptableRenderContext context, Camera camera)
        {
            if (_disposed) return;
            _renderer.enabled = _visible && camera == _camera && AllowsCamera(camera);
        }
        void EndCamera(ScriptableRenderContext context, Camera camera)
        {
            if (!_disposed) _renderer.enabled = false;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            RenderPipelineManager.beginCameraRendering -= BeginCamera;
            RenderPipelineManager.endCameraRendering -= EndCamera;
            if (_renderer) _renderer.enabled = false;
            Release(_root); Release(_mesh); Release(_material);
        }
        static void Release(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Object.Destroy(value); else Object.DestroyImmediate(value);
        }
    }
}
