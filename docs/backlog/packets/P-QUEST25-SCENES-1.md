# P-QUEST25-SCENES-1 — Quest directions and Storm Ink field animation

## 1. ID and outcome

P-QUEST25-SCENES-1 serves phase 2 item 13 and phase 3 items 16 and 16a.
The owner requested a muted visual pass through all 25 quests, their awards,
3D animation, minimap and in-game instructions on 2026-12-19.

## 2. Dependencies

The sculpted client at 87e219c8f includes the Warhorn, StillMind and
meditation guards. Port the remaining two display corrections from
P-QUEST25-AWARDS-1 to this stack. Use the active balance here.

## 3. Relevant legacy paths

- packages/client/src/ui/questLog.ts:57 and questModel.ts:314 for the tracker and map.
- packages/client/src/ui/buildModel.ts:154 for gains.
- DEV-040, DEV-043, docs/quests.md, docs/quests/README.md and the Top_25,
  Spell_Reworks and Augment_Tuning sheets govern the replacement board.
- The current producers in attempts/interactions.rs:276 and :354, choices.rs:6
  and rewards/inventory.rs:179 govern where each step and award land.

## 4. New paths

A viewer-specific direction in the existing objective text. Shared presentation
for the current action, the target on both maps and the HUD. Stage the visible
marks with articulated miniature sculptures in the established Fieldwork finish.
Add red checks and focused boundary and resource tests.

## 5. Exclusive write scope

- This brief and the frozen oracle files in the packet commit.
- Under crates/rh-sim/src, build_summary.rs, quest_view/board.rs,
  quests/board/attempts.rs and attempts/directions.rs, including focused tests.
- Under client-unity/RoguehallaNet/Net/Ui, Quest*.cs and their sync-net mirrors,
  plus client-unity/RoguehallaNet.Tests/Quest*Tests.cs.
- Under client-unity/UnityProject/Assets/Scripts, Net/MatchClient.cs,
  UI/Quest*.cs, UI/MatchHud.PlayerFlows.cs, UI/MatchHud.QuestRewards.cs,
  UI/TacticalMapController*.cs, UI/TacticalMapMarks*.cs, Presentation/WorldMarks.cs,
  Presentation/Fieldwork/*.cs, Presentation/Sculpture/SculptedActor.Visitors.cs,
  Presentation/SpriteActorPresenter.Visitors.cs, View/ArenaView*.cs and
  the ColiseumGatePresenter if the refreshed map requires it.
- UnityProject/Assets/Tests/Editor/QuestScenes*Tests.cs and Unity metadata for new files.

## 6. Contracts and references

R-AUTH, C-OBS, C-INPUT, C-TICK, C-RNG, C-PARITY, ADR 0008, D1, D2, D5, D6,
D9 and D10. Accepted contracts govern. Keep protocol, content and checkpoint
identities, player inputs, campaign rules, timing, prediction and RNG intact.

## 7. Behaviour to preserve

Preserve original briefs, rewards, owner-only offers and inventories, planning
secrecy, brush reveal range, turn-in reach and choice validation. Only currently
shown contacts may support a 3D mark. No hidden target lookups, fake hits,
speculative payouts, new walk commands or controls blocking terrain clicks.
Retain the 2D comparison path, urgent timers, journal and minimap gestures.
Use reduced-motion poses and release graphics with the arena.

## 8. Acceptance checks

- Demonstrate the stale next step, omitted 3D motion, indistinct map focus
  and missing earned gain on the base.
- Exercise each board entry, its action or passive trigger and its receipt,
  including remote deliveries, choices, hidden searches, holds and combat.
- Review fresh WebGL gameplay frames over time for all 25 with audio muted.
  Record the differences between arranged checkpoints and live input.
- Check track switching, focus priority, concealment, motion cancellation,
  150% text, narrow and wide layouts, map clicks and a stable renderer budget.

## 9. Validation commands

- cargo test --locked -p rh-sim --lib
- dotnet test client-unity/RoguehallaNet.Tests and bash client-unity/sync-net.sh --check
- Muted Unity EditMode and WebGL builds using the pinned Editor.
- scripts/gate.sh --quick --base 87e219c8f --oracle packet/P-QUEST25-SCENES-1
- scripts/gate.sh --base 87e219c8f --oracle packet/P-QUEST25-SCENES-1 with local Postgres.

## 10. Risk and suggested model tier

Cross-language owner facts, fog, observer replacement, overlapped labels and
overdraw in dense battles. Implementer-opus, reviewer-opus.
