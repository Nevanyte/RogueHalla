# P-SCULPTED-CONTACT-1

## ID and outcome

P-SCULPTED-CONTACT-1 serves phase 3 items 16 and 16a, D10.
Tie each melee release to the delivered sector, keep impact frames local to
the struck figure and clear duplicate marks that mask the model. Match the
left-hand zombie release and the two-hand follow-through. Keep Last Stand
recognisable with a clear chest, face and weapon.

## Dependencies

codex/sculpted-footwork at 6f601ceed. Retain all confirmed cue clocks,
remote observations, motion banks, direction and projectile handoffs.

## Relevant legacy paths

- packages/client and packages/shared for attack, contact and status semantics
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.Fx.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/Thunderbrush/InkCanvas.Weapons.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedInkTests.cs

## New paths

A short brush accent on a confirmed release extends into the server-supplied
shape when the projected weapon is short. Keep it separate from the receipt
that a visible actor was struck. Preserve the existing projectile origin.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including generated metadata.

- Scripts/View/ArenaView.cs, ArenaView.Fx.cs and ArenaView.Thunderbrush.cs
- Scripts/Presentation/CombatSparks.cs, SpriteActorPresenter.Sculpture.cs,
  WishFxPresenter.Statuses.cs
- Scripts/Presentation/Sculpture/SculptedActor.Ink.cs
- Scripts/Presentation/Thunderbrush/InkCanvas.Weapons.cs, InkCanvas.Fields.cs,
  InkCanvas.Contact.cs, InkCanvas.Creatures.cs and InkCanvas.Reach.cs
- Tests/Editor/SculptedContact*Tests.cs
- This packet and its failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-TICK, C-INPUT, C-PARITY, D1, D2, D5, D6, D9, D10.
No prediction, server, policy, protocol or content changes.

## Behaviour to preserve

Respect the visible actor at the delivered position. Preserve culling,
release times, directions, damage numbers, indicators, reduced motion,
visibility, the fallback for missing art and the original weapon data.
Never infer an outcome from any of these visuals. In particular a missile
can disappear from observation without a hit. An unconfirmed preparation
cannot draw a release. A release cannot generate an impact by itself.

## Acceptance checks

- Draw a real short-limbed figure on its long observed axe sector. At release
  ink must cross the outer fifth on the aim line. Keep inside reach and angle.
- Sweep directions and movement cases with actual fitted rigs. Check the
  held projectile path, left hand, frame timing and full crowd budget.
- Keep the response on one struck figure. Exercise ordinary, strong, passive,
  blocked and cancelled cues. Preserve damage plates and public identity.
- Review native marks on 3D terrain, including Last Stand, and test WebGL.

## Validation commands

- scripts/gate.sh --quick --base 6f601ceed on the packet branch
- scripts/gate.sh --quick --base 6f601ceed --oracle packet/P-SCULPTED-CONTACT-1
- scripts/gate.sh --base 6f601ceed --oracle packet/P-SCULPTED-CONTACT-1 with local Postgres

## Risk and suggested model tier

Overdraw, false contacts, clipped blades and missing status information.
Inspect the same saved poses at both camera scales. Unity presentation.
