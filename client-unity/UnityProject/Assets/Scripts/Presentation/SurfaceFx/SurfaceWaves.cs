using System;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Short surface waves under visible footsteps. All coordinates are ground tiles.
    /// No rigid bodies, collision queries, gameplay events or GPU readback. One small CPU
    /// stencil, asleep outside a disturbance, at most one byte-texture upload per frame.</summary>
    internal sealed class SurfaceWaves : IDisposable
    {
        const int Tiles = 20, Samples = 5, Width = Tiles * Samples, Count = Width * Width;
        const float Interval = 1f / 24, Lifetime = 2.55f;
        static readonly int BoundsId = Shader.PropertyToID("_RhWakeRect");
        static readonly int SheetId = Shader.PropertyToID("_RhWakeSheet");

        struct Impulse
        {
            internal float x, y, dx, dy, size, pressure;
        }

        readonly Impulse[] _events = new Impulse[32];
        readonly Func<float, float, SurfaceKind> _at;
        int _pending, _left, _top;
        float _time, _remainder;
        float[] _height, _previous, _transfer;
        byte[] _water;
        Color32[] _pixels;
        Texture2D _sheet;

        static bool Finite(float v) => !float.IsInfinity(v) && !float.IsNaN(v);
        internal SurfaceWaves(Func<float, float, SurfaceKind> at) { _at = at; }
        internal int Uploads { get; private set; }
        internal int Advances { get; private set; }

        // Allow a wake to bend the following ring. Small disturbances need no
        // additional sheet, draw call, or mesh, even when several actors overlap.
        internal void Push(float x, float y, float dx, float dy, float size, float pressure)
        {
            if (_pending == _events.Length || !Finite(x + y + dx + dy + size + pressure)) return;
            // A very fast step can turn the pressure front, never stretch
            // the kernel beyond its bounded stencil.
            float inv = 1f / Mathf.Sqrt(Mathf.Max(1f, dx * dx + dy * dy));
            _events[_pending++] = new Impulse
            {
                x = x, y = y, dx = dx * inv, dy = dy * inv,
                size = Mathf.Clamp(size, .6f, 1.6f), pressure = Mathf.Clamp(pressure, .01f, 1f)
            };
        }

        void Allocate()
        {
            _height = new float[Count]; _previous = new float[Count]; _transfer = new float[Count];
            _water = new byte[Count]; _pixels = new Color32[Count];
            _sheet = new Texture2D(Width, Width, TextureFormat.RGBA32, false, true)
            {
                name = "Footstep slopes", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave
            };
        }

        void Shift(ref float[] buffer, int dx, int dy)
        {
            Array.Clear(_transfer, 0, Count);
            int length = Width - Math.Abs(dx);
            int x = Math.Max(0, -dx);
            for (int y = Math.Max(0, -dy); y < Math.Min(Width, Width - dy); y++)
                Array.Copy(buffer, (y + dy) * Width + x + dx, _transfer, y * Width + x, length);
            var old = buffer; buffer = _transfer; _transfer = old;
        }

        void Follow(float x, float y)
        {
            int left = Mathf.FloorToInt(x) - Tiles / 2, top = Mathf.FloorToInt(y) - Tiles / 2;
            int dx = (left - _left) * Samples, dy = (top - _top) * Samples;
            if (_time > 0 && dx == 0 && dy == 0) return;
            if (_time > 0 && Math.Abs(dx) < Width && Math.Abs(dy) < Width)
            {
                Shift(ref _height, dx, dy);
                Shift(ref _previous, dx, dy);
            }
            else
            {
                Array.Clear(_height, 0, Count); Array.Clear(_previous, 0, Count);
                _time = 0;
            }
            _left = left; _top = top;
            for (int j = 0; j < Tiles; j++)
            for (int i = 0; i < Tiles; i++)
            {
                var kind = _at((left + i + .5f) * 32, (top + j + .5f) * 32);
                var water = (byte)(kind == SurfaceKind.ShallowWater ? 1 : kind == SurfaceKind.Bog ? 2 : 0);
                for (int row = 0; row < Samples; row++)
                for (int col = 0; col < Samples; col++)
                {
                    int px = i * Samples + col, py = j * Samples + row;
                    bool edge = px == 0 || py == 0 || px == Width - 1 || py == Width - 1;
                    int k = py * Width + px;
                    _water[k] = edge ? (byte)0 : water;
                    if (_water[k] == 0) _previous[k] = _height[k] = 0;
                }
            }
        }

        bool Press(in Impulse ev)
        {
            float cx = (ev.x - _left) * Samples, cy = (ev.y - _top) * Samples;
            if (cx < 1 || cy < 1 || cx >= Width - 1 || cy >= Width - 1) return false;
            int x = (int)cx, y = (int)cy;
            byte kind = _water[y * Width + x];
            if (kind == 0) return false;
            float amplitude = ev.pressure * (kind == 1 ? .62f : .35f);
            float r = 1f / (.95f + ev.size * .88f);
            // Depress the heel, raise a small lip. Never inject the opposite
            // bank or an adjacent pool, even at the corner of four cells.
            for (int j = Math.Max(1, y - 3); j <= Math.Min(Width - 2, y + 3); j++)
            for (int i = Math.Max(1, x - 3); i <= Math.Min(Width - 2, x + 3); i++)
            {
                int k = j * Width + i;
                if (_water[k] != kind || _water[j * Width + x] != kind || _water[y * Width + i] != kind) continue;
                float u = (i + .5f - cx) * r, v = (j + .5f - cy) * r;
                float along = u * ev.dx + v * ev.dy;
                float d = Math.Max(0, u*u + v*v - .29f * along*along);
                float weight = Mathf.Clamp01(1f - d * .56f);
                // Momentum displaces a little water forward. The odd part
                // adds an equal trough behind the centre in an open pool.
                float bow = (kind == 1 ? .83f : .53f) * along;
                float bump = amplitude * (d * 2.55f - 1 + bow) * weight * weight;
                _height[k] = Mathf.Clamp(_height[k] + bump, -1, 1);
            }
            return true;
        }

        void Integrate()
        {
            // Reflect at dry banks. Bog water has a lower wave speed and more drag.
            // The squared Courant numbers stay below the 2D stability limit of .5.
            for (int i = Width + 1; i < Count - Width - 1; i++)
            {
                byte w = _water[i];
                if (w == 0) continue;
                float h = _height[i];
                float sum = (_water[i - 1] == w ? _height[i - 1] : h)
                    + (_water[i + 1] == w ? _height[i + 1] : h)
                    + (_water[i - Width] == w ? _height[i - Width] : h)
                    + (_water[i + Width] == w ? _height[i + Width] : h);
                float speed = w == 1 ? .269f : .124f;
                float damping = w == 1 ? .911f : .834f;
                float h2 = .985f*h + damping*(h - _previous[i]) + speed*(sum - 4*h);
                _previous[i] = Mathf.Clamp(h2, -1, 1);
            }
            var old = _previous; _previous = _height; _height = old;
            Advances++;
        }

        static byte Signed(float value) => (byte)(128 + Mathf.Clamp(Mathf.RoundToInt(value * 241), -127, 127));

        void Upload()
        {
            for (int i = 0; i < Count; i++)
            {
                byte w = _water[i];
                if (w == 0) { _pixels[i] = new Color32(128,128,128,0); continue; }
                float h = _height[i];
                float dx = (_water[i + 1] == w ? _height[i + 1] : h)
                    - (_water[i - 1] == w ? _height[i - 1] : h);
                float dy = (_water[i + Width] == w ? _height[i + Width] : h)
                    - (_water[i - Width] == w ? _height[i - Width] : h);
                // Preserve the three signed components. The fourth byte
                // records the travelling face of the wave. A crest with
                // little velocity fades into a softer surface reflection.
                float lift = Mathf.Max(0, h - _previous[i]);
                float crest = Mathf.Max(0, h) * .57f + lift * 1.68f;
                crest += (Mathf.Abs(dx) + Mathf.Abs(dy)) * .13f;
                byte foam = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(crest * (w == 1 ? 3.9f : 3.6f)));
                _pixels[i] = new Color32(Signed(dx), Signed(dy), Signed(h), foam);
            }
            _sheet.SetPixelData(_pixels, 0); _sheet.Apply(false, false);
            Shader.SetGlobalTexture(SheetId, _sheet);
            Uploads++;
        }

        internal void Tick(float dt, float x, float y)
        {
            if (_time <= 0 && _pending == 0) return;
            if (!Finite(dt + x + y) || dt < 0 || dt > .35f) { Clear(); return; }
            _remainder = Mathf.Min(3.00001f * Interval, _remainder + dt);
            if (_remainder < Interval) return;
            if (!_sheet) Allocate();
            Follow(x, y);
            _time -= Interval * Mathf.Floor(_remainder / Interval);
            for (int i = 0; i < _pending; i++)
            {
                if (!Press(_events[i])) continue;
                _time = Lifetime;
            }
            _pending = 0;
            if (_time <= 0) { Clear(); return; }
            while (_remainder >= Interval)
            {
                Integrate(); _remainder -= Interval;
            }
            Upload();
            Shader.SetGlobalVector(BoundsId, new Vector4(_left, _top, 1f / Tiles, Mathf.Clamp01(_time * 1.8f)));
        }

        internal void Clear()
        {
            _pending = 0; _remainder = _time = 0;
            if (!_sheet || Shader.GetGlobalTexture(SheetId) != _sheet) return;
            Shader.SetGlobalVector(BoundsId, Vector4.zero);
            Shader.SetGlobalTexture(SheetId, null);
        }

        public void Dispose()
        {
            Clear();
            SurfaceFxMesh.Release(_sheet); _sheet = null;
        }
    }
}
