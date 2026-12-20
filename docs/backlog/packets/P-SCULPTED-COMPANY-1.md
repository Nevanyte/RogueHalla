# P-SCULPTED-COMPANY-1

## ID and outcome

P-SCULPTED-COMPANY-1 serves phase 3 items 16 and 16a, D10. Match the six ranged
field figures to their weapons and release poses. Let visible noncombatants
acknowledge encounters and confirmed exchanges when their public state supports it.

## Dependencies

codex/sculpted-brace at ede91495a. Existing field figures, visible collections,
owner trade and quest state, actor lifetime and confirmed attack cues.

## Relevant legacy paths

- packages/shared/src for mob, trader and quest definitions
- packages/client/src for field characters and projectile rendering
- crates/rh-sim/src/traders/runtime.rs for the two merchants and owner receipt state
- client-unity/RoguehallaNet/Net/Collections.cs for owner-visible fields
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/FieldRig.cs for stored poses

## New paths

Revised RH01 poses and attachment traces, small field gesture presenter and editor proofs.

## Exclusive write scope

Under client-unity/UnityProject/Assets, with Unity-generated metadata as necessary.

- Resources/Sculpture/{FlameCaller,FrostbowSentry,MiasmaWitch,Pardoner,RatOgre,RotMonk}.bytes
- Resources/Sculpture/Ink/Traces.bytes
- Scripts/Presentation/Sculpture/**, Scripts/Presentation/Fieldwork/**
- Scripts/Presentation/WorldMarks.cs and Scripts/Presentation/SpriteActorPresenter*.cs
- Scripts/View/ArenaView*.cs for supplying existing observations to the presenter
- Tests/Editor/SculptedCompany*Tests.cs
- Packet and failing oracle at creation only

## Contracts and references

R-AUTH, C-INPUT, C-OBS, C-TICK, C-PARITY, D1, D2, D5, D6, D9, D10.
All original confirmation, visibility, movement and timing rules remain with Rust.

## Behaviour to preserve

The release key, attack identity, ordered sequence, gait, orientation, target and
projectile remain independent of local visuals. Never request, predict or resolve
an exchange from a gesture. Do not create cues from a hidden actor, historical
receipt, or an unconfirmed local request.

## Acceptance checks

- Nocked arrows leave at release for all three repetitions. Review the other
  hand and tool attachments, ranged firing poses, moving figures and ink origins.
- Use a restrained idle greeting and only supported owner receipts. Check initial
  snapshots, repeats, visibility, retirement, action precedence and reduced motion.
- Check overhead readability in the actual 3D world and load a Unity Web build.

## Validation commands

- scripts/gate.sh --quick --base ede91495a on the packet branch
- scripts/gate.sh --quick --base ede91495a --oracle packet/P-SCULPTED-COMPANY-1
- scripts/gate.sh --base ede91495a --oracle packet/P-SCULPTED-COMPANY-1 with local Postgres

## Risk and suggested model tier

High. Artist with manager review. Review at gameplay scale while moving.

## Known traps

The held arrow is part of the figure. Leaving it nocked duplicates the server's
projectile. An old trade flag is present on reconnect. A merchant slot can be reused
after a visibility gap. Keep decoration out of combat, fog and hit decisions.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedCompanyOracleTests.cs and its generated meta
