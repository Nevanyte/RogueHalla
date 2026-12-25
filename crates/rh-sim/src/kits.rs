//! The hero kit numbers a world plays (`SimConfig::kits`). `Legacy` is the ported game bit for bit; `Rework` is the live
//! balance pass of 2026-12-24 (owner direction): Sentenced grows from kills and hunts instead of from every farmed stat, Holy
//! has an Offense build (missing health) and a Soul Offence build (total health), Plague's body is worth raising, and the
//! wand gets more out of Soul Offence. Every number of the pass lives in [`REWORK`], so a retune is one line here.
use crate::KitRule;

/// One world's kit numbers. A field's legacy value is the constant or the inline rule it replaces.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct Kits {
    /// The new rules are on (marks for kills, chosen reads below). `false` keeps every legacy code path.
    pub rework: bool,
    /// Wand: magic damage a second per point of Soul Offence.
    pub wand_ap: f64,
    /// Sentenced: mark growth per point of bonus Offense, Soul Offence, Defense and Soul Defense.
    pub mark_per_stat: f64,
    /// Sentenced: mark share added per closed name (before the duel pace).
    pub mark_per_kill: f64,
    /// Sentenced: mark growth per completed hunt.
    pub mark_per_hunt: f64,
    /// Sentenced: walk speed toward the hunted rival, at no distance; it falls to 0 at `hunt_speed_range`.
    pub hunt_speed: f64,
    /// Sentenced: the distance (units) at which the hunt speed is gone; 0 keeps the legacy flat bonus at any distance.
    pub hunt_speed_range: f64,
    /// Sentenced: farm stacks a closed name pays, in the stat he has farmed most.
    pub name_stacks: u64,
    /// Sentenced, first name (Watched): the share of armor and magic resist his damage ignores.
    pub watched_pen: f64,
    /// Sentenced, second name (Held fast): how much less a rival he hits heals.
    pub held_fast_heal_cut: f64,
    /// Sentenced, third name (Stay): the share of a rival's bonus walk speed his hits take away.
    pub stay_speed_cut: f64,
    /// Sentenced, fourth name (Pay): how much less damage over time he takes.
    pub pay_dot_cut: f64,
    /// Sentenced: how long Held fast and Stay last after a hit (ms).
    pub name_status_ms: f64,
    /// Holy: lifesteal at full health, the part that grows with missing health, and their cap.
    pub holy_leech_base: f64,
    pub holy_leech_missing: f64,
    /// Holy: lifesteal per camp cleared.
    pub holy_leech_per_camp: f64,
    /// Holy: extra physical damage a second per point of Offense at no health (it scales with missing health).
    pub holy_offense_missing: f64,
    /// Holy: extra magic damage a second per point of Soul Offence at her sheet's health (it scales with max health).
    pub holy_soul_health: f64,
    /// Holy: lifesteal per point of Soul Offence at her sheet's health (it scales with max health), and its cap.
    pub holy_soul_leech: f64,
    pub holy_soul_leech_cap: f64,
    /// Holy: Last Stand also clears harmful statuses as it starts.
    pub last_stand_cleanses: bool,
    /// Fire: burn damage a second per point of Soul Offence, and of Offense.
    pub burn_soul: f64,
    pub burn_offense: f64,
    /// Plague: disease damage a point of Soul Offence adds per weapon hit.
    pub disease_soul: f64,
    /// Plague: extra disease damage a second per share of health the target is below half.
    pub disease_execute: f64,
    /// Sentenced: the mark's share of the target's max health, before the duel pace.
    pub mark_base: f64,
    /// Fire: what each point of bonus Defense and Soul Defense adds to the damage she returns, and to the ceiling on it
    /// against a player (share of the attacker's max health a second, `backlash_cap`).
    pub backlash_per_defense: f64,
    pub backlash_cap: f64,
    pub backlash_cap_per_defense: f64,
    /// How hard each hero hits monsters, on top of everything (players fight at their own pace, `ledger/pvp.rs`): the lever for
    /// farming speed that leaves fights between players alone. Frost has none; his grows with his defenses.
    pub camp_fire: f64,
    pub camp_sentenced: f64,
    pub camp_plague: f64,
    pub camp_holy: f64,
    /// Frost against monsters, elites included: extra damage a point of bonus Defense and Soul Defense, and its cap
    /// (share). Owner direction 2026-12-25.
    pub camp_frost_per_defense: f64,
    pub camp_frost_cap: f64,
    /// Plague's zombie: its health as a share of his max health, and of his bonus max health.
    pub zombie_hp_share: f64,
    pub zombie_hp_per_bonus: f64,
    /// Plague's zombie: its hit as a share of his max health, of his bonus max health, and its cap (share of max health).
    pub zombie_hit_share: f64,
    pub zombie_hit_per_bonus: f64,
    pub zombie_hit_cap: f64,
}

