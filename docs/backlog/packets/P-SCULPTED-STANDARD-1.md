# P-SCULPTED-STANDARD-1

## ID and outcome

P-SCULPTED-STANDARD-1 serves phase 3 items 16 and 16a under D10.
Recover the Unity editor checks for Coliseum standards that were silently skipped because their script had no valid asset identity.

## Dependencies

codex/sculpted-wayfinding at 74471bab3.

## Relevant legacy paths

- packages/client/src/render/zoneArt/bake.ts and artBase.ts for legacy Coliseum presentation context
- client-unity/UnityProject/Assets/Scripts/View/Regions/RegionProps.cs
- client-unity/UnityProject/Assets/Tests/Editor/ColiseumStandardPresentationEditModeTests.cs

## New paths

Independent editor import test in Tests/Editor/SculptedStandardOracleTests.cs.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including Unity-generated metadata.

- Tests/Editor/ColiseumStandardPresentationEditModeTests.cs.meta
- Tests/Editor/SculptedStandardOracleTests.cs
- This packet and its failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. The accepted records govern.
Leave Rust, public data, world geometry, prediction, game rules and the protocol unchanged.

## Behaviour to preserve

Keep every existing assertion, sprite, texture and runtime script unchanged. The intended difference is test discovery alone.

## Acceptance checks

- Demonstrate that the original import is missing and that the independent test fails.
- Import the old script into Unity with valid metadata. Check the path and type with the independent test and confirm the original tests run.
- Verify no asset has a reference to the malformed identifier and no existing asset shares the new identifier.

## Validation commands

- scripts/gate.sh --quick --base 74471bab3 on the packet branch
- scripts/gate.sh --quick --base 74471bab3 --oracle packet/P-SCULPTED-STANDARD-1
- scripts/gate.sh --base 74471bab3 --oracle packet/P-SCULPTED-STANDARD-1 with local PostgreSQL

## Risk and suggested model tier

Low risk. A silent omission in verification may be mistaken for passing tests. Unity client tier.

## Known traps

The fault is in the previous test script identity. The oracle must be in a different file. Unity generates replacement metadata in a disposable project. Do not edit YAML or import records manually.
