using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>
    /// A bounded immediate-mode batch for original ink artwork. All source points are in a brush frame
    /// (forward, left, lift). Project into the game's squashed ground or keep real depth in a 3D scene.
    /// One mesh and material per ordering layer, independent of the number of actors or emitted strokes.
    /// </summary>
    public sealed partial class InkCanvas : IDisposable
    {
        public const int VertexLimit = 60000;
        const int IndexLimit = VertexLimit * 3;
        const float Tau = 6.28318531f;
        readonly bool _spatial;
        readonly int _order;
        readonly Transform _parent;
        InkMeshOwner _owner;
        Vector3[] _position = new Vector3[512];
        Vector4[] _uv = new Vector4[512];
        Color32[] _color = new Color32[512];
        Color[] _linear = new Color[512];
        int[] _indices = new int[1536];
        int _n, _i;
        Vector3 _origin, _dx, _dy, _dz;
        float _opacity;
        uint _seed;
        bool _reduced, _low;
        public int Used => _n;
        public int Dropped { get; private set; }

        public InkCanvas(Transform parent, bool spatial, int order)
        {
            _parent = parent;
            _order = order;
            _spatial = spatial;
        }

        public void Begin(bool reduced, bool economical)
        {
            _reduced = reduced;
            _low = economical || reduced;
            _n = _i = Dropped = 0;
        }

        public void End()
        {
            if (_n == 0)
            {
                if (_owner) _owner.Hide();
                return;
            }
            if (!_owner)
            {
                var go = new GameObject("Thunderbrush " + _order);
                go.transform.SetParent(_parent, false);
                if (_parent) go.layer = _parent.gameObject.layer;
                _owner = go.AddComponent<InkMeshOwner>();
                _owner.Init(_spatial, _order);
            }
            var mesh = _owner.Batch;
            mesh.Clear(false);
            mesh.SetVertices(_position, 0, _n);
            mesh.SetUVs(0, _uv, 0, _n);
            SrgbMeshColors.Upload(mesh, _color, _linear, _n);
            mesh.SetTriangles(_indices, 0, _i, 0, true);
            _owner.Show();
        }

        internal float BackRow { get; private set; }
        internal Bounds Envelope => _owner.Envelope;
        internal void Sort(int order) => _owner.Sort(order);

        public void Clear()
        {
            Begin(false, false);
            End();
        }

        public void Dispose()
        {
            if (!_owner) return;
            _owner.Hide();
            InkMeshOwner.Release(_owner.gameObject);
            _owner = null;
        }

        bool Reserve(int count, int indices)
        {
            if (_n + count > VertexLimit || _i + indices > IndexLimit)
            {
                Dropped++;
                return false;
            }
            if (_n + count > _position.Length)
            {
                int size = Math.Min(VertexLimit, Mathf.NextPowerOfTwo(_n + count));
                Array.Resize(ref _position, size);
                Array.Resize(ref _uv, size);
                Array.Resize(ref _color, size);
                Array.Resize(ref _linear, size);
            }
            if (_i + indices > _indices.Length)
                Array.Resize(ref _indices, Math.Min(IndexLimit, Mathf.NextPowerOfTwo(_i + indices)));
            return true;
        }

        static bool Finite(float x) => !float.IsNaN(x) && !float.IsInfinity(x);

        bool Frame(Vector3 at, float angle, float scale, uint seed, float opacity = 1f)
        {
            if (!Finite(at.sqrMagnitude) || !Finite(angle) || !(scale > 0 && scale < 100) ||
                !(opacity > 0) || _n >= VertexLimit - 3) return false;
            BackRow = _n == 0 ? at.y : Mathf.Max(BackRow, at.y);
            _origin = at;
            _opacity = Mathf.Clamp01(opacity);
            _seed = seed;
            float c = Mathf.Cos(angle) * scale, s = Mathf.Sin(angle) * scale;
            if (_spatial)
            {
                _dx = new Vector3(c, 0, s);
                _dy = new Vector3(-s, 0, c);
                _dz = new Vector3(0, scale, 0);
            }
            else
            {
                _dx = new Vector3(c, .78f * s);
                _dy = new Vector3(-s, .78f * c);
                _dz = new Vector3(0, scale * .626f);
            }
            return true;
        }

        void Vertex(Vector3 p, Color32 c, float u = 0, float v = 0, float pressure = 0)
        {
            _position[_n] = _origin + _dx * p.x + _dy * p.y + _dz * p.z;
            _uv[_n] = pressure == 0 ? new Vector4(p.x + p.z * .47f, p.y + p.z * .69f, 0, 0) :
                new Vector4(u, v, pressure, (_seed % 257) * .127f);
            c.a = (byte)(c.a * _opacity + .5f);
            _color[_n++] = c;
        }

        void Triangle(int a, int b, int c)
        {
            _indices[_i++] = a;
            _indices[_i++] = b;
            _indices[_i++] = c;
        }

        static Vector3 V(float x, float y, float height = 0) => new Vector3(x, y, height);
        static Vector3 Ray(float a, float radius = 1, float z = 0) => V(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, z);
        static Vector3 Lift(float h) => V(0, 0, h);
        static float Ease(float p) { float a = 1 - Mathf.Clamp01(p); return 1 - a * a * a; }
        static float Phase(float a, float b, float p) => Mathf.Clamp01((p - a) / (b - a));
        static float Fade(float p, float start = .56f) => 1 - Mathf.SmoothStep(0, 1, Phase(start, 1, p));
        static float Wave(float p) => Mathf.Sin(p * Tau);
        static float Bell(float p) => 4 * p * (1 - p);

        // Local index keeps a flying chip on one trajectory across frame rates, budget changes and scrubbing.
        float Dice(int j)
        {
            unchecked
            {
                uint k = (_seed + 1) * 747796405u + (uint)j * 2891336453u;
                k = (k ^ (k >> 16)) * 2246822519u;
                return ((k ^ (k >> 13)) & 65535) / 65535f;
            }
        }

        static Color32 Ink(int rgb, float alpha = 1) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)(255 * Mathf.Clamp01(alpha)));
        static Color32 Thin(Color32 c, float a) { c.a = (byte)(c.a * Mathf.Clamp01(a)); return c; }
        static readonly Color32 Coal = Ink(0x140e22), Paper = Ink(0xfffbe1), White = Ink(0xffffff);
        readonly struct Set
        {
            public readonly Color32 Deep, Body, Light, Tip, Echo;
            public Set(int deep, int body, int light, int tip, int echo)
            {
                Deep = Ink(deep); Body = Ink(body); Light = Ink(light); Tip = Ink(tip); Echo = Ink(echo);
            }
        }

        static readonly Set
            Fire = new Set(0x540d2f, 0xf22221, 0xff7911, 0xffef74, 0xff3664),
            Dusk = new Set(0x260d40, 0x712bdc, 0xc572ff, 0xffdcff, 0xff1555),
            Moss = new Set(0x142437, 0x00815b, 0x50ed5b, 0xebff52, 0xd536ff),
            Frost = new Set(0x101c52, 0x2458e7, 0x00dcff, 0xc6ffff, 0x81acff),
            Sun = new Set(0x631834, 0xf08216, 0xffc615, 0xffffa0, 0x00e6ce),
            Jade = new Set(0x112851, 0x007a99, 0x1aebd0, 0xdeffcc, 0x5ea3ff),
            Steel = new Set(0x2b1636, 0xd2324d, 0xff893a, 0xffed99, 0x98fff6);

        static Set Faction(int k) => k switch { 0 => Fire, 1 => Dusk, 2 => Moss, 3 => Frost, 4 => Sun, _ => Steel };
    }
}
