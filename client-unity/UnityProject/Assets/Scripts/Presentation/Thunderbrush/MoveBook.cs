namespace Roguehalla.Client
{
    /// <summary>Presentation names only. The numeric values never go over the wire.</summary>
    public enum InkMove
    {
        None,
        Sword, Bow, Wand, Shield, Axe, Fists,
        Arrow, Orb, Hit, Critical, Glance, Block, Stagger, Heal, Fall,
        Burn, Disease, Backlash, Mark, Bleed, Shatter, Absolve, Unbind,
        Freeze, IceWall, Swarm, Trial, Blaze, LastStand,
        WardensCage, Hook, ShoulderCharge, Tornado, Turret, RebirthEgg, Warhorn,
        Smite, SpellShield, ForgetMeNotSeed, SwapStick, LanternWard, Cleanse,
        ScoutFalcon, Stasis, Bolas, WallBuster, BlindRage, StillMind,
        CrownPower, TheBargain, TradeUp, ChefsKiss, FeedOrHuntDamage, WarmCoat, BreakersHelm,
        WindEmblem, Potion, Smuggler, Fort, Bounty
    }

    public static class MoveBook
    {
        public static InkMove Weapon(byte id) => id < 6 ? (InkMove)((int)InkMove.Sword + id) : InkMove.None;

        public static InkMove Wish(byte id, bool wall) => id switch
        {
            0 => wall ? InkMove.IceWall : InkMove.Freeze,
            1 => InkMove.Swarm,
            2 => InkMove.Trial,
            3 => InkMove.Blaze,
            4 => InkMove.LastStand,
            _ => InkMove.None
        };

        public static InkMove Signature(byte id) => id switch
        {
            1 => InkMove.Burn, 2 => InkMove.Disease, 3 => InkMove.Backlash,
            4 => InkMove.Mark, 5 => InkMove.Bleed,
            16 => InkMove.Shatter, 17 => InkMove.Disease, 18 => InkMove.Mark,
            19 => InkMove.Burn, 20 => InkMove.Absolve,
            _ => InkMove.None
        };

        // Only complete, reliable owner notices from rewards/casts.rs and inventory.rs.
        // Nothing here can grant an item, predict success or locate another player.
        public static InkMove OwnerNotice(string notice) => notice switch
        {
            "Used Warden's Cage" => InkMove.WardensCage,
            "Used Hook" => InkMove.Hook,
            "Used Shoulder Charge" => InkMove.ShoulderCharge,
            "Used Tornado" => InkMove.Tornado,
            "Used Turret" => InkMove.Turret,
            "Used Rebirth Egg" => InkMove.RebirthEgg,
            "Used Warhorn" => InkMove.Warhorn,
            "Used Smite" => InkMove.Smite,
            "Used Spell Shield" => InkMove.SpellShield,
            "Seed planted. Cast it again to return." => InkMove.ForgetMeNotSeed,
            "Used Forget-Me-Not Seed" => InkMove.ForgetMeNotSeed,
            "Used Swap-Stick" => InkMove.SwapStick,
            "Used Lantern Ward" => InkMove.LanternWard,
            "Used Cleanse" => InkMove.Cleanse,
            "Used Scout Falcon" => InkMove.ScoutFalcon,
            "Used Stasis" => InkMove.Stasis,
            "Used Bolas" => InkMove.Bolas,
            "Used WallBuster" => InkMove.WallBuster,
            "Used BlindRage" => InkMove.BlindRage,
            "Used StillMind" => InkMove.StillMind,
            "Reward received: Crown Power" => InkMove.CrownPower,
            "Reward received: The Bargain" => InkMove.TheBargain,
            "Reward received: Trade Up" => InkMove.TradeUp,
            "Reward received: Chef's Kiss" => InkMove.ChefsKiss,
            "Reward received: Feed or Hunt" => InkMove.FeedOrHuntDamage,
            "Reward received: Warm Coat" => InkMove.WarmCoat,
            "Reward received: Breaker's Helm" => InkMove.BreakersHelm,
            _ => InkMove.None
        };

        // Only for one-shot drawings. Live fields, trajectories and windups always use their own clock.
        public static float Seconds(InkMove move) => move switch
        {
            InkMove.None => 0f,
            InkMove.Fists => .155f,
            InkMove.Bow => .18f,
            InkMove.Sword => .205f,
            InkMove.Wand => .26f,
            InkMove.Shield => .22f,
            InkMove.Axe => .28f,
            InkMove.Hit => .235f,
            InkMove.Critical => .34f,
            InkMove.Glance => .17f,
            InkMove.Block => .285f,
            InkMove.Stagger => .32f,
            InkMove.Heal => .58f,
            InkMove.Fall => .64f,
            InkMove.Burn or InkMove.Disease or InkMove.Backlash or InkMove.Mark or InkMove.Bleed => .37f,
            InkMove.Shatter or InkMove.Unbind or InkMove.Absolve => .44f,
            InkMove.Trial => .65f,
            InkMove.LastStand => .85f,
            InkMove.Blaze => .70f,
            InkMove.Freeze or InkMove.IceWall or InkMove.Swarm => .60f,
            InkMove.Hook or InkMove.ShoulderCharge or InkMove.Bolas or InkMove.SwapStick => .48f,
            InkMove.Cleanse or InkMove.Warhorn or InkMove.StillMind => .72f,
            _ => .60f
        };
    }
}
