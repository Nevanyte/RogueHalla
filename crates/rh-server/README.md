# rh-server: the live match server

The authoritative server. tokio and axum serve WebSocket (WSS) connections; each match is a room, one tokio task that
owns its `Sim`, its seats and its pacer. The server is a thin adapter between sockets, the wall clock and hosting on one
side and the deterministic core (`rh-sim`) on the other. Client input is untrusted: decode, `validate`, then
`Sim::submit`. Admission refuses a protocol or content-hash mismatch.

## Where it sits

It calls `rh-sim`, `rh-protocol`, `rh-policy` (fill bots), `rh-headless` (arena loading), `rh-mapdress` (map dressing)
and, with the `postgres` feature, `rh-persist`. Its clients are the Unity build and `rh-load`.

## Entry points

- `src/main.rs`: the command line; the file header lists every flag. `src/startup/` holds what `main` calls: flag
  parsing, settings, the database connect, the first-playable profile.
- `src/lib.rs`: the module list.
- `src/director.rs` (and `src/director/`): admission, room placement, session resume, and off-tick handling of results.
- `src/room.rs` (and `src/room/`): one match task. `src/pacer.rs` is its fixed-step clock.
- `src/conn.rs`, `src/outbox.rs`, `src/wire.rs`: the per-connection path (frame guards, slow-client isolation,
  sim-to-wire conversion; `src/wire/tests/` holds the wire tests by topic).
- `src/lobby.rs`, `src/bot_fill.rs`, `src/map_pool.rs`: lobby rules, bot fill, map making and dressing.
- `src/control.rs`: the loopback-only `/control/*` API. `src/api.rs` and `src/api/`: the account API.
- `src/bin/wirebench.rs`, `src/bin/densitybench.rs`: benchmarks (need `--features bench`). `web/probe.html`: the browser probe.

## Run and test

```sh
cargo run --release -p rh-server -- --bind 127.0.0.1:7777 --self-signed --control 127.0.0.1:7778
cargo test -p rh-server
RH_SKIP_PG_TESTS=1 cargo test -p rh-server                     # what the gate sets when there is no database
DATABASE_URL=... cargo test -p rh-server --features postgres   # adds pg_e2e, lease_conformance and the account flows
```

Features: `postgres` (durable results and the account API), `bench`.

## Saved natural maps

With `--natural-geography` each match takes one of the maps committed in `maps/natural/` and built into the binary, in
shuffled order, each once before any repeats within one server process (a restart shuffles afresh); no map is generated. `--natural-seed N` generates that one layout live, and
`--natural-live` (development) a random live pool.

```sh
# Measure, draw and rank candidates (run again with the same folder to go on where it stopped).
cargo run --release -p rh-server --example map_atlas -- candidates 1 2000 <out-dir> [--threads N]
cargo run --release -p rh-server --example map_atlas -- sheet <dir> <seed>...        # large pictures of a shortlist
cargo run --release -p rh-server --example map_atlas -- save <out-dir> crates/rh-server/maps/natural <seed>...
cargo run --release -p rh-server --example map_atlas -- check
# Try a hand touch-up (maps/natural/<seed>.touch; format: docs/backlog/packets/P-MAP-ATLAS-2.md) on a passing
# candidate; the picture is <out-dir>/touched/<seed>.png. `save` replays the `.touch` files beside the maps and refuses
# to lose one (`--drop-touch <seed>` says it is meant); `check` replays them on the stored untouched maps.
cargo run --release -p rh-server --example map_atlas -- touch <out-dir> <seed> <file>
# After a generator change: which saved maps no longer match it (they still serve as saved).
cargo test --release -p rh-server --lib saved_maps_match_the_generator -- --ignored
```

## Rules

Local rules: [AGENTS.md](AGENTS.md). Admission, auth, the account API and the control surface are security work.
Persistence stays off the tick.
