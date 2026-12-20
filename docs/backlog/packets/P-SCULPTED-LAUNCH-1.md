# P-SCULPTED-LAUNCH-1

## ID and outcome

P-SCULPTED-LAUNCH-1 serves phase 3 items 16 and 16a, D10. Keep one visible head
per delivered projectile. Let the brush pull from the actual bow or staff towards
the launch line without extending the weapon's reach or moving the missile.

## Dependencies

codex/sculpted-company at 8fcc84944. Fieldbook, sculpture trace library, the
existing ground and height projection and server-confirmed attack events.

## Relevant legacy paths

- packages/shared/src/weapons.ts lines 100–109 for the ranged weapons
- crates/rh-sim/src/systems/projectiles.rs lines 81–102 for authoritative launches
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs for shot heights and ordering
- client-unity/UnityProject/Assets/Scripts/Presentation/Thunderbrush/InkCanvas.Battle.cs for the duplicate arrow

## New paths

Split-tip ink wakes for native projectiles and a short stroke at the released grip.
Keep the traditional projectile path available for the existing fallback renderer.

## Exclusive write scope

Under client-unity/UnityProject/Assets, with generated Unity metadata.

- Scripts/View/ArenaView*.cs for routing the displayed shot
- Scripts/Presentation/Thunderbrush/InkCanvas*.cs
- Scripts/Presentation/Sculpture/SculptedActor.Ink.cs
- Scripts/Presentation/Fieldwork/FieldObjects.Camp.cs
- Tests/Editor/SculptedLaunch*Tests.cs
- This packet and its failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-TICK, C-PARITY, D1, D2, D5, D6, D9, D10, ADR 0024.
No aiming, collision, input, visibility, protocol, ledger or prediction changes.

## Behaviour to preserve

WorldPoint, ProjectileDrawPoint, heading, time, height, root, palette and
owner visibility all use existing observations. Keep original ground shadows and
sensor overlays. A bare windup, hidden actor or cancellation cannot emit a shot.

## Acceptance checks

- Native missiles have one head. A lighter tail stays behind it on every bearing.
- The short discharge and actual flight have separate clocks and no shared state.
- Inspect the same ranged shots with and without the native body. Check all five
  champions, NPC attacks, two hitbox modes, independent movement and aim,
  repeated releases, reduced motion and local Unity Web playback.

## Validation commands

- scripts/gate.sh --quick --base 8fcc84944 on the packet branch
- scripts/gate.sh --quick --base 8fcc84944 --oracle packet/P-SCULPTED-LAUNCH-1
- scripts/gate.sh --base 8fcc84944 --oracle packet/P-SCULPTED-LAUNCH-1 with local Postgres

## Risk and suggested model tier

High. Manager and artist review. A convincing effect must keep the actual projectile legible.

## Known traps

Painting a complete procedural arrow over a projected native mesh gives it two
points. The launch line can pass above or below the visible nock because of the
camera. The ground coordinate is immutable. Do not infer a hit or draw a beam
to an assumed target. Keep the existing resource fallback separate.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedLaunchOracleTests.cs and its generated meta
