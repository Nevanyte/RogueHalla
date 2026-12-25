//! Hero play styles (owner direction 2026-12-24): each seat commits to one build of its hero for the match, farms the camps
//! whose stat that build wants, looks for the build's weapon, and leans toward what the hero is good at (`appetite`). Everything here is static public knowledge plus one seeded choice.
use super::goal::GoalKind;
use crate::bots::build_route::FarmStat;
use rh_sim::{FactionId, WeaponId};

/// One build: the weapon it wants in hand and what a stack of each stat is worth to it (0..=1, absent stats `STRAY`).
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct Style {
    pub id: &'static str,
    pub weapon: WeaponId,
    pub weights: &'static [(FarmStat, f64)],
}

/// What a stack the build does not ask for is worth: it still paces player damage and is never nothing.
pub const STRAY: f64 = 0.3;

impl Style {
    pub fn weight(&self, stat: FarmStat) -> f64 {
        self.weights
            .iter()
            .find_map(|(s, w)| (*s == stat).then_some(*w))
            .unwrap_or(STRAY)
    }
}

use FarmStat::{Ad, Ap, Armor, AttackSpeed, Damage, Lifesteal, MaxHp, Shield};

/// The builds every balance pass must keep playable, two or three a hero, in `FactionId::ALL` order.
pub const STYLES: [&[Style]; 5] = [
    &[
        Style {
            id: "fire-burst",
            weapon: WeaponId::Axe,
            weights: &[(Damage, 1.), (Ad, 0.9), (AttackSpeed, 0.8), (MaxHp, 0.6)],
        },
        Style {
            id: "fire-soul-tank",
            weapon: WeaponId::Shield,
            weights: &[
                (Armor, 1.),
                (Shield, 1.),
                (Ap, 0.9),
                (Damage, 0.8),
                (MaxHp, 0.7),
            ],
        },
    ],
    &[
        Style {
            id: "sentenced-blade",
            weapon: WeaponId::Sword,
            weights: &[(AttackSpeed, 1.), (Damage, 0.95), (Ad, 0.9), (MaxHp, 0.6)],
        },
        Style {
            id: "sentenced-spellsword",
            weapon: WeaponId::Sword,
            weights: &[(AttackSpeed, 1.), (Damage, 0.95), (Ap, 0.9), (MaxHp, 0.6)],
        },
        Style {
            id: "sentenced-tank",
            weapon: WeaponId::Shield,
            weights: &[
                (Armor, 1.),
                (Shield, 1.),
                (AttackSpeed, 0.8),
                (Damage, 0.7),
                (MaxHp, 0.7),
            ],
        },
    ],
    &[
        Style {
            id: "plague-soul",
            weapon: WeaponId::Wand,
            weights: &[(Ap, 1.), (AttackSpeed, 0.9), (Damage, 0.8), (MaxHp, 0.5)],
        },
        Style {
            id: "plague-tank-zombie",
            weapon: WeaponId::Wand,
            weights: &[
                (MaxHp, 1.),
                (Armor, 0.7),
                (Shield, 0.7),
                (Ap, 0.6),
                (Damage, 0.5),
            ],
        },
    ],
    &[
        Style {
            id: "frost-wall",
            weapon: WeaponId::Shield,
            weights: &[
                (Shield, 1.),
                (AttackSpeed, 0.9),
                (Armor, 0.9),
                (MaxHp, 0.6),
                (Damage, 0.6),
            ],
        },
        Style {
            id: "frost-bow",
            weapon: WeaponId::Bow,
            weights: &[
                (AttackSpeed, 1.),
                (Ad, 0.9),
                (Damage, 0.9),
                (MaxHp, 0.5),
                (Shield, 0.5),
            ],
        },
    ],
    &[
        Style {
            id: "holy-burst",
            weapon: WeaponId::Sword,
            weights: &[(Damage, 1.), (Ad, 1.), (AttackSpeed, 0.9), (MaxHp, 0.4)],
        },
        Style {
            id: "holy-sustain",
            weapon: WeaponId::Wand,
            weights: &[
                (Ap, 1.),
                (MaxHp, 0.9),
                (AttackSpeed, 0.8),
                (Damage, 0.6),
                (Lifesteal, 0.5),
            ],
        },
    ],
];

