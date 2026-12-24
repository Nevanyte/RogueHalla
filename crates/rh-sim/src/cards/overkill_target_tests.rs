//! P-CARD-SPLASH-PARITY-1. Source: packages/server/src/sim/cardHooks.ts:247-265,
//! combatant.ts:132-159 and world.ts:1082-1086. Kill with a real sword swing. The splash
//! belongs to the next ledger and only the overflow is available for a second hit.
use crate::{
    arenas,
    cards::{grant, CardId},
    systems::plague_zombies,
    validate, AugmentRule, FactionId, Placement, PlayerId, RawCommand, Secrets, Sim, SimConfig,
    Vec2, WeaponId,
};
use FactionId::{Fire, Holy, Plague};

fn holder() -> PlayerId {
    PlayerId(1)
}
fn victim() -> PlayerId {
    PlayerId(2)
}
fn east() -> PlayerId {
    PlayerId(3)
}
fn south() -> PlayerId {
    PlayerId(4)
}

/// The two bystanders are on different axes, well outside melee. Keep equal defenses on
/// the victim and the Holy bystander so we can check the exact loss without a damage helper.
fn fight(seed: u64, holder_faction: FactionId, east_faction: FactionId, dx: f64, dy: f64) -> Sim {
    let seat = |name: &str, faction, x, y, hp| Placement {
        profile: name.into(),
        faction,
        bot: false,
        at: Vec2::new(x, y),
        hp,
        weapon0: Some(WeaponId::Sword),
        weapon1: None,
    };
    Sim::reset_active(
        SimConfig {
            quests: false,
            pvp_rules: false,
            regen: false,
            augments: AugmentRule::Rework,
            ..Default::default()
        },
        arenas::practice_arena(),
        Secrets::from_seed(seed),
        &[
            seat("holder", holder_faction, 300., 272., None),
            seat("victim", Holy, 332., 272., Some(5.)),
            seat("east", east_faction, 332. + dx, 272., None),
            seat("south", Fire, 332., 272. + dy, None),
        ],
    )
}

fn strike(s: &mut Sim, overkill: bool) -> f64 {
    if overkill {
        assert!(grant(&s.k, &mut s.w, holder(), CardId::Overkill));
    }
    let attack = validate(RawCommand::Attack { a: 0., t: None }).unwrap();
    s.submit(holder(), attack).unwrap();
    for _ in 0..8 {
        s.step();
        if let Some(h) =
            s.s.landed
                .iter()
                .find(|h| h.by == Some(holder()) && h.victim == victim())
        {
            assert!(h.amount > 5. && !s.player(victim()).unwrap().standing());
            return h.amount - 5.;
        }
    }
    panic!("the primary sword hit must land")
}

fn target(s: &Sim) -> Option<PlayerId> {
    let mut hits =
        s.w.deferred
            .hits
            .iter()
            .filter(|h| h.by == Some(holder()) && h.derived && h.passive);
    let id = hits.next()?.victim;
    assert!(
        hits.next().is_none(),
        "one overflow packet per contributing hit"
    );
    Some(id)
}

fn release(s: &mut Sim) {
    let release = validate(RawCommand::Release { a: 0., t: None }).unwrap();
    s.submit(holder(), release).unwrap();
    s.step();
}

#[test]
fn nearest_player_is_a_rival_even_with_the_same_faction() {
    for enabled in [false, true] {
        let mut s = fight(7, Holy, Holy, 201., 224.);
        let hp = |s: &Sim, id| s.player(id).unwrap().vitals.hp;
        let before = [hp(&s, east()), hp(&s, south())];
        let overflow = strike(&mut s, enabled);
        assert_eq!([hp(&s, east()), hp(&s, south())], before);
        assert_eq!(
            target(&s),
            enabled.then_some(east()),
            "the 201 unit rival is closest"
        );
        release(&mut s);
        let expected = if enabled { overflow } else { 0. };
        assert!((before[0] - hp(&s, east()) - expected).abs() < 1e-8);
        assert_eq!(hp(&s, south()), before[1]);
    }
}

#[test]
fn radius_is_inclusive_and_a_second_kill_never_chains() {
    for dx in [261., 260.] {
        let mut s = fight(6, Holy, Holy, dx, 280.);
        strike(&mut s, true);
        assert_eq!(target(&s), (dx == 260.).then_some(east()), "radius at {dx}");
    }
    let mut s = fight(4, Holy, Holy, 130., 150.);
    s.w.players.get_mut(east()).unwrap().vitals.hp = 1.;
    strike(&mut s, true);
    assert_eq!(target(&s), Some(east()));
    release(&mut s);
    assert!(!s.player(east()).unwrap().standing());
    assert_eq!(target(&s), None, "no third hit");
}

#[test]
fn dead_and_immune_players_do_not_consume_the_hit() {
    for immune in [true, false] {
        let mut s = fight(3, Holy, Fire, 140., 200.);
        let first = s.w.players.get_mut(east()).unwrap();
        if immune {
            first.vitals.immune_until = 5000.;
        } else {
            first.status = crate::state::Status::Dead;
            first.vitals.hp = 0.;
        }
        strike(&mut s, true);
        assert_eq!(target(&s), Some(south()), "immune = {immune}");
    }
}

#[test]
fn the_holders_own_zombie_is_friendly() {
    let mut s = fight(8, Plague, Holy, 200., 224.);
    plague_zombies::raise_or_grow(&s.k, &mut s.w, holder(), crate::Vec2::new(0., 0.));
    let pet = plague_zombies::zombie_of(&s.w, holder()).unwrap();
    strike(&mut s, true);
    let ix = s.w.fighter_idx(pet).unwrap();
    let pos = s.w.core(ix).pos();
    assert!(s.w.standing(ix) && crate::math::hypot(pos.x - 332., pos.y - 272.) < 200.);
    assert_eq!(target(&s), Some(east()), "the owner's zombie is friendly");
}

#[test]
fn equal_distances_use_the_tick_rank_instead_of_the_first_seat() {
    let mut winners = [false; 2];
    for gap in [0., 5e-10, 2e-9] {
        for seed in 1..=12 {
            let mut s = fight(seed, Holy, Fire, 192., 192. + gap);
            strike(&mut s, true);
            let rank = |id| {
                crate::rng::tie_rank_origin(
                    s.k.secrets.order_salt,
                    s.w.tick,
                    s.w.actor_origin(id).unwrap(),
                )
            };
            let i = usize::from(gap <= 1e-9 && rank(south()) < rank(east()));
            winners[i] = true;
            assert_eq!(
                target(&s),
                Some([east(), south()][i]),
                "seed {seed}, gap {gap}"
            );
        }
    }
    assert_eq!(winners, [true, true]);
}
