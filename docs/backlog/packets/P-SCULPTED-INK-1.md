# P-SCULPTED-INK-1

## ID and outcome

P-SCULPTED-INK-1 serves phase 3 items 16 and 16a. Continue the owner-directed art overhaul.
Replace uniform weapon strokes on the sculpted cast with ink fitted to the body and attack pose.
Keep contact, aim and movement faithful to the match. The existing combat guides stay authoritative.

## Dependencies

Base codex/sculpted-motion at 1ed9d490e. Use existing sculpted hero and creature rigs, the original
brush batch, public actor state, observed time, release confirmations and the current palette system.

## Relevant legacy paths

- packages/client/src/render/FxView.ts lines 251–276, local effects
- packages/client/src/render/FxView.ts lines 297–303 and 486–524, cancellation, windup and swing
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.Thunderbrush.cs lines 64–180, visibility and cue ordering
- client-unity/UnityProject/Assets/Scripts/Presentation/SpriteActorPresenter.Sculpture.cs, projection and actor ownership

## New paths

A fitted set of painted attack paths in the existing presentation batch. Additional tests for
weapon-specific brush contacts, serial attacks, reduced motion, cancellations and moving actors.

## Exclusive write scope

Under client-unity/UnityProject/Assets with Unity-generated metadata where applicable.

- Scripts/Presentation/Thunderbrush/** and Resources/Thunderbrush/**
- Scripts/Presentation/Sculpture/** and Resources/Sculpture/Details/**
- Resources/Sculpture/Ink/** and the regional *.bytes under Resources/Sculpture whose release
  alignment needs correction, including RatOgre and Wyrmling. Preserve each original attachment hierarchy.
- Scripts/Presentation/SpriteActorPresenter.{Sculpture,Thunderbrush,Ink,CombatCues}.cs
- Scripts/View/ArenaView.{Thunderbrush,Ink}.cs and ArenaView.cs for passing the same observed
  actor archetype already seen by the hit guide at the three actor presentation sites.
- Tests/Editor/SculptedInkTests.cs and Tests/Editor/SculptedInk*Tests.cs except the frozen oracle
- Packet and oracle only at packet creation

## Contracts and references

C-OBS, C-INPUT, C-TICK, C-PARITY, R-AUTH, D1, D5, D6, D7, D9, D10 and ADR 0024.
Only visual accents change. Keep existing identity, authority, movement, timers and guide shapes.

## Behaviour to preserve

- Distinguish the moving figure, equipment, travel, observed facing and released aim. Use a stable
  visual anchor. Keep the footprint readable on the painted maps and avoid effects extending a telegraph.
- Only an actual observation can begin an action. Specific hit art follows its delivered target.
  Hidden, expired and cancelled actions cannot leave identifying trails on the map.
- Preserve reduced motion and the legacy comparison path, brush budgets and protection of labels.
- Read the existing weapon shape provider when available. Use the shared origin helper for chest
  and legacy rows. Keep these presentation data sources independent of the optional diagnostic overlay.
- Review rear-facing tail or blade poses against the committed attack direction. Keep any pose
  adjustment within its authored timing and keep its feet, root and hitbox independent of the artwork.
- A revised Rat Ogre lift may expose the bow beside the muzzle while keeping the original release line.

## Acceptance checks

- Present the walking Inquisitor and Executioner with matching palette, sword cue, seed and heading.
  At a fixed instant after release their stroke silhouettes must differ. This fails at base.
- Test hero and creature attacks with opposing motion, all observed headings, variations, order,
  low-effects settings, visibility, interrupted cues and bounded mesh use.
- Review release poses and contact on 3D terrain. Include staged and live local-client evidence separately.

## Validation commands

- scripts/gate.sh --quick --base 1ed9d490e on the packet branch
- scripts/gate.sh --quick --base 1ed9d490e --oracle packet/P-SCULPTED-INK-1 on implementation
- scripts/gate.sh --base 1ed9d490e --oracle packet/P-SCULPTED-INK-1 with local Postgres

## Risk and suggested model tier

High risk. Owner-requested art team with manager review. Check projection, draw order, brush count,
weapons changed during windup, delayed cues and the timing of impact accents.

## Known traps

Hero equipment and held mesh transforms differ by class and variant. Regional foes can share a weapon
code despite radically different anatomy. A drawn sword path never proves an attack landed.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedInkOracleTests.cs and its generated meta
