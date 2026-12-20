using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>A dry, short stroke on the reserved lower edge. The image belongs to
    /// the panel and has no interaction with its contents or network lifetime.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    internal sealed class LobbyBrush : MonoBehaviour
    {
        const int W = 192, H = 14;
        Image _stroke;
        Texture2D _paper;
        Sprite _ink;
        float _drawn = -1f;

        internal static LobbyBrush Mount(RectTransform wash)
        {
            var strip = HudUi.Inset(wash, "OpeningStroke", 0, 0, 0, 0);
            strip.anchorMin = new Vector2(.51f, 0f);
            strip.anchorMax = new Vector2(.97f, 0f);
            strip.offsetMin = new Vector2(0, 1);
            strip.offsetMax = new Vector2(0, 10);
            var layer = strip.gameObject.AddComponent<LobbyBrush>();
            layer._stroke = strip.gameObject.AddComponent<Image>();
            layer._stroke.raycastTarget = false;
            layer._stroke.enabled = false;
            return layer;
        }

        void Charge()
        {
            _paper = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = "Gold brush and vermilion knot", hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++) pixels[y * W + x] = Press(x, y);
            _paper.SetPixels32(pixels);
            _paper.Apply(false, true);
            _ink = Sprite.Create(_paper, new Rect(0, 0, W, H), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            _ink.hideFlags = HideFlags.HideAndDontSave;
            _stroke.sprite = _ink;
            _stroke.type = Image.Type.Filled;
            _stroke.fillMethod = Image.FillMethod.Horizontal;
            _stroke.fillOrigin = (int)Image.OriginHorizontal.Left;
            _stroke.enabled = true;
        }

        static Color32 Press(int x, int y)
        {
            int u = x - 180, v = y - 7;
            int d = Mathf.Abs(u) + Mathf.Abs(v);
            if (d < 8)
            {
                if (d <= 2 || d == 7) return new Color32(254, 214, 127, 255);
                return new Color32(216, 59, 38, 255);
            }
            if (x > 169) return default;
            float t = x / 170f;
            float line = Mathf.Abs(y - (3.8f + 3.7f * t + .56f * Mathf.Sin(.105f * x)));
            bool broken = (x * 37 + y * 13) % 113 < 12;
            if (line > .62f + 1.82f * t || broken && line > .6f)
            {
                if (x < 41 || x > 150 || broken || y != 2 + x / 63) return default;
                return new Color32(224, 162, 72, 136);
            }
            return line > .85f ? new Color32(201, 125, 53, 219) : new Color32(255, 221, 140, 244);
        }

        internal void Draw(float age, bool quiet)
        {
            float t = quiet ? 1f : Mathf.Clamp01(age / .36f);
            if (!_stroke || t == _drawn) return;
            if (!_ink) Charge();
            _drawn = t;
            _stroke.fillAmount = 1 - (1 - t) * (1 - t);
        }

        void OnDestroy() { Dispose(); }

        internal void Dispose()
        {
            if (_stroke) _stroke.enabled = false;
            SculptureCache.Free(_ink);
            SculptureCache.Free(_paper);
            _ink = null;
            _paper = null;
        }
    }
}