/// The build a seat plays, from its one seeded draw in 0..1.
pub fn style_of(faction: FactionId, draw: f64) -> &'static Style {
    let all = STYLES[faction as usize];
    let i = (draw.clamp(0., 1.) * all.len() as f64) as usize;
    &all[i.min(all.len() - 1)]
}

/// The farm stat behind the camp row's public reward code (`CampSeen::reward_stat`).
pub fn stat_of(code: u8) -> Option<FarmStat> {
    Some(match code {
        0 => Ad,
        1 => Ap,
        2 => Damage,
        3 => AttackSpeed,
        4 => Lifesteal,
        5 => MaxHp,
        6 => Armor,
        7 => Shield,
        8 => FarmStat::MoveSpeed,
        _ => return None,
    })
}

/// How much a hero leans toward a kind of goal: a multiplier on the candidate's score, beside the tier's and persona's.
/// Each hero keeps one habit of its own (measured over whole raids): Fire roams for quests and elites on the way, Sentenced
/// goes after players, Plague harvests camps and bodies, Frost holds the camps and leaves errands alone, Holy answers quests.
pub fn appetite(faction: Option<FactionId>, kind: GoalKind) -> f64 {
    use FactionId as F;
    use GoalKind as G;
    let quest = matches!(
        kind,
        G::QuestWalk | G::QuestDwell | G::QuestDecide | G::QuestHunt | G::QuestPvp | G::QuestSearch
    );
    match (faction, kind) {
        (Some(F::Fire), G::Farm) => 0.65,
        (Some(F::Fire), G::Elite) => 0.6,
        (Some(F::Fire), _) if quest => 2.3,
        (Some(F::Sentenced), G::Fight) => 2.,
        (Some(F::Sentenced), G::QuestPvp) => 1.8,
        (Some(F::Sentenced), G::Farm) => 0.9,
        (Some(F::Sentenced), G::Elite) => 0.6,
        (Some(F::Plague), G::Farm) => 1.5,
        (Some(F::Plague), G::Loot) => 2.,
        (Some(F::Plague), G::Elite) => 0.8,
        (Some(F::Frost), G::Elite) => 1.8,
        (Some(F::Frost), G::Farm) => 2.,
        (Some(F::Frost), _) if quest => 0.5,
        (Some(F::Holy), G::Farm) => 0.8,
        (Some(F::Holy), G::Fight) => 1.2,
        (Some(F::Holy), G::Defend) => 1.5,
        (Some(F::Holy), G::Sustain) => 0.5,
        (Some(F::Holy), _) if quest => 2.6,
        _ => 1.,
    }
}

/// Added to the win chance below which a hero leaves a player fight: Fire gets away easily, Holy hits harder hurt.
pub fn nerve(faction: Option<FactionId>) -> f64 {
    match faction {
        Some(FactionId::Fire) => 0.1,
        Some(FactionId::Holy) => -0.05,
        _ => 0.,
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn every_hero_has_two_or_more_builds_and_a_draw_reaches_each() {
        for f in FactionId::ALL {
            let all = STYLES[f as usize];
            assert!(all.len() >= 2);
            for (i, s) in all.iter().enumerate() {
                let draw = (i as f64 + 0.5) / all.len() as f64;
                assert_eq!(style_of(f, draw).id, s.id);
                assert!(s.weights.iter().all(|(_, w)| *w > STRAY && *w <= 1.));
            }
            assert_eq!(style_of(f, 1.).id, all[all.len() - 1].id);
        }
    }
}
