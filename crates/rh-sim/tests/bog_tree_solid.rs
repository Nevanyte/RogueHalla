//! Guard of P-WORLD-TREE-2 (owner, 2026-12-22: "the stump itself was not supposed to be able to be walked through"): on
//! generated maps no fighter, mob or companion is ever inside the Plague bog tree's trunk, roots or free stumps. The tree
//! is the walls of `bog.txt`, so no rule of its own exists: this pins that every kind of movement keeps to them.
//!
//! Everything goes through the public input path (`validate` + `Sim::submit`). The one trusted step is the start: the
//! fighters are placed round the tree, and quest spells are written into their slots in a saved game that is then
//! restored, because earning them takes a whole raid.
//! It passes on the code before the packet: it is a guard, not a failing test.
use rh_sim::abilities::Slot;
use rh_sim::map::{tile_to_world_center, world_to_tile};
use rh_sim::mapdata::{FeatureKind, MapExport};
use rh_sim::mapgen::{coliseum, map_hash, pipeline};
use rh_sim::math::{atan2, cos, hypot, sin};
use rh_sim::{
    validate, Arena, ArenaMode, FactionId, Placement, PlayerId, RawCommand, Secrets, Sim,
    SimConfig, Status, Vec2, WeaponId,
};
use std::collections::BTreeSet;
use std::sync::Arc;

type Cell = (i64, i64);

struct Bog {
    seed: i64,
    arena: Arc<Arena>,
    centre: Cell,
    /// Every wall tile the tree owns.
    wood: BTreeSet<Cell>,
    /// Starting tiles of the camps, with the guards' first places.
    camps: Vec<Cell>,
}

fn bog(seed: i64) -> Bog {
    let layout = coliseum::fixed_layout();
    let map = pipeline::Pipeline::new(&layout)
        .generate_styled(
            seed,
            None,
            pipeline::Options {
                signature: true,
                ..Default::default()
            },
        )
        .unwrap();
    let arena = MapExport {
        format: "rh-map/2".into(),
        legacy_map_hash_u32: u32::from_str_radix(&map_hash::map_hash(&map), 16).unwrap(),
        map,
    }
    .validate()
    .unwrap()
    .into_arena()
    .unwrap();
    // A match may swap in another map of the seed that can host the quest board, so read the map it really plays on.
    let arena = Sim::new(world(), arena, secrets(seed))
        .shared_arena()
        .clone();
    let map = arena.map.layers().expect("a full map").data();
    let tree = map
        .features
        .iter()
        .position(|f| f.kind == FeatureKind::BogTree)
        .expect("a bog tree");
    let w = map.w as usize;
    let wood: BTreeSet<Cell> = (0..map.feature_grid.len())
        .filter(|&i| {
            usize::from(map.feature_grid[i]) == tree + 1
                && arena.map.is_solid((i % w) as i64, (i / w) as i64)
        })
        .map(|i| ((i % w) as i64, (i / w) as i64))
        .collect();
    assert_eq!(
        wood.len(),
        155,
        "seed {seed}: the plan's trunk, roots and stumps"
    );
    let (x0, x1) = (
        wood.iter().map(|c| c.0).min().unwrap(),
        wood.iter().map(|c| c.0).max().unwrap(),
    );
    let (y0, y1) = (
        wood.iter().map(|c| c.1).min().unwrap(),
        wood.iter().map(|c| c.1).max().unwrap(),
    );
    // The trunk is the only 7 x 7 block of wood near the middle.
    let centre = (y0..=y1)
        .flat_map(|y| (x0..=x1).map(move |x| (x, y)))
        .find(|&(x, y)| (-3..=3).all(|a| (-3..=3).all(|b| wood.contains(&(x + a, y + b)))))
        .expect("a trunk");
    let camps = map
        .camps
        .iter()
        .map(|c| (world_to_tile(c.x), world_to_tile(c.y)))
        .collect();
    Bog {
        seed,
        arena: arena.clone(),
        centre,
        wood,
        camps,
    }
}

fn world() -> SimConfig {
    SimConfig {
        lifecycle: ArenaMode::Off,
        ..SimConfig::live_content()
    }
}

fn secrets(seed: i64) -> Secrets {
    Secrets::from_seed(seed as u64)
}

fn tile(p: Vec2) -> Cell {
    (world_to_tile(p.x), world_to_tile(p.y))
}

fn away(a: Vec2, b: Vec2) -> f64 {
    hypot(a.x - b.x, a.y - b.y)
}

