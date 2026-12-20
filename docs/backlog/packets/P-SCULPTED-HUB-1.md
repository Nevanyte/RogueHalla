# P-SCULPTED-HUB-1

## ID and outcome

P-SCULPTED-HUB-1 serves phase 3 items 16 and 16a, D10.
Give the launch, wardrobe, guide and account screens a common ink finish with native interactive controls.

## Dependencies

codex/sculpted-loot at 7ccdda48d.

## Relevant legacy paths

- packages/client and packages/shared for factions, launch controls, records and cosmetics
- client-unity/UnityProject/Assets/Scripts/UI/LaunchScreenView.cs
- client-unity/UnityProject/Assets/Scripts/UI/HubGuideView.cs
- client-unity/UnityProject/Assets/Tests/Editor/LaunchScreenEditModeTests.cs

## New paths

Hub paint bindings, dry gold edge, carved seal and native UI tests.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including Unity-generated metadata.

- Resources/HubPaint
- Scripts/UI/HubPaint*.cs, LaunchScreenView.cs, HubGuideView.cs, HubCosmeticsView.cs, HubCosmeticsView.Cards.cs, HubProgressView.cs, AccountRecoveryView.cs and HubLobbyActivityView.cs
- Tests/Editor/SculptedHub*Tests.cs
- This packet and its failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9, D10.
No changes to simulation, observation, wire, input mapping or prediction.

## Behaviour to preserve

Retain native focus, hover, labels, house and weapon order, screen navigation, account ownership, disabled and recovery states. Preserve the hall, viewport rules and classic mode. Draw only facts and choices already provided.

## Acceptance checks

- Build and exercise the real launch panel and companion screens at compact and desktop sizes.
- Check selected, unavailable, loading and cancel controls, all five champions and all guide weapons.
- Verify no additional pointer targets and test scrolling and large text. Review the WebGL launch screen.

## Validation commands

- scripts/gate.sh --quick --base 7ccdda48d on the packet branch
- scripts/gate.sh --quick --base 7ccdda48d --oracle packet/P-SCULPTED-HUB-1
- scripts/gate.sh --base 7ccdda48d --oracle packet/P-SCULPTED-HUB-1 with local Postgres

## Risk and suggested model tier

Long labels, hit targets, scrolling, selection and cross-screen resource use. Unity presentation.
