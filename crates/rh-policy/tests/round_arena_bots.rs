//! P-MAP-COLISEUM-2: bots in the round arena. The obelisk stands between two bots; they walk round it, find each other and
//! fight. The harness is the seat path the server uses (`drive_seats_with`, `Sim::step_into`, `feed_seats`).
use rh_policy::bots::{HumanBot, PersonaId, TierId};
use rh_policy::{drive_seats_with, feed_seats, scripted, MatchStart, Policy, Seat};
use rh_sim::constants::TILE;
use rh_sim::mapgen::{coliseum, map_hash, pipeline};
use rh_sim::{
    Arena, ArenaMode, FactionId, Placement, Secrets, SightCache, Sim, SimConfig, Vec2, WeaponId,
};
use std::sync::{Arc, OnceLock};

/// 30 s of game time.
const TICKS: u32 = 600;
const MATCHES: u64 = 4;

fn arena() -> Arc<Arena> {
    static ARENA: OnceLock<Arc<Arena>> = OnceLock::new();
    ARENA
        .get_or_init(|| {
            let layout = coliseum::round_layout();
            let options = pipeline::Options {
                decor: false,
                signature: true,
                ..pipeline::Options::default()
            };
            let map = pipeline::Pipeline::new(&layout)
                .with_natural_geography()
                .certified_styled(1, options)
                .expect("the generator runs")
                .expect("a certified map");
            let hash = map_hash::map_hash(&map);
            let file = rh_sim::mapdata::MapExport {
                format: "rh-map/2".into(),
                legacy_map_hash_u32: u32::from_str_radix(&hash, 16).expect("a hash"),
                map,
            };
            let arena = file.validate().expect("admitted").into_arena();
            Arc::new(arena.expect("an arena"))
        })
        .clone()
}

/// Ends of the two axes through the obelisk and of the two diagonals, in tiles from the middle.
const SIDES: [((f64, f64), (f64, f64)); 4] = [
    ((0., -6.5), (0., 6.5)),
    ((-6.5, 0.), (6.5, 0.)),
    ((-5., -5.), (5., 5.)),
    ((5., -5.), (-5., 5.)),
];

struct Fight {
    /// Nearest the two came, in tiles.
    nearest: f64,
    /// One was hurt by the other.
    hurt: bool,
}

fn fight(sides: ((f64, f64), (f64, f64)), seed: u64) -> Fight {
    let place = |i: u64, (x, y): (f64, f64)| Placement {
        profile: format!("bot{i}"),
        faction: [FactionId::Fire, FactionId::Holy][i as usize],
        bot: true,
        at: Vec2::new((80. + x) * TILE, (80. + y) * TILE),
        hp: None,
        weapon0: Some(WeaponId::Sword),
        weapon1: None,
    };
    let config = SimConfig {
        lifecycle: ArenaMode::Off,
        ..SimConfig::default()
    };
    let placed = [place(0, sides.0), place(1, sides.1)];
    let mut sim = Sim::reset_active(config, arena(), Secrets::from_seed(seed), &placed);
    let mut seats: Vec<Seat> = sim
        .players()
        .iter()
        .map(|p| p.id)
        .collect::<Vec<_>>()
        .into_iter()
        .map(|id| {
            let bot: Box<dyn Policy> =
                Box::new(HumanBot::new(TierId::Normal, PersonaId::Opportunist));
            Seat::new(
                &MatchStart::of(&sim, id, seed + u64::from(id.0)),
                bot,
                Box::new(scripted::Idle),
            )
        })
        .collect();
    for seat in &mut seats {
        seat.bind_fx(&sim).expect("a seat");
    }
    let mut sight = SightCache::new();
    let mut events = Vec::new();
    let mut out = Fight {
        nearest: f64::INFINITY,
        hurt: false,
    };
    for _ in 0..TICKS {
        drive_seats_with(&mut sim, &mut seats, &events, &mut sight, |_, _| {});
        events.clear();
        sim.step_into(&mut events);
        feed_seats(&sim, &mut seats);
        let p = sim.players();
        let apart = rh_sim::math::hypot(p[0].pos().x - p[1].pos().x, p[0].pos().y - p[1].pos().y);
        out.nearest = out.nearest.min(apart / TILE);
        out.hurt |= p.iter().any(|p| p.vitals.hp < p.vitals.max_hp);
        if out.hurt {
            break;
        }
    }
    assert!(seats.iter().all(|s| s.fault.is_none()), "a seat broke");
    out
}

/// Two bots with swords start 13 to 14 tiles apart with the obelisk between them. Within 30 seconds one strikes the other in
/// at least 14 of 16 fights (16 of 16 when this was written).
#[test]
fn bots_go_round_the_obelisk_to_each_other() {
    let middle = |x, y| arena().map.is_floor(x, y);
    assert!(
        ![(79, 79), (80, 79), (79, 80), (80, 80)]
            .iter()
            .any(|&(x, y)| middle(x, y)),
        "no obelisk stands between the bots"
    );
    let fights: Vec<Fight> = std::thread::scope(|scope| {
        let work: Vec<_> = SIDES
            .into_iter()
            .map(|sides| {
                scope.spawn(move || (0..MATCHES).map(|s| fight(sides, s)).collect::<Vec<_>>())
            })
            .collect();
        work.into_iter()
            .flat_map(|w| w.join().expect("four fights"))
            .collect()
    });
    let nearest: Vec<f64> = fights.iter().map(|f| f.nearest).collect();
    let hurt = fights.iter().filter(|f| f.hurt).count();
    println!("{hurt} of {} fights had a hit", fights.len());
    assert!(
        hurt >= 14,
        "{hurt} of {} fights had a hit; nearest {nearest:.1?} tiles",
        fights.len()
    );
}