fn at(c: Cell) -> Vec2 {
    Vec2::new(tile_to_world_center(c.0), tile_to_world_center(c.1))
}

/// Free floor on the ray from the trunk toward `turn` eighths of a circle, the first past `from` tiles.
fn stand(b: &Bog, turn: usize, from: i64) -> Vec2 {
    let a = turn as f64 * std::f64::consts::FRAC_PI_4 + 0.2;
    (from..from + 14)
        .map(|r| {
            at((
                b.centre.0 + (cos(a) * r as f64) as i64,
                b.centre.1 + (sin(a) * r as f64) as i64,
            ))
        })
        .find(|p| {
            let c = tile(*p);
            (-1..=1).all(|x| (-1..=1).all(|y| b.arena.map.is_floor(c.0 + x, c.1 + y)))
        })
        .expect("floor beside the tree")
}

/// Eight fighters round the tree, one on each side, with the two given quest spells each.
fn fight(b: &Bog, shift: usize, spells: [&str; 2]) -> Sim {
    let weapons = [
        WeaponId::Sword,
        WeaponId::Axe,
        WeaponId::Shield,
        WeaponId::Wand,
    ];
    let seats: Vec<Placement> = (0..8)
        .map(|i| Placement {
            profile: format!("p{i}"),
            faction: FactionId::ALL[(i + shift) % 5],
            bot: false,
            at: stand(b, i, 6),
            hp: None,
            weapon0: Some(weapons[i % 4]),
            weapon1: None,
        })
        .collect();
    let sim = Sim::reset_active(world(), b.arena.clone(), secrets(b.seed), &seats);
    assert!(
        Arc::ptr_eq(sim.shared_arena(), &b.arena),
        "seed {}: the match changed its map",
        b.seed
    );
    let mut saved = serde_json::to_value(&sim).unwrap();
    let owners: Vec<serde_json::Value> = sim
        .players()
        .iter()
        .map(|p| {
            let slot = |award| serde_json::json!({"award": award, "charges": 1, "max_charges": 1, "ready_at": 0.0});
            serde_json::json!({"id": p.id, "slots": [slot(spells[0]), slot(spells[1])], "permanent": [],
                "chef_bonus": null, "pending_choices": []})
        })
        .collect();
    assert_eq!(
        put(&mut saved, &owners.into()),
        1,
        "one quest reward record in the saved game"
    );
    serde_json::from_value(saved).expect("a valid saved game")
}

/// Writes the owners' row of the quest rewards, the only record with a `next_loot` beside it.
fn put(v: &mut serde_json::Value, owners: &serde_json::Value) -> usize {
    match v {
        serde_json::Value::Object(m) if m.contains_key("owners") && m.contains_key("next_loot") => {
            m.insert("owners".into(), owners.clone());
            1
        }
        serde_json::Value::Object(m) => m.values_mut().map(|x| put(x, owners)).sum(),
        serde_json::Value::Array(a) => a.iter_mut().map(|x| put(x, owners)).sum(),
        _ => 0,
    }
}

/// What the run did, so that a quiet run cannot pass.
#[derive(Default, Debug)]
struct Seen {
    sides: BTreeSet<usize>,
    jumps: usize,
    thrown: usize,
    beasts: usize,
    companions: usize,
    commands: usize,
}

