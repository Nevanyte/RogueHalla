# P-SCULPTED-WANDWORK-1

## ID and outcome

P-SCULPTED-WANDWORK-1 serves phase 3 items 16 and 16a under D10.
Give each of the five champions a distinct free-hand gesture for the
three confirmed wand motions. Anchor its small ink accent to the posed
wrist during preparation. Keep the active hand, release and pose order.

## Dependencies

codex/sculpted-portents at af7abb242. Uses the existing CH01 rigs, moving stride,
dynamic grip projection and visible preparation / release separation.

## Relevant legacy paths

- packages/client/src/render/PlayerView.ts and FxView.ts
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/
- client-unity/UnityProject/Assets/Scripts/Presentation/Thunderbrush/
- client-unity/UnityProject/Assets/Resources/Sculpture/

## New paths

InkCanvas.WandGather.cs and editor checks for the empty hand.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Resources/Sculpture/Eldra.bytes, Varr.bytes, Moss.bytes, Torven.bytes and Solvi.bytes
- Scripts/Presentation/Sculpture/SculptedActor.Ink.cs
- Scripts/Presentation/Thunderbrush/InkCanvas.Weapons.cs and InkCanvas.WandGather.cs
- Tests/Editor/SculptedWandwork*Tests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep the current wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

- Only a current visible wand preparation may draw the empty hand. Derive
  the accent from the current posed left-hand grip in the facing frame.
- Change only the left arm, forearm and hand quaternion samples inside
  the preparation. Keep original first, penultimate approach, release and
  recovery keys. Keep the other actions, equipment, geometry and timing.
- Leave the wand tip, contact, projectile, release sequence, reduced motion,
  actual stride, overshoot guard and server-supplied geometry intact.
- A cancelled or out-of-sight pose cannot sprout a phantom hand effect.
  Drop the extra ink on the low-detail path and in a crowd.

## Acceptance checks

- Freeze the missing posed wrist on all five casters. Prove three actions
  across eight headings and independent movement, including cancellation.
- Compare the held wand and root in the client on moving and stationary
  poses with both shape settings and both motion settings. Test the actor's
  reduced-motion setting itself in addition to the effects layer.
- Check every changed sample in the five banks. Render paired footage on
  five recorded maps using current deformed vertices. Compare the projected
  wrist region with no spell drawing. Inspect one WebGL route per champion.

## Validation commands

- scripts/gate.sh --quick --base af7abb242 on the packet branch
- scripts/gate.sh --quick --base af7abb242 --oracle packet/P-SCULPTED-WANDWORK-1
- scripts/gate.sh --base af7abb242 --oracle packet/P-SCULPTED-WANDWORK-1 with local PostgreSQL

## Risk and suggested model tier

A bright preparation should never be mistaken for an outgoing second projectile. Unity graphics and client tier.

## Known traps

The active hand can point away from the direction of travel. An equipment
change can invalidate a preparation. Do not paint a palm until the first
actual pose arrives. Effects can move even when an editor preview has
stale skin data. Inspect unadorned frames as an independent visual check.