pub const LEGACY: Kits = Kits {
    rework: false,
    wand_ap: 1.,
    mark_per_stat: 0.0035,
    mark_per_kill: crate::constants::MARK_KILL_PCT,
    mark_per_hunt: crate::constants::SENTENCED_HUNT_MARK_PER_STACK,
    hunt_speed: crate::constants::SENTENCED_HUNT_MOVE_BONUS,
    hunt_speed_range: 0.,
    name_stacks: 0,
    watched_pen: 0.,
    held_fast_heal_cut: 0.,
    stay_speed_cut: 0.,
    pay_dot_cut: 0.,
    name_status_ms: 0.,
    holy_leech_base: crate::constants::HOLY_LEECH_BASE,
    holy_leech_missing: crate::constants::HOLY_LEECH_MISSING,
    holy_leech_per_camp: crate::constants::HOLY_CAMP_LIFESTEAL_PER_CLEAR,
    holy_offense_missing: 0.,
    holy_soul_health: 0.,
    holy_soul_leech: 0.,
    holy_soul_leech_cap: 0.,
    last_stand_cleanses: false,
    camp_fire: 1.,
    camp_sentenced: 1.,
    camp_plague: 1.,
    camp_holy: 1.,
    camp_frost_per_defense: 0.,
    camp_frost_cap: 0.,
    burn_soul: 0.6,
    burn_offense: 0.5,
    disease_soul: 0.8,
    disease_execute: crate::constants::PLAGUE_EXECUTE_DPS,
    mark_base: crate::constants::MARK_BASE_PCT,
    backlash_per_defense: 0.0015,
    backlash_cap: crate::constants::RAID_PVP_BACKLASH_CAP_HP_PER_SEC,
    backlash_cap_per_defense: 0.,
    zombie_hp_share: crate::constants::PLAGUE_ZOMBIE_HP_SHARE,
    zombie_hp_per_bonus: crate::constants::PLAGUE_ZOMBIE_HP_PER_BONUS,
    zombie_hit_share: crate::constants::PLAGUE_ZOMBIE_HIT_SHARE,
    zombie_hit_per_bonus: crate::constants::PLAGUE_ZOMBIE_HIT_PER_BONUS,
    zombie_hit_cap: crate::constants::PLAGUE_ZOMBIE_HIT_CAP_SHARE,
};

pub const REWORK: Kits = Kits {
    rework: true,
    wand_ap: 1.4,
    mark_per_stat: 0.,
    mark_per_kill: 0.,
    mark_per_hunt: 0.,
    hunt_speed: 0.1,
    hunt_speed_range: crate::constants::WORLD_W,
    name_stacks: 36,
    watched_pen: 0.25,
    held_fast_heal_cut: 0.4,
    stay_speed_cut: 1.,
    pay_dot_cut: 0.2,
    name_status_ms: 2000.,
    holy_leech_base: 0.1,
    holy_leech_missing: 0.3,
    holy_leech_per_camp: 0.,
    holy_offense_missing: 1.8,
    holy_soul_health: 0.15,
    holy_soul_leech: 0.001,
    holy_soul_leech_cap: 0.2,
    last_stand_cleanses: true,
    camp_fire: 0.77,
    camp_sentenced: 1.1,
    camp_plague: 0.75,
    camp_holy: 1.4,
    camp_frost_per_defense: 0.003,
    camp_frost_cap: 0.35,
    burn_soul: 0.9,
    burn_offense: 1.5,
    disease_soul: 0.62,
    disease_execute: 100.,
    mark_base: crate::constants::MARK_BASE_PCT,
    backlash_per_defense: 0.0045,
    backlash_cap: 0.06,
    backlash_cap_per_defense: 0.011,
    zombie_hp_share: 0.16,
    zombie_hp_per_bonus: 1.6,
    zombie_hit_share: 0.018,
    zombie_hit_per_bonus: 0.085,
    zombie_hit_cap: 0.08,
};

