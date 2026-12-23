using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Projects a visible posed actor onto the ground under nearby lamps.</summary>
    internal sealed partial class SculptedActor
    {
        internal void CastAtLamps(LampInk ink)
        {
            if (HasCaster)
                _projectedShadow?.CastAtLamps(ink, Root.position, _opacity * _hidden * _softFade);
        }
    }

    /// <summary>
    /// Project visible, posed body parts away from each nearby point light.
    /// Receivers are the ground plane. Each slot keeps its own occlusion so
    /// a second lamp still illuminates the first lamp's shadow.
    /// </summary>
    internal sealed class LampInk
    {
        const int Size = LightShadowAtlas.Size, Slots = LightShadowAtlas.Slots;
        const int Stride = Size * Slots, Budget = 12;
        const float Squash = ArenaView.GroundSquash;
        readonly Vector4[] _lamp = new Vector4[Slots];
        readonly float[] _intensity = new float[Slots];
        readonly Vector2[] _dots = new Vector2[ProjectedShadowForms.MaxCorners];
        readonly byte[] _shade = new byte[Stride * Size];
        readonly byte[] _packed = new byte[Stride * Size * 2];
        readonly ProjectedInkMask _brush = new ProjectedInkMask();
        Texture2D _texture;
        byte[] _walls;
        int _touched;
        internal int Casts { get; private set; }
        internal bool Full => Casts >= Budget;

        internal bool Begin(LightShadowAtlas atlas, byte[] walls)
        {
            Casts = 0;
            _touched = 0;
            _walls = walls;
            System.Array.Clear(_intensity, 0, Slots);
            bool found = false;
            for (int i = 0; i < LocalLightField.Count; i++)
            {
                Vector4 colour = LocalLightField.ColorAt(i);
                // Same fractional cookie code as SculptedLight.hlsl.
                int slot = Mathf.RoundToInt((colour.w - Mathf.Floor(colour.w)) * 20f) - 1;
                Vector4 p = LocalLightField.PositionAt(i);
                if (!atlas.Matches(slot, p) || p.z <= .01f || p.z >= p.w) continue;
                float brightness = Mathf.Max(colour.x, Mathf.Max(colour.y, colour.z));
                if (brightness < .012f) continue;
                _lamp[slot] = p;
                _intensity[slot] = brightness;
                found = true;
            }
            if (found) System.Array.Clear(_shade, 0, _shade.Length);
            return found;
        }

        float Weight(int slot, Vector2 at)
        {
            var p = _lamp[slot];
            float x = at.x - p.x, y = at.y - p.y;
            float planar = x * x + y * y;
            float edge = 1f - (planar + p.z * p.z) / (p.w * p.w);
            if (edge <= .06f || planar < .04f) return 0;
            float scale = (.5f * Size * Squash) / p.w;
            int u = (int)(x * scale + .5f * Size), v = (int)(y * scale + .5f * Size);
            // Behind a wall there is no direct beam reaching this pose.
            float visible = _walls[v * Stride + slot * Size + u] / 255f;
            return visible * edge * edge * Mathf.InverseLerp(.04f, .3f, planar);
        }

        internal void Project(Vector3 root, ProjectedShadowForms.Piece[] parts, Transform[] bones, float opacity)
        {
            if (Full) return;
            Vector2 at = new Vector2(root.x, -root.y / Squash);
            int first = -1, second = -1;
            float best = .005f, next = .005f;
            for (int i = 0; i < Slots; i++)
            {
                if (_intensity[i] <= 0) continue;
                float score = Weight(i, at) * _intensity[i];
                if (score > best)
                {
                    second = first;
                    next = best;
                    first = i;
                    best = score;
                }
                else if (score > next) { second = i; next = score; }
            }
            if (first < 0) return;
            Draw(first, root, at, parts, bones, opacity);
            if (second >= 0 && !Full) Draw(second, root, at, parts, bones, opacity);
        }

        // Intersect the ray through the posed corner with the floor. As it
        // approaches horizontal, bound the projection outside the lit disc.
        internal static Vector2 FloorRay(Vector2 offset, float height, Vector4 lamp)
        {
            float scale = lamp.z / Mathf.Max(.0001f, lamp.z - height);
            float limit = lamp.w * 1.18f;
            float d2 = offset.sqrMagnitude;
            if (d2 * scale * scale > limit * limit) scale = limit / Mathf.Sqrt(d2);
            return offset * scale;
        }

        void Draw(int slot, Vector3 root, Vector2 at, ProjectedShadowForms.Piece[] parts,
            Transform[] bones, float opacity)
        {
            var lamp = _lamp[slot];
            byte ink = (byte)Mathf.RoundToInt(255 * opacity * Mathf.Clamp01(Weight(slot, at) * 3.5f));
            if (ink < 2) return;
            float extent = lamp.w / Squash;
            Vector2 low = new Vector2(-extent, -extent);
            Vector2 offset = at - new Vector2(lamp.x, lamp.y);
            float scale = .5f * Size / extent;
            bool drew = false;
            for (int i = 0; i < parts.Length; i++)
            {
                var bone = bones[i];
                if (!bone || !bone.gameObject.activeInHierarchy) continue;
                var points = parts[i].Points;
                var m = bone.localToWorldMatrix;
                m.m03 -= root.x; m.m13 -= root.y; m.m23 -= root.z;
                bool below = false;
                for (int j = 0; j < points.Length; j++)
                {
                    var p = ProjectedFigureShadow.Project(m.MultiplyPoint3x4(points[j]), Vector2.zero);
                    if (p.z < lamp.z) below = true;
                    _dots[j] = FloorRay(offset + new Vector2(p.x, -p.y), p.z, lamp);
                }
                if (!below) continue;
                _brush.MarkTinted(_shade, slot * Size, Stride, Size, _dots, 0, points.Length, low, scale, ink);
                drew = true;
            }
            if (!drew) return;
            _touched |= 1 << slot;
            Casts++;
        }

        internal Texture2D Upload()
        {
            if (!_texture)
                _texture = new Texture2D(Stride, Size, TextureFormat.RG16, false, true)
                {
                    name = "Wall and figure lamp shadows",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
            // Leave borders clear. A short tent filter softens the brush
            // silhouette without reading any neighbour from another lamp.
            for (int i = 0; i < _walls.Length; i++)
            {
                _packed[2 * i] = _walls[i];
                _packed[2 * i + 1] = 0;
            }
            for (int s = 0; s < Slots; s++)
            {
                if ((_touched & (1 << s)) == 0) continue;
                for (int v = 1; v < Size - 1; v++)
                {
                    int i = v * Stride + s * Size + 1;
                    for (int end = i + Size - 2; i < end; i++)
                    {
                        int a = 4 * _shade[i] + _shade[i - 1] + _shade[i + 1] + _shade[i - Stride] + _shade[i + Stride];
                        _packed[2 * i + 1] = (byte)((a + 4) >> 3);
                    }
                }
            }
            _texture.SetPixelData(_packed, 0);
            _texture.Apply(false, false);
            return _texture;
        }

        internal void Dispose()
        {
            if (!_texture) return;
            if (Application.isPlaying) Object.Destroy(_texture);
            else Object.DestroyImmediate(_texture);
            _texture = null;
        }
    }
}
