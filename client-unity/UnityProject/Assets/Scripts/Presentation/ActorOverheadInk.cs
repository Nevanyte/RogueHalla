using TMPro;
using UnityEngine;
using Roguehalla.Net;
using Roguehalla.Net.Ui;

namespace Roguehalla.Client
{
    /// <summary>Shared, presentation-only ink for the existing actor overhead elements.</summary>
    internal static class ActorOverheadInk
    {
        static Sprite _track, _fill, _seal;

        /// <summary>A dry, rounded ink stamp behind the same public weapon and stat identities.</summary>
        internal static Sprite Back(bool sculpted)
        {
            if (!sculpted) return ShowcaseSprites.Get("bar");
            if (_seal != null) return _seal;
            const int n = 80;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, true)
            {
                name = "Actor ink / stamp pixels", hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + .5f) / (n * .5f) - 1f, dy = (y + .5f) / (n * .5f) - 1f;
                float phi = Mathf.Atan2(dy, dx);
                float rim = .92f + .035f * Mathf.Sin(phi * 5f) + .018f * Mathf.Cos(phi * 14f);
                int fibre = (x * 13 + 7 * y + x * y % 23) % 11;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float coverage = Mathf.Clamp01((rim - r) * 16f + .15f * fibre);
                if (r > .80f && (x + y * 3) % 17 == 1) coverage *= .36f;
                byte tone = (byte)(235 + fibre * 2);
                pixels[y*n + x] = new Color32(tone, tone, tone, (byte)(coverage * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            _seal = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n, 0, SpriteMeshType.FullRect);
            _seal.name = "Actor ink / stamp";
            _seal.hideFlags = HideFlags.HideAndDontSave;
            return _seal;
        }

        // The bounty keeps its crown, number and weight cue on a single line.
        // Badge centres stay on the original 18 px columns.
        internal static void Fit(ref OverheadElement e, bool bounty)
        {
            switch (e.Kind)
            {
                case OverheadKind.BountyCrown:
                    e.X = -14f; e.Y = 59f; e.W *= .68f; e.H = 12f;
                    break;
                case OverheadKind.BountyNumber:
                    e.X = 7f; e.Y = 59f; e.W = 25f; e.H = 12f;
                    break;
                case OverheadKind.SecondaryWeapon:
                case OverheadKind.StatMark:
                    e.Y = bounty ? 74f : 58f; e.W = e.H = 13.75f;
                    break;
            }
        }
        static Material _dark, _pale;
        static TMP_FontAsset _darkFont, _paleFont;
        static readonly Sprite[] StatUnits = new Sprite[9];

        /// <summary>Use a shared distance-field material so actor labels retain their original batching.</summary>
        internal static Material NameMaterial(TMP_FontAsset font, bool pale)
        {
            if (pale && _pale != null && _paleFont == font) return _pale;
            if (!pale && _dark != null && _darkFont == font) return _dark;
            var mat = new Material(OverheadIndicators.OutlinedMaterial(font, pale))
            {
                name = pale ? "Actor ink / pale ground" : "Actor ink / dark ground",
                hideFlags = HideFlags.HideAndDontSave
            };
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, .14f);
            if (mat.HasProperty("_FaceDilate")) mat.SetFloat("_FaceDilate", .045f);
            if (pale) { _pale = mat; _paleFont = font; }
            else { _dark = mat; _darkFont = font; }
            return mat;
        }

        /// <summary>Reapply only the name material when the sculpture mode changes.</summary>
        internal static Material LabelMaterial(TMP_FontAsset font, bool pale, bool sculpted)
            => sculpted ? NameMaterial(font, pale) : OverheadIndicators.OutlinedMaterial(font, pale);

        /// <summary>Replace the existing unit-square bar sprites without changing their bounds or layout.</summary>
        internal static void Bars(SpriteRenderer track, SpriteRenderer health, SpriteRenderer barrier, bool sculpted)
        {
            Sprite back = sculpted ? (_track != null ? _track : (_track = Bar(true))) : ShowcaseSprites.Get("bar");
            Sprite fill = sculpted ? (_fill != null ? _fill : (_fill = Bar(false))) : back;
            if (track.sprite != back) track.sprite = back;
            if (health.sprite != fill) health.sprite = fill;
            if (barrier.sprite != fill) barrier.sprite = fill;
        }

        static Sprite Bar(bool track)
        {
            const int n = 128;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                name = track ? "Actor ink / trough pixels" : "Actor ink / pigment pixels",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // Tiny worn tips leave the measured rectangular bar almost entirely filled.
                int tip = Mathf.Min(x, n - 1 - x);
                int rim = Mathf.Min(y, n - 1 - y);
                bool cut = tip < 2 && rim < (2 - tip) * 7;
                int tooth = (x * 37 + y * 17 + x * y % 29) % 19;
                // Broad, quiet pigment washes survive the very shallow on-screen bar.
                // RGB only. The original alpha mask and all renderer tints remain intact.
                float flow = y + x * .105f - 3f * Mathf.Sin(x * .061f);
                float wash = Mathf.Clamp01(1f - Mathf.Abs(flow - 112f) / 13f);
                float dry = Mathf.Clamp01(1f - Mathf.Abs(flow - 27f) / 8f);
                float fibre = .65f + .35f * Mathf.Sin(x * .13f + y * .31f);
                int value = track ? 220 : 239;
                value += Mathf.RoundToInt((track ? 8f : 12f) * wash * fibre);
                value -= Mathf.RoundToInt((track ? 5f : 8f) * dry * fibre);
                if (!track && rim < 13) value = 66 + tooth;
                byte v = (byte)Mathf.Clamp(value, 0, 255);
                pixels[y * n + x] = new Color32(v, v, v, cut ? (byte)0 : (byte)255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n, 0, SpriteMeshType.FullRect);
            sprite.name = track ? "Actor ink / trough" : "Actor ink / pigment";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        /// <summary>Return an existing HUD stat identity with unit bounds for the overhead renderer.</summary>
        internal static Sprite Stat(StatKey key)
        {
            int index = key switch
            {
                StatKey.Ad => 0, StatKey.Ap => 1, StatKey.Damage => 2, StatKey.AttackSpeed => 3,
                StatKey.Leech => 4, StatKey.Health => 5, StatKey.Armor => 6, StatKey.Mr => 7,
                StatKey.Speed => 8, _ => -1
            };
            if (index < 0) return null;
            if (StatUnits[index] != null) return StatUnits[index];
            var source = InkHudArt.Stat(index);
            if (source == null) return null;
            var sprite = Sprite.Create(source.texture, source.rect, new Vector2(.5f, .5f),
                source.rect.width, 0, SpriteMeshType.FullRect);
            sprite.name = "Actor ink / stat " + key;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return StatUnits[index] = sprite;
        }
    }
}
