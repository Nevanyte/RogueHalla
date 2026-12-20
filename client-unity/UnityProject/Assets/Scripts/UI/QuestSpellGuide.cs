namespace Roguehalla.Client
{
    /// <summary>Optional casting tips for equipped board spells. Only the server checks the cursor and resolves casts.</summary>
    internal static class QuestSpellGuide
    {
        // The equipped ID follows rewards/awards.rs, just like QuestPresentation.RewardName.
        internal static string For(byte award)
        {
            switch (award)
            {
                case 0: return "Aim at open ground to raise a cage.";
                case 2: return "Aim to pull the first enemy you hit.";
                case 3: return "Aim to dash and shove an enemy.";
                case 4: return "Aim at open ground to pull foes in.";
                case 5: return "Aim at nearby open ground in sight.";
                case 6: return "Plant here, far from the Coliseum, with 4+ players alive.";
                case 7: return "Taunt nearby enemies in sight.";
                case 8: return "Point at a nearby mob to strike it.";
                case 9: return "Block the next spell to regain a charge.";
                case 12: return "Plant here. Cast again to return.";
                case 13: return "Point at a nearby player with a different weapon.";
                case 15: return "Aim at nearby open ground to reveal foes.";
                case 16: return "Break a stun, root, pull or taunt.";
                case 17: return "Aim along the path you want to scout.";
                case 18: return "Freeze yourself to avoid damage for 2.5s.";
                case 19: return "Aim to root the first enemy you hit.";
                case 20: return "Aim at a nearby breakable wall.";
                case 21: return "Cast to attack faster for 6s.";
                case 22: return "Clear and resist stuns and roots for 3s.";
                default: return "";
            }
        }
    }
}
