# P-SCULPTED-EMBLEMS-1

## ID and outcome

P-SCULPTED-EMBLEMS-1 serves phase 3 items 16 and 16a under D10. Give every
observed camp reward the painted silhouette of the corresponding gained stat,
preserving the colours, world footprint, reward identity and compact layout.

## Dependencies

codex/sculpted-foothold at e3e6f683f. Reuse the existing InkHud/Stats sheet and
the public key order used by CampBadges, CampAmountKey and the map.

## Relevant legacy paths

- packages/client/src/render/CampWards.ts and CampBuffs.ts
- client-unity/RoguehallaNet/Net/Ui/CampAmountKey.cs and CampBadges.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/CampRespawnLabels.cs
- client-unity/UnityProject/Assets/Scripts/UI/InkHudArt.cs

## New paths

One regression test for the painted camp row, its world size and its fallbacks.
Use no extra texture and no new input or visibility state.

## Exclusive write scope

Within client-unity/UnityProject/Assets, including editor-generated metadata.

- Scripts/Presentation/CampRespawnLabels.cs
- Scripts/UI/InkHudArt.cs
- Tests/Editor/SculptedEmblems*Tests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10.
Accepted records govern. Keep the client presentation-only and keep marks pooled.

## Behaviour to preserve

Existing observed camp and elite reward selection, order, text, colours, dim,
hidden and depleted states, crate, classic art and missing-art fallback.
No gameplay, input, simulation, protocol or prediction change.

## Acceptance checks

- Confirm all nine stat keys use the neutral, tintable brush slots in gained order.
- Check spacing for side-by-side marks and preserve world legibility across zoom.
- Verify unknown, unavailable and non-stat resources keep their fallback.
- Review the world over light and dark terrain, the map legend and a WebGL session.

## Validation commands

- scripts/gate.sh --quick --base e3e6f683f on the packet branch
- scripts/gate.sh --quick --base e3e6f683f --oracle packet/P-SCULPTED-EMBLEMS-1
- scripts/gate.sh --base e3e6f683f --oracle packet/P-SCULPTED-EMBLEMS-1 with local PostgreSQL

## Risk and suggested model tier

Stat and boost order differ. A boost index on a camp can show the wrong prize.
Unity client tier.

## Known traps

The HUD sets an explicit rectangle but SpriteRenderer uses the sprite's native
pixels per unit. Keep the .55-unit mark inside a .62-unit slot. The chest is a
separate indicator. Preserve the map key's shared lookup.
