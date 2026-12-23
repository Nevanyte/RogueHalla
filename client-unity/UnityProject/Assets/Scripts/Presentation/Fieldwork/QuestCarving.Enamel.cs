using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Pairs each quest sign with its moving part, hinge and motion.</summary>
    internal sealed partial class QuestCarving
    {
        QuestCarving(string stand, string token, Vector3 pivot, Motion movement)
        {
            Stand = stand;
            Token = token;
            Joint = pivot;
            Movement = movement;
        }

        // The support and its moving part have independent local origins.
        // Read their fitted hinge from the same file as the two surfaces.
        static QuestCarving Enamel(FieldBook book, string key)
        {
            Motion? movement = key switch
            {
                // The parts hang, flutter, burn or steam. None of them hovers or spins.
                "the_warden" or "bounty_hunter" or "let_him_cook" or "apple" or "berries" or "elite_slayer" or
                    "tuber_eats" or "a_cruel_joke" or "feed_or_hunt" or "forager" or "rime_hunt" or "watchtowers" or
                    "whispers_in_the_brush" or "even_skeletons_get_cold" or "lost_brother" or "letters" or
                    "trade_up" => Motion.Rock,
                "hold_the_fort" or "two_banners" or "gallows_standard" or "rival_standard" or "barrow_run" or
                    "a_bone_to_pick" or "waystone" => Motion.Wave,
                "smugglers_run" or "tunnel" or "palisade" => Motion.Bell,
                "ember_walk" or "the_burning_crown" or "pilgrims_path" => Motion.Flame,
                "the_bargain" => Motion.Balance,
                "stew" or "stay_a_while" or "light_bay" => Motion.Breathe,
                "gatecrasher" => Motion.Gate,
                _ => null
            };
            if (!movement.HasValue) return null;
            var stand = "Quest stand " + key;
            var token = "Quest token " + key;
            return book.ReadQuest(key, stand, token)
                ? new QuestCarving(stand, token, book.Get(token).Pivot, movement.Value)
                : null;
        }

        // Presentation indices from QuestPresentation.RewardName. Leave the
        // equipped spell seals, including the two draughts, in the field book.
        internal static string Grant(FieldBook book, int reward)
        {
            (string id, string key) = reward switch
            {
                1 => ("award01", "Quest award Crown Power"),
                10 => ("award10", "Quest award The Bargain"),
                11 => ("award11", "Quest award Trade Up"),
                14 => ("award14", "Quest award Chef's Kiss"),
                23 => ("award23", "Quest award Feed or Hunt"),
                24 => ("award24", "Quest award Warm Coat"),
                25 => ("award25", "Quest award Breaker's Helm"),
                _ => (null, null)
            };
            return id != null && book.ReadQuest(id, key) ? key : null;
        }
    }
}