/// The most names a run closes for a mark each: Watched, Held fast, Stay, Pay.
pub const NAMES: u8 = 4;

impl Kits {
    /// The hero's damage to monsters, times this.
    pub fn camp_damage(&self, hero: crate::FactionId) -> f64 {
        match hero {
            crate::FactionId::Fire => self.camp_fire,
            crate::FactionId::Sentenced => self.camp_sentenced,
            crate::FactionId::Plague => self.camp_plague,
            crate::FactionId::Frost => 1.,
            crate::FactionId::Holy => self.camp_holy,
        }
    }
    /// What `p` deals to a monster, times this: the hero's camp pace, and for Frost his defenses.
    pub(crate) fn camp_pace(&self, p: &crate::state::Player) -> f64 {
        let guard = if p.faction() == crate::FactionId::Frost {
            (self.camp_frost_per_defense * crate::modifiers::bonus_defense(p).max(0.))
                .min(self.camp_frost_cap)
        } else {
            0.
        };
        self.camp_damage(p.faction()) * (1. + guard)
    }
    /// The table a rule plays (a static: no allocation, no per-call build).
    pub fn of(rule: KitRule) -> &'static Kits {
        match rule {
            KitRule::Legacy => &LEGACY,
            #[cfg(feature = "trusted-build-setup")]
            KitRule::Rework => trial::TRIAL.get().unwrap_or(&REWORK),
            #[cfg(not(feature = "trusted-build-setup"))]
            KitRule::Rework => &REWORK,
        }
    }
    /// Holy's own lifesteal at `hp_frac` of her health, before cards, farm and camps.
    pub fn holy_leech(&self, hp_frac: f64, soul: f64, max_hp: f64) -> f64 {
        let own = crate::constants::HOLY_LEECH_CAP
            .min(self.holy_leech_base + self.holy_leech_missing * (1.0 - hp_frac));
        if self.holy_soul_leech == 0. {
            return own;
        }
        let health = max_hp / crate::content::faction(crate::FactionId::Holy).hp;
        own + (self.holy_soul_leech * soul.max(0.) * health).min(self.holy_soul_leech_cap)
    }
}

/// Trial numbers for the headless balance benches (feature `trusted-build-setup`, never in a server build): one process
/// plays every `Rework` world with them, set once before the first world is made.
#[cfg(feature = "trusted-build-setup")]
pub mod trial {
    use super::{Kits, REWORK};
    pub(super) static TRIAL: std::sync::OnceLock<Kits> = std::sync::OnceLock::new();

    /// Plays `REWORK` with these changes (`name=value`, comma separated). Refuses an unknown name or a second call.
    pub fn play(changes: &str) -> Result<(), String> {
        let mut kits = REWORK;
        for change in changes.split(',').filter(|c| !c.is_empty()) {
            let (name, value) = change.split_once('=').ok_or("expected name=value")?;
            let v: f64 = value
                .parse()
                .map_err(|_| format!("bad number in {change}"))?;
            set(&mut kits, name, v)?;
        }
        TRIAL
            .set(kits)
            .map_err(|_| "trial kits are already set".into())
    }