fn play(b: &Bog, sim: &mut Sim, ticks: u32, seen: &mut Seen) {
    let ids: Vec<PlayerId> = sim.players().iter().map(|p| p.id).collect();
    let mut hops: Vec<u8> = sim
        .players()
        .iter()
        .map(|p| p.motion.displace_seq)
        .collect();
    for t in 0..ticks {
        let standing: Vec<(PlayerId, Vec2, bool)> = sim
            .players()
            .iter()
            .map(|p| (p.id, p.pos(), p.status == Status::Alive))
            .collect();
        for (i, &(id, from, alive)) in standing.iter().enumerate() {
            if !alive {
                continue;
            }
            let mut say = |raw| {
                if sim.submit(id, validate(raw).unwrap()).is_ok() {
                    seen.commands += 1;
                }
            };
            // Straight at the trunk, then at the far side through it, over and over.
            let through = at((2 * b.centre.0 - tile(from).0, 2 * b.centre.1 - tile(from).1));
            let goal = if (t / 60 + i as u32) % 2 == 0 {
                at(b.centre)
            } else {
                through
            };
            let foe = standing
                .iter()
                .filter(|o| o.0 != id && o.2)
                .min_by(|p, q| away(p.1, from).total_cmp(&away(q.1, from)))
                .copied();
            let k = t + 7 * i as u32;
            if k % 20 == 0 {
                say(RawCommand::Move {
                    x: goal.x,
                    y: goal.y,
                    seq: None,
                });
            }
            let wall = Vec2::new((from.x + goal.x) / 2., (from.y + goal.y) / 2.);
            let (aim, target) = match foe {
                Some(o) if k % 80 >= 40 => (o.1, Some(o.0)),
                _ => (wall, foe.map(|o| o.0)),
            };
            for (n, slot) in [Slot::Wish, Slot::Q, Slot::E].into_iter().enumerate() {
                if k % 40 == 10 * n as u32 {
                    say(RawCommand::Cast {
                        slot,
                        x: aim.x,
                        y: aim.y,
                        id: target,
                        t: None,
                        seq: None,
                    });
                }
            }
            if k % 40 == 32 {
                let a = atan2(aim.y - from.y, aim.x - from.x);
                say(RawCommand::Attack { a, t: None });
                say(RawCommand::Release { a, t: None });
            }
            if let Some(body) = sim.plague_corpses().first().map(|c| c.player) {
                if k % 16 == 5 {
                    let _ = sim.submit(
                        id,
                        validate(RawCommand::ConsumeCorpse { corpse: body }).unwrap(),
                    );
                }
            }
        }
        sim.step();
        for (i, id) in ids.iter().enumerate() {
            let p = sim.player(*id).unwrap();
            let c = tile(p.pos());
            assert!(
                !b.wood.contains(&c),
                "seed {} tick {}: fighter {i} is in the wood at {c:?}",
                b.seed,
                sim.tick()
            );
            if p.motion.displace_seq != hops[i] {
                hops[i] = p.motion.displace_seq;
                seen.jumps += 1;
                if p.faction_id() != Some(FactionId::Fire) {
                    seen.thrown += 1;
                }
            }
            if (-1..=1).any(|x| (-1..=1).any(|y| b.wood.contains(&(c.0 + x, c.1 + y)))) {
                let a = atan2((c.1 - b.centre.1) as f64, (c.0 - b.centre.0) as f64);
                seen.sides.insert(
                    ((a / std::f64::consts::FRAC_PI_4).round() as i64).rem_euclid(8) as usize,
                );
            }
        }
        for m in sim.mobs() {
            let c = tile(m.core.pos());
            assert!(
                !b.wood.contains(&c),
                "seed {} tick {}: {:?} is in the wood at {c:?}",
                b.seed,
                sim.tick(),
                m.kind
            );
            if (c.0 - b.centre.0).abs().max((c.1 - b.centre.1).abs()) <= 15 {
                if m.zombie.is_some() {
                    seen.companions += 1;
                } else {
                    seen.beasts += 1;
                }
            }
        }
    }
}

#[test]
fn nobody_ends_inside_the_bog_trees_wood() {
    let mut seen = Seen::default();
    for seed in 1..=3 {
        let b = bog(seed);
        for c in &b.camps {
            assert!(
                !b.wood.contains(c),
                "seed {seed}: a camp in the wood at {c:?}"
            );
        }
        for s in &b.arena.spawns {
            assert!(
                !b.wood.contains(&tile(*s)),
                "seed {seed}: a spawn in the wood"
            );
        }
        for (shift, spells) in [["ShoulderCharge", "Hook"], ["Tornado", "ForgetMeNotSeed"]]
            .into_iter()
            .enumerate()
        {
            let mut sim = fight(&b, shift + seed as usize, spells);
            play(&b, &mut sim, 900, &mut seen);
        }
    }
    println!("{seen:?}");
    // Floors at about a third of what was measured, so a quiet run cannot pass.
    assert!(
        seen.jumps >= 80,
        "blinks, charges, pushes and pulls: {seen:?}"
    );
    assert!(
        seen.thrown >= 60,
        "moved by something else than Fire's blink: {seen:?}"
    );
    assert!(
        seen.companions >= 300,
        "Plague companions beside the tree: {seen:?}"
    );
    assert!(seen.beasts >= 700, "wild mobs beside the tree: {seen:?}");
    assert_eq!(
        seen.sides.len(),
        8,
        "somebody pressed against the wood on every side: {seen:?}"
    );
}
