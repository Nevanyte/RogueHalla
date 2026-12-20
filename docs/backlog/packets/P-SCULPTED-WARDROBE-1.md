# P-SCULPTED-WARDROBE-1

## ID and outcome

P-SCULPTED-WARDROBE-1 serves phase 3 items 16 and 16a. Bring the existing cosmetic catalogue
to the five sculpted champions, in the launch room, collection and arena. Use the current
server-confirmed profile for owner-only dress. Preserve the existing shop and account flow.

## Dependencies

codex/sculpted-performances at e1d29e618. Current CH01 hero banks, account snapshot,
catalogue, sculpted arena, Guild Hall and the original dressing studies.

## Relevant legacy paths

- packages/client/src/hub/hubAvatar.ts lines 15–22 for the loaded profile and owned look
- packages/client/src/ui/hub/wardrobePanel.ts lines 27–77 for slot and preview presentation
- packages/client/src/render/PlayerView.ts lines 335–360 for clothes, outlines, titles and trails
- client-unity/RoguehallaNet/Net/AccountHubFlow.cs for the available owner observations

## New paths

Wardrobe preview, material masks, decorative trails and editor checks.

## Exclusive write scope

Under client-unity/UnityProject/Assets with Unity-generated metadata where applicable.

- Resources/Wardrobe/** and Resources/Sculpture/Figure.shader
- Scripts/Presentation/Wardrobe/**, Scripts/Presentation/Sculpture/** and
  Scripts/Presentation/SpriteActorPresenter.Sculpture.cs, SpriteActorPresenter.Wardrobe.cs
- Scripts/UI/GuildHall/**, Scripts/UI/HubAtriumView.GuildHall.cs, Scripts/UI/HubArtworkAssets.cs,
  Scripts/UI/HubCosmeticsView*.cs and Scripts/UI/MatchHud.Accounts.cs
- Scripts/View/ArenaView.cs, Scripts/View/ArenaView.Wardrobe.cs and Scripts/Net/MatchClient.cs
  for passing through public display information only
- Tests/Editor/SculptedWardrobe*Tests.cs
- Packet and oracle only at packet creation

## Contracts and references

C-OBS, C-INPUT, C-PARITY, D1, D5, D6, D7, D9, D10, R-AUTH. No wire or account changes.
The current port has no remote-equipped word in the presentation feed.

## Behaviour to preserve

- Only display an equipped item in its own slot on a confirmed owned profile. Clear it on
  ownership loss, replacement, room teardown and pooled actor reuse. Never infer another
  player's collection. Browsing the public catalogue does not grant an item.
- Preserve character readability, hand attachments, attack marks, status and hit colours.
  No new focus, input, pricing, mutations, unlocks, progression or player state.
- Keep existing controls, labels and native action states. Support reduced motion.

## Acceptance checks

- The public collection currently has no image for skin-crimson. Freeze this failure. Test all
  57 identities and unknown IDs, confirmed equipment, refusal to leak it and clearing on reuse.
- Exercise the five banks and all compatible cosmetics with the real presentation path. Preserve
  material, draw order, silhouette, motion and depth. Review current Unity and WebGL output.

## Validation commands

- scripts/gate.sh --quick --base e1d29e618 on the packet branch
- scripts/gate.sh --quick --base e1d29e618 --oracle packet/P-SCULPTED-WARDROBE-1 on implementation
- scripts/gate.sh --base e1d29e618 --oracle packet/P-SCULPTED-WARDROBE-1 with local Postgres

## Risk and suggested model tier

High. Owner-requested artists with manager review. Cosmetic presentation must be cheap on
the Web client. Check shader fallbacks and avoid allocations in steady arena rendering.

## Known traps

A catalogue entry is visible before it is owned. The hub and the arena share materials.
Only the local player has personal observations available in this port. Pooled actors
must never inherit a prior owner's style. Low motion should not leave frozen trails.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedWardrobeOracleTests.cs and its generated meta