    fn set(k: &mut Kits, name: &str, v: f64) -> Result<(), String> {
        match name {
            "name_stacks" => k.name_stacks = v as u64,
            "wand_ap" => k.wand_ap = v,
            "mark_per_stat" => k.mark_per_stat = v,
            "mark_per_kill" => k.mark_per_kill = v,
            "mark_per_hunt" => k.mark_per_hunt = v,
            "hunt_speed" => k.hunt_speed = v,
            "hunt_speed_range" => k.hunt_speed_range = v,
            "watched_pen" => k.watched_pen = v,
            "held_fast_heal_cut" => k.held_fast_heal_cut = v,
            "stay_speed_cut" => k.stay_speed_cut = v,
            "pay_dot_cut" => k.pay_dot_cut = v,
            "name_status_ms" => k.name_status_ms = v,
            "holy_leech_base" => k.holy_leech_base = v,
            "holy_leech_missing" => k.holy_leech_missing = v,
            "holy_leech_per_camp" => k.holy_leech_per_camp = v,
            "holy_offense_missing" => k.holy_offense_missing = v,
            "holy_soul_health" => k.holy_soul_health = v,
            "holy_soul_leech" => k.holy_soul_leech = v,
            "holy_soul_leech_cap" => k.holy_soul_leech_cap = v,
            "camp_fire" => k.camp_fire = v,
            "camp_sentenced" => k.camp_sentenced = v,
            "camp_plague" => k.camp_plague = v,
            "camp_holy" => k.camp_holy = v,
            "camp_frost_per_defense" => k.camp_frost_per_defense = v,
            "camp_frost_cap" => k.camp_frost_cap = v,
            "burn_soul" => k.burn_soul = v,
            "burn_offense" => k.burn_offense = v,
            "disease_soul" => k.disease_soul = v,
            "disease_execute" => k.disease_execute = v,
            "mark_base" => k.mark_base = v,
            "backlash_per_defense" => k.backlash_per_defense = v,
            "backlash_cap" => k.backlash_cap = v,
            "backlash_cap_per_defense" => k.backlash_cap_per_defense = v,
            "zombie_hp_share" => k.zombie_hp_share = v,
            "zombie_hp_per_bonus" => k.zombie_hp_per_bonus = v,
            "zombie_hit_share" => k.zombie_hit_share = v,
            "zombie_hit_per_bonus" => k.zombie_hit_per_bonus = v,
            "zombie_hit_cap" => k.zombie_hit_cap = v,
            _ => return Err(format!("no kit number named {name}")),
        }
        Ok(())
    }
}

/// Every number, for the content identity.
pub fn visit_content(k: &Kits, mut word: impl FnMut(u64)) {
    word(u64::from(k.rework));
    word(k.name_stacks);
    word(u64::from(k.last_stand_cleanses));
    word(u64::from(NAMES));
    for v in [
        k.wand_ap,
        k.mark_per_stat,
        k.mark_per_kill,
        k.mark_per_hunt,
        k.hunt_speed,
        k.hunt_speed_range,
        k.watched_pen,
        k.held_fast_heal_cut,
        k.stay_speed_cut,
        k.pay_dot_cut,
        k.name_status_ms,
        k.holy_leech_base,
        k.holy_leech_missing,
        k.holy_leech_per_camp,
        k.holy_offense_missing,
        k.holy_soul_health,
        k.holy_soul_leech,
        k.holy_soul_leech_cap,
        k.camp_fire,
        k.camp_sentenced,
        k.camp_plague,
        k.camp_holy,
        k.camp_frost_per_defense,
        k.camp_frost_cap,
        k.burn_soul,
        k.burn_offense,
        k.disease_soul,
        k.disease_execute,
        k.mark_base,
        k.backlash_per_defense,
        k.backlash_cap,
        k.backlash_cap_per_defense,
        k.zombie_hp_share,
        k.zombie_hp_per_bonus,
        k.zombie_hit_share,
        k.zombie_hit_per_bonus,
        k.zombie_hit_cap,
    ] {
        word(v.to_bits());
    }
}

#[cfg(test)]
#[path = "kits_tests.rs"]
mod tests;
