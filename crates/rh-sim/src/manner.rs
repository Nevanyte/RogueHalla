//! Creature manners: a creature with a row here has a rhythm, a reach and a pace of its own instead of its weapon's and
//! its role's. Rows are data, keyed by catalog type (several creatures share an archetype row), and folded into the content
//! hash. Only a creature with a boxed body reads its row, so the legacy circle, and with it every parity world, keeps the
//! legacy creature. The size of a blow follows from the pause: damage a second stays the weapon's.
use crate::{
    archetype::ArchetypeId,
    constants::*,
    content::{self, FactionSpec, Timings, WeaponId},
    mob_catalog::MobTypeId,
    mob_runtime::Mob,
    state::{PendingAction, World},
    PlayerId,
};

/// One creature's own numbers. Times in seconds, reach in units.
pub(crate) struct Manner {
    pub ty: MobTypeId,
    /// From the first sign of a blow to the blow.
    pub windup: f64,
    /// From blow to blow.
    pub interval: f64,
    /// Attack speed never shortens the pause below this.
    pub floor: f64,
    /// Reach of the swing; none: the weapon's.
    pub reach: Option<f64>,
    /// Share of the common pace; none: the role's.
    pub move_mult: Option<f64>,
    /// A stagger neither cancels its blow nor stops its disease.
    pub steady: bool,
}

/// The ten elites warn by size: 0.50 s + 0.60 s x the cube root of the body's volume (Pox Behemoth = 1). From blow to blow
/// at least twice the warning for whoever strikes with its body, one and a half times for the three that shoot. Every number
/// is a multiple of 0.05 s, the length of a step: a blow then lands on the very step its warning announced.
static MANNERS: [Manner; 10] = [
    Manner {
        ty: MobTypeId::PoxBehemoth,
        windup: POX_BEHEMOTH_WINDUP,
        interval: POX_BEHEMOTH_INTERVAL,
        floor: POX_BEHEMOTH_INTERVAL_FLOOR,
        reach: Some(POX_BEHEMOTH_REACH),
        move_mult: Some(POX_BEHEMOTH_MOVE_MULT),
        steady: true,
    },
    elite(MobTypeId::RatOgre, 1.05, 1.6),
    elite(MobTypeId::AvalancheTroll, 1.05, 2.1),
    Manner {
        move_mult: Some(GLACIAL_WARDEN_MOVE_MULT),
        ..elite(MobTypeId::GlacialWarden, 1., 2.)
    },
    elite(MobTypeId::Archon, 0.9, 1.8),
    elite(MobTypeId::Wyrmling, 0.85, 1.7),
    elite(MobTypeId::BloodSaint, 0.85, 1.3),
    elite(MobTypeId::Gaoler, 0.85, 1.7),
    elite(MobTypeId::Executioner, 0.8, 1.6),
    elite(MobTypeId::AshDrake, 0.8, 1.2),
];

/// An elite with a rhythm of its own and its weapon's reach. Attack speed does not hurry it, and no stagger ends its blow.
const fn elite(ty: MobTypeId, windup: f64, interval: f64) -> Manner {
    Manner {
        ty,
        windup,
        interval,
        floor: interval,
        reach: None,
        move_mult: None,
        steady: true,
    }
}

/// The share of a warning in which the blow turns with its target. After it the direction stands.
const AIM_TURNS: f64 = 2. / 3.;

/// The last part of a warning of length `windup`, in which the direction stands.
pub(crate) fn standing_part(windup: f64) -> f64 {
    windup * (1. - AIM_TURNS)
}

/// Does the direction of the raised blow `a` stand at `now`? Read from its two ends every time: frost moves both.
pub(crate) fn aim_stands(a: &PendingAction, now: f64) -> bool {
    now >= a.started_at + (a.lands_at - a.started_at) * AIM_TURNS
}

impl Manner {
    /// The pause between two blows at attack speed `as_mult`.
    pub(crate) fn interval(&self, as_mult: f64) -> f64 {
        (self.interval / as_mult).max(self.floor)
    }
}

/// The row of creature `m`, if it has one and a boxed body.
pub(crate) fn of_mob(m: &Mob) -> Option<&'static Manner> {
    let ty = m
        .mob_type
        .filter(|_| m.core.archetype != ArchetypeId::LEGACY_CIRCLE)?;
    MANNERS.iter().find(|row| row.ty == ty)
}

/// [`of_mob`] by id; `None` for a player.
pub(crate) fn of(w: &World, id: PlayerId) -> Option<&'static Manner> {
    of_mob(w.mobs.get(id)?)
}

/// [`content::attack_interval`], or the creature's own pause.
pub(crate) fn interval(own: Option<&Manner>, f: &FactionSpec, w: WeaponId, as_mult: f64) -> f64 {
    own.map_or_else(
        || content::attack_interval(f, w, as_mult),
        |m| m.interval(as_mult),
    )
}

/// [`content::mirror_timings`], or the creature's own warning and pause.
pub(crate) fn timings(
    own: Option<&Manner>,
    f: &FactionSpec,
    w: WeaponId,
    as_mult: f64,
    windup_mult: f64,
    npc: bool,
) -> Timings {
    let shared = content::mirror_timings(f, w, as_mult, windup_mult, npc);
    let Some(m) = own else { return shared };
    let interval = m.interval(as_mult);
    let t = Timings {
        interval,
        windup: m.windup.min(interval),
        root: 0.,
        ranged: shared.ranged,
    };
    content::scale_windup(t, windup_mult)
}

/// The reach of a swing whose weapon reaches `weapon` units.
pub(crate) fn reach(own: Option<&Manner>, weapon: f64) -> f64 {
    own.and_then(|m| m.reach).unwrap_or(weapon)
}

/// Every row for the content hash; an absent number folds as a flag of its own.
pub(crate) fn visit_content(mut word: impl FnMut(u64)) {
    word(AIM_TURNS.to_bits());
    word(MANNERS.len() as u64);
    for m in &MANNERS {
        let ty = MobTypeId::ALL.iter().position(|t| *t == m.ty);
        word(ty.expect("a catalog type") as u64);
        for v in [m.windup, m.interval, m.floor] {
            word(v.to_bits());
        }
        for v in [m.reach, m.move_mult] {
            word(u64::from(v.is_some()));
            word(v.unwrap_or(0.).to_bits());
        }
        word(u64::from(m.steady));
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_table_keeps_its_invariants() {
        for (i, m) in MANNERS.iter().enumerate() {
            assert!(MANNERS[..i].iter().all(|o| o.ty != m.ty), "one row a type");
            assert!(0. < m.windup && m.windup <= m.floor && m.floor <= m.interval);
            for v in [m.windup, m.interval, m.floor] {
                let steps = v / 0.05;
                assert!(
                    (steps - steps.round()).abs() < 1e-9,
                    "{v} s falls between two steps"
                );
            }
            assert!(m.reach.is_none_or(|r| r > 0.));
            assert!(m.move_mult.is_none_or(|v| v > 0.));
        }
    }

    #[test]
    fn attack_speed_shortens_a_pause_to_its_floor_and_slowness_lengthens_it() {
        let m = Manner {
            interval: 2.,
            floor: 1.5,
            ..MANNERS[0]
        };
        assert_eq!(m.interval(1.), 2.);
        assert_eq!(m.interval(1.25), 1.6);
        assert_eq!(m.interval(4.), 1.5);
        assert_eq!(m.interval(0.5), 4.);
    }
}
