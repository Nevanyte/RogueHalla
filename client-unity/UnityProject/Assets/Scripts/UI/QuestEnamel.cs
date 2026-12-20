using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>The offer and journal use the same 3D motifs as the sites.</summary>
    internal static class QuestEnamel
    {
        const int Tile = 64, Columns = 8;
        static Texture2D _sheet;
        static readonly Sprite[] Marks = new Sprite[25];

        internal static Sprite Illustration(string id)
        {
            int i = id switch
            {
                "the_warden" => 0,
                "hold_the_fort" => 1,
                "bounty_hunter" => 2,
                "smugglers_run" => 3,
                "two_banners" => 4,
                "ember_walk" => 5,
                "the_burning_crown" => 6,
                "let_him_cook" => 7,
                "elite_slayer" => 8,
                "tuber_eats" => 9,
                "barrow_run" => 10,
                "the_bargain" => 11,
                "a_cruel_joke" => 12,
                "a_bone_to_pick" => 13,
                "feed_or_hunt" => 14,
                "rime_hunt" => 15,
                "watchtowers" => 16,
                "whispers_in_the_brush" => 17,
                "even_skeletons_get_cold" => 18,
                "lost_brother" => 19,
                "pilgrims_path" => 20,
                "gatecrasher" => 21,
                "letters" => 22,
                "stay_a_while" => 23,
                "trade_up" => 24,
                _ => -1
            };
            if (i < 0) return null;
            if (Marks[i]) return Marks[i];
            if (!_sheet) _sheet = Resources.Load<Texture2D>("QuestArt/Illustrations");
            if (!_sheet) return PaperHallArt.Quest(id);

            // Top to bottom in the painted sheet, bottom to top in Unity.
            var rect = new Rect(i % Columns * Tile, _sheet.height - (i / Columns + 1) * Tile, Tile, Tile);
            var mark = Sprite.Create(_sheet, rect, new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
            mark.name = "G.quest." + id.Replace('_', '.');
            mark.hideFlags = HideFlags.HideAndDontSave;
            return Marks[i] = mark;
        }
    }
}
