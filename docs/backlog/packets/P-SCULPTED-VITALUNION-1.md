# P-SCULPTED-VITALUNION-1

## ID and outcome

Phase 3, items 16 and 16a. Restore all ten earlier player HUD and stat emblem tests alongside the two newer overhead tests. Each original test suite must be discoverable with its existing NUnit full names.

## Dependencies

The local 04 full source at fb5ff005c44b397818abc341e3e28e4a5c9698b0 is the independent parent. The HUD tests from 76371560c are unchanged at f73b49741. The overhead tests are the sources in the 04 full reference. The historical stage 24 and 88 results and both unchanged 04 NUnit output files define the inventory.

## Relevant legacy paths

- packages/client/src/ui/championCombatHud.ts
- packages/client/src/render/PlayerView.ts

These are visual references for the player HUD and world figures. This packet has no gameplay port.

## New paths

- docs/backlog/packets/P-SCULPTED-VITALUNION-1.md
- client-unity/UnityProject/Assets/Tests/Editor/SculptedOverheadVitalsOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedOverheadVitalsOracleTests.cs.meta
- client-unity/UnityProject/Assets/Tests/Editor/SculptedOverheadVitalsTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedOverheadVitalsTests.cs.meta

## Exclusive write scope

The new paths above, plus the following two paths restored exactly as in the stage 75 tree.

- client-unity/UnityProject/Assets/Tests/Editor/SculptedVitalsOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedVitalsTests.cs

Keep the two original metadata files intact. Keep the later pair of sources exactly as received in the two new files. Only the two new metadata files receive new identities. Keep proofs outside this checkout.

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. Editor coverage only. No runtime code, active assets, filters, contracts, test bodies, assembly definition, gate, wire or protected paths may change.

## Behaviour to preserve

Both sets cover real UI elements. The earlier types are in Roguehalla.Client.Tests. The later types use the global namespace. File names distinguish the two inputs without renaming a class, method or case. Every original assertion and test parameter stays intact.

## Acceptance checks

1. The unchanged 04 XML pair is missing exactly the ten stage 24 names and includes the two stage 88 names. Capture that failure before repair.
2. Check all four files byte for byte against the original commits. Check the metadata identities through the private client tree.
3. Run the original SculptedVitals name filter in an isolated copy of the exact 04 project with only the six test paths changed. Require exactly twelve distinct passing full names, including the six parameter rows. Save XML, log and source hashes separately.
4. Verify both patch directions and all paths. The full combined gate is separately coordinated.

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Use the local database for the full run. The focused editor uses the project's pinned Unity binary in batch mode with -nographics -noaudio -runTests -testPlatform EditMode -testFilter SculptedVitals and isolated project, result and log paths.

## Risk and suggested model tier

Medium review risk because missing tests can give a green report. Use the default engineering tier and an independent source comparison.

## Known traps

Matching short names alone can lose the earlier namespace. A new script name must retain the original source text. An empty filter, incomplete case set or skipped test gives no evidence of recovery.
