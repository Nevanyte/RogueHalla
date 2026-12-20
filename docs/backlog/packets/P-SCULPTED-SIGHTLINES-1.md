# P-SCULPTED-SIGHTLINES-1

## ID and outcome

P-SCULPTED-SIGHTLINES-1 serves Phase 3 item 16. Keep a camp plaque and ward or respawn text clear of visible fighters when their lower body crosses the camp. Protect the first obstructed frame and keep smooth motion elsewhere.

## Dependencies

Local Grand03 anchor 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 with tree 3c05f96585ac990260e5861bce69448e10f660d3. The frozen client and Grand-Draft02 stay unchanged. This is an independent packet for the camp and player presenters.

## Relevant legacy paths

packages/client/src/render/CampBuffs.ts selects active reward badges. packages/client/src/render/CampWards.ts draws the ward and respawn labels. Preserve their existing Unity visibility and selection rules.

## New paths

- docs/backlog/packets/P-SCULPTED-SIGHTLINES-1.md
- client-unity/UnityProject/Assets/Tests/Editor/SculptedSightlinesOracleTests.cs and matching .meta

## Exclusive write scope

The new paths and

- client-unity/UnityProject/Assets/Scripts/Presentation/CampRespawnLabels.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/SpriteActorPresenter.cs
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs

Only line 174 of ArenaView is released, in writing by Quests and the manager at 12:41 UTC on 2026-12-20.

## Contracts and references

R-AUTH, C-OBS, C-INPUT, ADR 0008, Phase 3 item 16. This change affects presentation only. The existing Rust observations, geometry and commands remain authoritative.

## Behaviour to preserve

Respect hidden labels, current visibility and final death. Preserve names, overhead combat cues, ward transitions and reduced motion. Do not query a server actor or change targeting, collision or rewards.

## Acceptance checks

Use a real fitted figure, body rectangles, an arriving blocker and existing badge stability tests. Exercise the same course at two sizes. The only ArenaView change is the HeaderRectSource delegate. Retain PresentNpcFigure and ObserveShellRenewals verbatim.

## Validation commands

- Run Unity EditMode filter SculptedSightlinesOracleTests on unmodified and proposed client sources.
- Run CampLabelStableEditModeTests, CampWardTextGlideEditModeTests and CampLabelsHiddenFix4EditModeTests.
- scripts/gate.sh --quick --base 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 --oracle packet/P-SCULPTED-SIGHTLINES-1
- scripts/gate.sh --base 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 --oracle packet/P-SCULPTED-SIGHTLINES-1 with local PostgreSQL.

## Risk and suggested model tier

Unity client presentation and review. Check first-frame movement and badge fade in a crowd. A nearby fighter name can still cross another fighter.

## Known traps

The sculpted source predates two Quest presentation changes. Replacing the full ArenaView file would lose those changes. Keep the camp shape separate from the head band used for combat cues.
