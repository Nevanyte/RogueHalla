using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Resolve only the icon attached to a known UI choice. Unknown values retain the native fallback.</summary>
    public static partial class PaperHallArt
    {
        public static Sprite Launch(LaunchIcon value) => value switch
        {
            LaunchIcon.Shop => Get("launch:Shop", true),
            LaunchIcon.Wardrobe => Get("launch:Wardrobe", true),
            LaunchIcon.Titles => Get("launch:Titles", true),
            LaunchIcon.Achievements => Get("launch:Achievements", true),
            LaunchIcon.Leaderboard => Get("launch:Leaderboard", true),
            LaunchIcon.Counters => Get("launch:Counters", true),
            LaunchIcon.Training => Get("launch:Training", true),
            LaunchIcon.Profile => Get("launch:Profile", true),
            LaunchIcon.Guide => Get("launch:Guide", true),
            LaunchIcon.Resume => Get("launch:Resume", true),
            LaunchIcon.Arena => Get("launch:Arena", true),
            LaunchIcon.Key => Get("launch:Key", true),
            LaunchIcon.Play => Get("launch:Play", true),
            LaunchIcon.Check => Get("launch:Check", true),
            _ => null
        };

        public static Sprite Mythic(MythicGlyph value) => value switch
        {
            MythicGlyph.Sword => Get("G.icon.weapon.sword", true),
            MythicGlyph.Shield => Get("G.icon.weapon.shield", true),
            MythicGlyph.Axe => Get("G.icon.weapon.axe", true),
            MythicGlyph.Bow => Get("G.icon.weapon.bow", true),
            MythicGlyph.Wand => Get("G.icon.weapon.wand", true),
            MythicGlyph.Potion => Get("G.icon.world.potion", true),
            MythicGlyph.Wish => Get("G.icon.wish.generic", true),
            MythicGlyph.Health => Get("G.icon.stat.health", true),
            MythicGlyph.Armor => Get("G.icon.stat.armor", true),
            MythicGlyph.Speed => Get("G.icon.stat.speed", true),
            MythicGlyph.Map => Get("G.icon.world.map", true),
            MythicGlyph.Cards => Get("paper:plate.cardback", true),
            _ => null
        };

        public static Sprite Hud(HudActionGlyph value) => value switch
        {
            HudActionGlyph.Help => Get("paper:control.help", true),
            HudActionGlyph.Settings => Get("paper:control.settings", true),
            HudActionGlyph.Leave => Get("paper:control.exit", true),
            HudActionGlyph.Pickup => Get("paper:control.pickup", true),
            HudActionGlyph.Fullscreen => Get("paper:control.fullscreen", true),
            _ => null
        };

        public static Sprite Map(MapGlyph value) => value switch
        {
            MapGlyph.Disc => Get("paper:map.disc", true),
            MapGlyph.Ring => Get("paper:map.ring", true),
            MapGlyph.Diamond => Get("paper:map.diamond", true),
            MapGlyph.Triangle => Get("paper:map.triangle", true),
            MapGlyph.Plus => Get("paper:map.plus", true),
            MapGlyph.Asterisk => Get("paper:map.asterisk", true),
            MapGlyph.Square => Get("paper:map.square", true),
            MapGlyph.SquareRing => Get("paper:map.squarering", true),
            MapGlyph.Cross => Get("paper:map.cross", true),
            MapGlyph.Trefoil => Get("paper:map.trefoil", true),
            MapGlyph.Line => Get("paper:map.line", true),
            MapGlyph.DiamondRing => Get("paper:map.diamondring", true),
            _ => null
        };

        public static Sprite Weapon(WeaponId value) => value switch
        {
            WeaponId.Sword => Get("G.icon.weapon.sword", true),
            WeaponId.Bow => Get("G.icon.weapon.bow", true),
            WeaponId.Wand => Get("G.icon.weapon.wand", true),
            WeaponId.Shield => Get("G.icon.weapon.shield", true),
            WeaponId.Axe => Get("G.icon.weapon.axe", true),
            WeaponId.Fists => Get("G.icon.weapon.fists", true),
            _ => null
        };

        public static Sprite Ability(AbilityId value) => value switch
        {
            AbilityId.Freeze => Get("G.icon.wish.freeze", true),
            AbilityId.Swarm => Get("G.icon.wish.swarm", true),
            AbilityId.Trial => Get("G.icon.wish.trial", true),
            AbilityId.Blaze => Get("G.icon.wish.blaze", true),
            AbilityId.LastStand => Get("G.icon.wish.last.stand", true),
            _ => null
        };

        public static Sprite Boost(BoostId value)
        {
            if (Bootstrap.UseSculpture)
            {
                var mark = InkHudArt.Boost(value);
                if (mark) return mark;
            }
            return PaperBoost(value);
        }

        static Sprite PaperBoost(BoostId value) => value switch
        {
            BoostId.Ad => Get("G.icon.stat.ad", true),
            BoostId.Ap => Get("G.icon.stat.ap", true),
            BoostId.Armor => Get("G.icon.stat.armor", true),
            BoostId.MaxHp => Get("G.icon.stat.health", true),
            BoostId.AttackSpeed => Get("G.icon.stat.attackspeed", true),
            BoostId.MoveSpeed => Get("G.icon.stat.speed", true),
            BoostId.Lifesteal => Get("G.icon.stat.leech", true),
            BoostId.Shield => Get("G.icon.stat.shield", true),
            _ => null
        };

        public static Sprite Status(StatusKind value) => value switch
        {
            StatusKind.Root => Get("D.status.root", true),
            StatusKind.Zoned => Get("D.status.zoned", true),
            StatusKind.Casting => Get("D.status.casting", true),
            StatusKind.LastStand => Get("D.status.laststand", true),
            StatusKind.Untargetable => Get("D.status.untargetable", true),
            StatusKind.Haste => Get("D.status.haste", true),
            StatusKind.Slow => Get("D.status.slowmove", true),
            StatusKind.Dot => Get("D.status.dot", true),
            StatusKind.Stun => Get("D.status.stun", true),
            StatusKind.Silence => Get("D.status.silence", true),
            StatusKind.AttackSlow => Get("D.status.slowattack", true),
            StatusKind.AntiHeal => Get("D.status.antiheal", true),
            _ => null
        };

        public static Sprite Trophy(TrophyStatKey value)
        {
            if (Bootstrap.UseSculpture)
            {
                var mark = InkHudArt.Trophy(value);
                if (mark) return mark;
            }
            return PaperTrophy(value);
        }

        static Sprite PaperTrophy(TrophyStatKey value) => value switch
        {
            TrophyStatKey.Ad => Get("G.icon.stat.ad", true),
            TrophyStatKey.Ap => Get("G.icon.stat.ap", true),
            TrophyStatKey.Damage => Get("G.icon.stat.damage", true),
            TrophyStatKey.Health => Get("G.icon.stat.health", true),
            TrophyStatKey.AttackSpeed => Get("G.icon.stat.attackspeed", true),
            TrophyStatKey.Armor => Get("G.icon.stat.armor", true),
            TrophyStatKey.Mr => Get("G.icon.stat.mr", true),
            TrophyStatKey.Speed => Get("G.icon.stat.speed", true),
            TrophyStatKey.Leech => Get("G.icon.stat.leech", true),
            _ => null
        };

        public static Sprite Portrait(int faction) => faction switch
        {
            0 => Get("G.eldra.portrait"),
            1 => Get("G.varr.portrait"),
            2 => Get("G.moss.portrait"),
            3 => Get("G.torven.portrait"),
            4 => Get("G.solvi.portrait"),
            _ => null
        };

        public static Sprite Equipment(string id) => id switch
        {
            "gilded-fire" => Get("hub:gilded-fire"),
            "gilded-sentenced" => Get("hub:gilded-sentenced"),
            "gilded-plague" => Get("hub:gilded-plague"),
            "gilded-frost" => Get("hub:gilded-frost"),
            "gilded-holy" => Get("hub:gilded-holy"),
            "gilded-sword" => Get("hub:gilded-sword"),
            "gilded-axe" => Get("hub:gilded-axe"),
            "gilded-bow" => Get("hub:gilded-bow"),
            "gilded-wand" => Get("hub:gilded-wand"),
            "gilded-shield" => Get("hub:gilded-shield"),
            _ => null
        };

        static readonly string[] CardKeys =
        {
            "G.card.ad1",
            "G.card.ad2",
            "G.card.ad3",
            "G.card.ap1",
            "G.card.ap2",
            "G.card.ap3",
            "G.card.haste1",
            "G.card.haste2",
            "G.card.haste3",
            "G.card.vitality1",
            "G.card.vitality2",
            "G.card.vitality3",
            "G.card.armor1",
            "G.card.armor2",
            "G.card.armor3",
            "G.card.mr1",
            "G.card.mr2",
            "G.card.mr3",
            "G.card.leech1",
            "G.card.leech2",
            "G.card.leech3",
            "G.card.fleet1",
            "G.card.fleet2",
            "G.card.fleet3",
            "G.card.bloodthirst",
            "G.card.secondskin",
            "G.card.juggernaut",
            "G.card.spellsword",
            "G.card.bigbrain",
            "G.card.arcanetempo",
            "G.card.momentum",
            "G.card.stoneskin",
            "G.card.hearty",
            "G.card.festeringarcana",
            "G.card.rhythm",
            "G.card.heaviersentence",
            "G.card.swiftjudgment",
            "G.card.herecomestheboom",
            "G.card.machinegun",
            "G.card.glasscannon",
            "G.card.thickskull",
            "G.card.vampiricpact",
            "G.card.arcaneoverload",
            "G.card.committed",
            "G.card.slowburn",
            "G.card.fistsoffury",
            "G.card.overkill",
            "G.card.tankengine",
            "G.card.pocketsand",
            "G.card.gambler",
            "G.card.slowstarter",
            "G.card.coupdegrace",
            "G.card.biggamehunter",
            "G.card.packleader",
            "G.card.adrenaline",
            "G.card.racetozero",
            "G.card.cruelwounds",
            "G.card.thirdtimesthecharm",
            "G.card.eyeforaneye",
            "G.card.bestoffense",
            "G.card.sittingducks",
            "G.card.tunnelvision",
            "G.card.firstimpressions",
            "G.card.plantyourfeet",
            "G.card.wishfulthinking",
            "G.card.hemorrhage",
            "G.card.ironwill",
            "G.card.spikedshell",
            "G.card.gatheringstorm",
            "G.card.wellspring",
            "G.card.siphon",
            "G.card.quickdraw",
            "G.card.bountyhunter",
            "G.card.secondwind",
            "G.card.witness",
            "G.card.pestilence",
            "G.card.lastrites",
            "G.card.gallowspatience",
            "G.card.nocommutation",
            "G.card.finalverdict",
            "G.card.marksmanstally",
            "G.card.bastion",
            "G.card.calluses",
            "G.card.executionersledger",
            "G.card.eighthstrike",
            "G.card.pathfinder",
            "G.card.hazardwalker",
            "G.card.wishengine",
            "G.card.overflow",
            "G.card.corpsehoarder",
            "G.card.stoked",
            "G.card.glacier",
            "G.card.trophyhunter",
            "G.card.markedman",
        };

        public static Sprite Card(int id) => id >= 0 && id < CardKeys.Length ? Get(CardKeys[id]) : null;

        static readonly string[] RewardKeys =
        {
            "G.reward.wardenscage",
            "G.reward.crownpower",
            "G.reward.hook",
            "G.reward.shouldercharge",
            "G.reward.tornado",
            "G.reward.turret",
            "G.reward.rebirthegg",
            "G.reward.warhorn",
            "G.reward.smite",
            "G.reward.spellshield",
            "G.reward.thebargain",
            "G.reward.tradeup",
            "G.reward.forgetmenotseed",
            "G.reward.swapstick",
            "G.reward.chefskiss",
            "G.reward.lanternward",
            "G.reward.cleanse",
            "G.reward.scoutfalcon",
            "G.reward.stasis",
            "G.reward.bolas",
            "G.reward.wallbuster",
            "G.reward.blindrage",
            "G.reward.stillmind",
            "G.reward.feedorhuntdamage",
            "G.reward.warmcoat",
            "G.reward.breakershelm",
        };

        public static Sprite QuestReward(byte id) => id < RewardKeys.Length ? Get(RewardKeys[id]) : null;

        public static Sprite Quest(string definition) => definition switch
        {
            "the_warden" => Get("G.quest.the.warden"),
            "hold_the_fort" => Get("G.quest.hold.the.fort"),
            "bounty_hunter" => Get("G.quest.bounty.hunter"),
            "smugglers_run" => Get("G.quest.smugglers.run"),
            "two_banners" => Get("G.quest.two.banners"),
            "ember_walk" => Get("G.quest.ember.walk"),
            "the_burning_crown" => Get("G.quest.the.burning.crown"),
            "let_him_cook" => Get("G.quest.let.him.cook"),
            "elite_slayer" => Get("G.quest.elite.slayer"),
            "tuber_eats" => Get("G.quest.tuber.eats"),
            "barrow_run" => Get("G.quest.barrow.run"),
            "the_bargain" => Get("G.quest.the.bargain"),
            "a_cruel_joke" => Get("G.quest.a.cruel.joke"),
            "a_bone_to_pick" => Get("G.quest.a.bone.to.pick"),
            "feed_or_hunt" => Get("G.quest.feed.or.hunt"),
            "rime_hunt" => Get("G.quest.rime.hunt"),
            "watchtowers" => Get("G.quest.watchtowers"),
            "whispers_in_the_brush" => Get("G.quest.whispers.in.the.brush"),
            "even_skeletons_get_cold" => Get("G.quest.even.skeletons.get.cold"),
            "lost_brother" => Get("G.quest.lost.brother"),
            "pilgrims_path" => Get("G.quest.pilgrims.path"),
            "gatecrasher" => Get("G.quest.gatecrasher"),
            "letters" => Get("G.quest.letters"),
            "stay_a_while" => Get("G.quest.stay.a.while"),
            "trade_up" => Get("G.quest.trade.up"),
            _ => null
        };
    }
}
