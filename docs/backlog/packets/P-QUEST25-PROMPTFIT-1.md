# P-QUEST25-PROMPTFIT-1 — Separate the nearby quest caption layout

## 1. ID and outcome

P-QUEST25-PROMPTFIT-1 serves phase 3 items 16 and 16a. Keep the
approved shared quest and pickup button layout while bringing the
MatchHud quest partial back within the existing file size limit.

## 2. Dependencies

P-QUEST25-PAIRLABEL-1, the combined local client and Grand-Draft02.
The private parent 5e9838150 has tree 95592cd52c. The manager released
this mechanical extraction on 2026-12-20 after preflight found 819
lines in MatchHud.QuestRewards.cs. Preserve that input for comparison.

## 3. Relevant legacy paths

- packages/client/src/view/viewport.ts supplies the original overlay scale.
- packages/client/src/render/interact.ts renders interaction targets.
- The already tested Unity methods are the source for this extraction.

## 4. New paths

MatchHud.QuestPromptLayout.cs beside MatchHud.QuestRewards.cs in UI.
The Unity script metadata uses a new unique identifier.

## 5. Exclusive write scope

- docs/backlog/packets/P-QUEST25-PROMPTFIT-1.md
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.QuestRewards.cs
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.QuestPromptLayout.cs
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.QuestPromptLayout.cs.meta

## 6. Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY and docs/agent/READABILITY.md.
D1 presentation only. D2 harness verdict inapplicable. D5 no new
design. D6 disconnects unchanged. D9 Rust remains authoritative.

## 7. Behaviour to preserve

Move only FitQuestCaption and PromptExtraHeight with their comments.
Keep their bodies, call sites, key and pickup priority, observed quest
options, rectangle sizes and text fitting unchanged. Retain the tests
and all gate and file size rules. No new deviation or shared edit.

## 8. Acceptance checks

- The existing readability check fails on the starting 819-line file.
- Verify both extracted text ranges byte for byte and reconstruct the
  predecessor from the remaining bytes and the two moved ranges.
- Confirm the script identifier is unique and the partial shares the
  namespace and type. Recheck all protected tests and static checks.
- Run the approved cumulative gate after coordination. Compare both
  action buttons in the muted player when the new source is baked.

## 9. Validation commands

- `python3 scripts/readability_check.py` is the existing failing oracle.
- `bash client-unity/sync-net.sh --check`
- `bash scripts/gate.sh --base dfb86603b7b49f580c9d7e3dfb7ea052aadbedba --keep-going`
  with private PostgreSQL and muted Unity after the slot is released.

## 10. Risk and suggested model tier

Low risk C# partial extraction. The compiler must resolve the same
types and all other partial class members. Check the full Unity suite.
