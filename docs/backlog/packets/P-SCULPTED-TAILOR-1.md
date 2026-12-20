# P-SCULPTED-TAILOR-1

## ID and outcome

P-SCULPTED-TAILOR-1 serves phase 3 items 16 and 16a under D10.
Let players inspect equipped colours and weapons on their actual sculpted hero. Give the account collection a recognisable brush border and small ownership seals with the full state in text.

## Dependencies

codex/sculpted-mapfit at 26474c89b. Extend the established collection, profile observer, actor bank, animation and held-tool registration. Preserve the comparison display.

## Relevant legacy paths

The read-only legacy collection and cosmetics display, WardrobeLook, WardrobeObserver, account snapshots, shared actor banks and the existing collection cards govern behaviour.

## New paths

Add a manual fitting camera, passive collection marks and editor tests. No network, required content, source model or catalogue change.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/UI/HubCosmeticsView.cs and HubCosmeticsView.Cards.cs
- Scripts/UI/WardrobeFittingView.cs and WardrobeCardInk.cs
- Tests/Editor/SculptedTailorOracleTests.cs (frozen), SculptedTailorTests.cs and SculptedTailorCardTests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Only an already confirmed, selected owner can see their equipped look. Never send an equip or purchase request from the preview. Preserve look clearing on profile loss, tab selection, focus, text sizing, scrolling, safe areas and all existing card operations.

## Acceptance checks

Use a disconnected fixture to exercise tab changes and unavailable state. Check actual 3D models, weapon fits, pose, dye and identity behaviour. Test layout in multiple viewports, camera release, missing resources and the shared hub, wardrobe and account tests. Visit a local WebGL session with the Rust server.

## Validation commands

- scripts/gate.sh --quick --base 26474c89b on the packet branch
- scripts/gate.sh --quick --base 26474c89b --oracle packet/P-SCULPTED-TAILOR-1
- scripts/gate.sh --base 26474c89b --oracle packet/P-SCULPTED-TAILOR-1 with local PostgreSQL

## Risk and suggested model tier

Medium. A leftover render target or stale profile could leave another visitor's fitted colours on screen. Preserve ownership checks, lighting, stage isolation and release. Unity graphics and client tier.

## Known traps

A tab selection must never purchase or equip anything. The common material and actor masks are shared. Keep preview choices local and clear only the manual stage that this panel creates.
