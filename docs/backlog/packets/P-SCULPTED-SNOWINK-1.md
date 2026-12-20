# P-SCULPTED-SNOWINK-1

## ID and outcome

P-SCULPTED-SNOWINK-1 serves phase 3 items 16 and 16a under D10.
Separate the Rime Stalker's silhouette from pale snow. Pair a white crest with calmer blue shading, a cobalt brow, broken rosettes and an indigo brush on the tail.

## Dependencies

codex/sculpted-terrain at b87fcad2a. Build on the updated relief, fitted attacks and existing creature rig.

## Relevant legacy paths

Read-only reference to the current Shield action and Rime Stalker identity. The approach and hit samples follow the existing Rust content and client combat cue.

## New paths

Two editor test files. Reuse the existing invisible and visible figure paths.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Resources/Sculpture/RimeStalker.bytes
- Tests/Editor/SculptedSnowinkOracleTests.cs (frozen) and SculptedSnowinkTests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Change only albedo on existing body, neck and tail vertices. Retain the mesh, joints, highlights, leg colours, local supports, release frame and all seven animation clips. Keep status, visibility, locomotion and observation identifiers untouched.

## Acceptance checks

Render eight headings with a hero on the actual Frost surface, measure separation from the same view without the figure and compare three consecutive releases. Check transform streams at two zooms. Rerun the creature and player suites and sample all five local journeys.

## Validation commands

- scripts/gate.sh --quick --base b87fcad2a on the packet branch
- scripts/gate.sh --quick --base b87fcad2a --oracle packet/P-SCULPTED-SNOWINK-1
- scripts/gate.sh --base b87fcad2a --oracle packet/P-SCULPTED-SNOWINK-1 with local PostgreSQL

## Risk and suggested model tier

Low. The markings need to read from above without turning the white coat into a blue silhouette. Unity graphics and client tier.

## Known traps

During an observed attack the figure keeps the confirmed aim even while movement changes. Test that aim at release, independently of the walk direction.
