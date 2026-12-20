using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Draws the selected step, close-range bearing and public search terrain on both maps.</summary>
    public sealed partial class TacticalMapMarks
    {
        Vector2 QuestPoint => At(new Vector2((float)Direction.X, (float)Direction.Y));

        // Public terrain only. Every patch of grass has the same symbol,
        // even when it contains nothing. Only the server can reveal a token.
        Vector2[] _brushAreas;
        static Vector2[] BrushAreas(byte[] bushes, int width)
        {
            if (bushes == null || width <= 0) return System.Array.Empty<Vector2>();
            var sums = new Vector2[256];
            var tiles = new int[256];
            int count = 0;
            for (int i = 0; i < bushes.Length; i++)
            {
                int id = bushes[i];
                if (id == 0) continue;
                if (tiles[id]++ == 0) count++;
                sums[id] += new Vector2(i % width + .5f, i / width + .5f);
            }
            var result = new Vector2[count];
            int next = 0;
            for (int id = 1; id < tiles.Length; id++)
                if (tiles[id] > 0) result[next++] = sums[id] * (32f / tiles[id]);
            return result;
        }

        void DrawBrushAreas(VertexHelper vh, float scale, Color32 ink)
        {
            _brushAreas ??= BrushAreas(_map.Bushes, _map.W);
            foreach (var area in _brushAreas)
            {
                var p = At(area);
                float h = (Large ? 5f : 4f) * scale;
                for (int pass = 0; pass < 2; pass++)
                {
                    float stroke = (pass == 0 ? 4 : 2) * scale;
                    Color32 tint = pass == 0 ? ink : (Color32)QuestInk.Progress;
                    for (int i = -1; i <= 1; i++)
                        LineAA(vh, p + new Vector2(i * .35f, -.75f) * h,
                            p + new Vector2(i, i == 0 ? 1 : .55f) * h, stroke, tint);
                }
            }
        }

        bool UnderQuestPin(Vector2 centre, float size)
        {
            if (!Direction.HasPoint) return false;
            float radius = (Large ? 13 : 11) + size * .35f;
            return (centre - QuestPoint).sqrMagnitude < radius * radius;
        }

        void DrawQuestPin(VertexHelper vh, float scale, Color32 ink)
        {
            if (!Direction.HasPoint) return;
            Vector2 p = QuestPoint;
            if (!rectTransform.rect.Contains(p)) return;
            Color32 gold = QuestInk.Reward, jade = QuestInk.Progress;
            if (_self.HasValue)
            {
                var here = At(_self.Value);
                var delta = p - here;
                float distance = delta.magnitude;
                bool close = distance < 26 * scale;
                // Less than one icon apart, use the player's rim as a compass.
                // The centre and its position must remain unambiguous.
                if (close)
                {
                    Glyph(vh, here, 36 * scale, MapGlyph.Ring, ink);
                    Glyph(vh, here, 32 * scale, MapGlyph.Ring, gold);
                    if ((new Vector2((float)Direction.X, (float)Direction.Y) - _self.Value).sqrMagnitude < 32 * 32)
                    {
                        foreach (var side in Cardinal)
                            Marker(vh, here + side * (15 * scale), 6 * scale, MapGlyph.Diamond, jade, ink);
                        return;
                    }
                    // Keep the precise click location as soon as a small
                    // diamond will fit clear of the player's blue centre.
                    if (distance >= 12 * scale)
                    {
                        Marker(vh, p, 10 * scale, MapGlyph.Diamond, jade, ink);
                        return;
                    }
                }
                // A short bearing at the player's edge, never a path through walls.
                if (close || distance > 40 * scale)
                {
                    var dir = delta.normalized;
                    var tip = here + dir * (21 * scale);
                    var side = new Vector2(-dir.y, dir.x) * (5 * scale);
                    var tail = tip - dir * (6 * scale);
                    LineAA(vh, tail + side, tip, 5 * scale, ink);
                    LineAA(vh, tail - side, tip, 5 * scale, ink);
                    LineAA(vh, tail + side, tip, 2.5f * scale, jade);
                    LineAA(vh, tail - side, tip, 2.5f * scale, jade);
                }
                if (close) return;
            }
            // A target can itself be a visible combatant. Frame the contact
            // without painting over the faction or bounty mark.
            for (int i = 0; i < _actors.Count; i++)
            {
                var actor = _actors[i];
                if (actor.Id == _selfId || (At(new Vector2(actor.X, actor.Y)) - p).sqrMagnitude > 64 * scale * scale) continue;
                Marker(vh, p, 27 * scale, MapGlyph.Ring, gold, ink);
                Marker(vh, p + Vector2.up * (13 * scale), 9 * scale, MapGlyph.Diamond, jade, ink);
                return;
            }
            Glyph(vh, p, 25 * scale, MapGlyph.Disc, ink);
            Glyph(vh, p, 22 * scale, MapGlyph.Ring, gold);
            Glyph(vh, p, 14 * scale, MapGlyph.Diamond, jade);
        }

        static readonly Vector2[] Cardinal = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
    }
}
