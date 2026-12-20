# P-SCULPTED-REGISTER-1

## ID and outcome

P-SCULPTED-REGISTER-1 serves phase 3 items 16 and 16a under D10.
Reflow the sculpted launch register for both lines of career detail at maximum text size. Mark the currency with a broken bronze-and-gold coin. Keep the first run, queue and offline controls available.

## Dependencies

codex/sculpted-resourcestage at bed03d30d. Retain the sculpted hall, profile and text fitting infrastructure.

## Relevant legacy paths

packages/client/src and the existing account renderer in MatchHud.Accounts.cs. Read only the public profile as delivered.

## New paths

VictoryCoin.cs and focused editor tests.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/UI/LaunchScreenView.cs
- Scripts/UI/MatchHud.cs
- Scripts/UI/VictoryCoin.cs
- Tests/Editor/SculptedRegisterOracleTests.cs (frozen)
- Tests/Editor/SculptedRegisterTests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Keep profile format, balance, career record, callsign hints, input behavior, account loading, selections, pending and unavailable modes, action callbacks and classic layout unchanged. Keep lobby navigation independent from the left column.

## Acceptance checks

The frozen oracle requires the long balance, title and detail to have distinct text space. Exercise repeated scale and record changes, passive coin visibility, first-run guidance, the profile callback and small and wide canvases. Measure the menu, all five faction labels, visible ink separation, touch targets and account margins in Unity. Build the browser player and check the entry room and regional play.

## Validation commands

- scripts/gate.sh --quick --base bed03d30d on the packet branch
- scripts/gate.sh --quick --base bed03d30d --oracle packet/P-SCULPTED-REGISTER-1
- scripts/gate.sh --base bed03d30d --oracle packet/P-SCULPTED-REGISTER-1 with local PostgreSQL

## Risk and suggested model tier

Medium. Delayed account delivery, stale origins at the viewport limit and text overflow. Unity graphics and client tier.

## Known traps

The career field actually contains a newline. An empty and loaded profile can use the same view. Repeated layout must not accumulate offsets. Check the renderer itself and exclude zero-area placeholder characters from ink collision tests.
