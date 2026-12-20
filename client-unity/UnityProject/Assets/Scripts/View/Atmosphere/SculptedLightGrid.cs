using System;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>
    /// Builds a bounded, world-aligned presentation light list. Each cell holds
    /// up to eight existing light indices. Full cells may evaluate the original
    /// bounded field to avoid a visible jump as lights exchange rank.
    /// </summary>
    internal static class SculptedLightGrid
    {
        const int Side = 32, Capacity = 8;
        static readonly byte[] Codes = new byte[Side * Side * Capacity];
        static readonly float[] Scores = new float[Side * Side * Capacity];
        static Texture2D _texture;
        static readonly byte[] Sent = new byte[Side * Side * Capacity];
        internal static int Uploads { get; private set; }
        internal static int OverflowOffers { get; private set; }
        internal static int DenseCells { get; private set; }
        static readonly int GridId = Shader.PropertyToID("_RhSculptGrid");
        static readonly int InfoId = Shader.PropertyToID("_RhSculptGridInfo");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            if (_texture != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(_texture);
                else UnityEngine.Object.DestroyImmediate(_texture);
            }
            _texture = null;
            Shader.SetGlobalTexture(GridId, null);
            Array.Clear(Sent, 0, Sent.Length);
            Uploads = 0;
            OverflowOffers = 0;
            DenseCells = 0;
            Shader.SetGlobalVector(InfoId, Vector4.zero);
        }

        /// <summary>Rebuild after the existing light list has been sorted and before drawing.</summary>
        internal static void Update(Vector4[] positions, Vector4[] colours, int count,
                                    bool hasView, float viewX, float viewY, float halfW, float halfH)
        {
            OverflowOffers = 0;
            DenseCells = 0;
            if (!hasView || count <= 0 || !Bootstrap.UseSculpture)
            {
                Shader.SetGlobalVector(InfoId, Vector4.zero);
                return;
            }
            bool created = _texture == null;
            if (created)
            {
                _texture = new Texture2D(Side * 2, Side, TextureFormat.RGBA32, false, true)
                {
                    name = "Sculpted light lists", filterMode = FilterMode.Point,
                    hideFlags = HideFlags.HideAndDontSave,
                    wrapMode = TextureWrapMode.Clamp
                };
                Shader.SetGlobalTexture(GridId, _texture);
            }
            Array.Clear(Codes, 0, Codes.Length);
            Array.Clear(Scores, 0, Scores.Length);
            // Fit the view and a margin, aligned to a stable world lattice.
            float cell = Mathf.Max(1f, Mathf.Ceil((Mathf.Max(halfW, halfH) + 2f) / 15f));
            float ox = Mathf.Floor(viewX / cell) * cell - 16f * cell;
            float oy = Mathf.Floor(viewY / cell) * cell - 16f * cell;
            int limit = Mathf.Min(LocalLightField.Max, count);
            int filled = 0;
            for (int i = 0; i < limit; ++i)
            {
                Vector4 p = positions[i], c = colours[i];
                float radius = p.w;
                if (radius <= .01f) continue;
                float power = Mathf.Max(c.x, Mathf.Max(c.y, c.z));
                if (power <= 0f) continue;
                int x0 = Mathf.Max(0, Mathf.FloorToInt((p.x - radius - ox) / cell));
                int x1 = Mathf.Min(Side - 1, Mathf.FloorToInt((p.x + radius - ox) / cell));
                int y0 = Mathf.Max(0, Mathf.FloorToInt((p.y - radius / .78f - oy) / cell));
                int y1 = Mathf.Min(Side - 1, Mathf.FloorToInt((p.y + radius / .78f - oy) / cell));
                for (int y = y0; y <= y1; ++y)
                for (int x = x0; x <= x1; ++x)
                {
                    // Rank by maximum possible influence anywhere in this cell.
                    float dx = Mathf.Max(0f, Mathf.Abs(p.x - (ox + (x + .5f) * cell)) - cell * .5f);
                    float dy = Mathf.Max(0f, Mathf.Abs(p.y - (oy + (y + .5f) * cell)) - cell * .5f) * .78f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist >= radius) continue;
                    float a = Mathf.Clamp01((1f - dist / radius) * 1.3f);
                    float score = power * a * a * (3f - 2f * a);
                    if (score <= 0f) continue;
                    int start = (y * Side + x) * Capacity, slot = 0;
                    // Stable tie order follows the existing sorted light list.
                    while (slot < Capacity && Scores[start + slot] >= score) slot++;
                    if (slot == Capacity) { OverflowOffers++; continue; }
                    if (Codes[start + Capacity - 1] != 0) OverflowOffers++;
                    else if (Codes[start + Capacity - 2] != 0) filled++;
                    for (int j = Capacity - 1; j > slot; --j)
                    {
                        Codes[start + j] = Codes[start + j - 1];
                        Scores[start + j] = Scores[start + j - 1];
                    }
                    Codes[start + slot] = (byte)(i + 1);
                    Scores[start + slot] = score;
                }
            }
            // Colours and flicker live in the original uniform arrays. A stationary
            // assignment needs no upload, even when the fire changes intensity.
            bool dirty = created;
            for (int i = 0; !dirty && i < Sent.Length; i++) dirty = Sent[i] != Codes[i];
            if (dirty)
            {
                Array.Copy(Codes, Sent, Sent.Length);
                _texture.SetPixelData(Codes, 0);
                _texture.Apply(false, false);
                Uploads++;
            }
            // When every affected cell fits, the regular eight indices suffice.
            // Otherwise the shader tests the original light field only in
            // full cells. Keep the existing two point-sampled RGBA texels.
            bool dense = OverflowOffers > 0;
            DenseCells = dense ? filled : 0;
            Shader.SetGlobalVector(InfoId, new Vector4(ox, oy, 1f / cell, dense ? limit : 1f));
        }
    }
}
