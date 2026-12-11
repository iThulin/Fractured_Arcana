# Combat C2b: approaches at a guard (spec v1, 2026-11-23)

Status: BUILT, not compiled, not played. Uncommitted on branch `combat/c1-slay-withdraw`, on top of `bb64d77`. **Supersedes part B of `docs/combat_c2_reach_and_field_board_v1.md`**, whose "slip past is always offered and pays nothing" was a strictly worse option.

Part A of that doc (reach and the larger board) was confirmed by Magos on 2026-11-23, "everything works and feels fine", and committed as `bb64d77`.

## 0. How the rule was reached

- Magos asked why a player would ever slip past instead of fighting. As first proposed, they would not: forcing removed the guard and paid everything, slipping paid nothing.
- First fix proposed: forcing a guard costs standing with its realm. Reading the code overturned it. `RestoreFromCombat` treats every won field fight, guards included, as a threat cleared for the realm: +10 influence in the province (`ProvinceInfluence.SiteClearedGain`) and +5 sentiment with the region's archmage.
- What the code does distinguish: whether the enemies were drawn from the resident archmage's own forces (`ArchmageFactionChance`, 0.35 to 0.45 for seven archmages, 0 for the Astrologer) or from the region pool. A slain patrol of an archmage's own already costs 10 sentiment.
- Ruled by Magos ("both", then "go ahead"): the situation decides, and a choice appears only where there is something to lose.

## 1. The rule

| Who holds the guard post | Approaches | Force it | Slip past |
|---|---|---|---|
| Region pool (brigands, beasts) | one, as before | guard removed, full pay, +10 influence, +5 sentiment | not offered |
| The archmage's own soldiers | two | guard removed, full pay, no influence, 8 sentiment lost with that archmage | a reach fight, no pay, nothing lost, the guard is shaken |

- **Shaken** is the existing SP3 state: the guard stays on its tile but no longer holds the six tiles around it, so the party can walk round. It can still be fought later.
- A forced fight is never a reach fight. Its objective is rolled once at the scout report and pinned; a reach roll becomes annihilate.
- Not offered on a vault garrison (it has to be beaten to reach the gate) or on an identified (pinned) fight, which carries no attribution.
- Losing or withdrawing leaves the guard as it was.

## 2. What the player sees

The scout report gains a note and a second button:

> These are [archmage]'s own soldiers.
> Force it: fight them. The guard is removed and you are paid. You lose 8 standing with [archmage] and gain no influence here.
> Slip past: get your leader and half your party across. No pay and no standing lost. The guard stays on its tile but no longer holds the ground around it.

Buttons: Retreat, Slip past, Force it. Every other fight shows Retreat and Engage as before.

## 3. Files

| File | Change |
|---|---|
| `Scripts/Systems/Overworld/Expedition/ExpeditionManager.GuardApproaches.cs` | new partial |
| `ScoutReportPanel.cs` | `OnAlternate`, `OfferApproaches`, the note label, the second button |
| `EncounterRouter.cs` | `GuardApproach`; a slip-past win skips the reward screen |
| `ExpeditionManager.cs` | five insertions: offer after the report shows, reset in `CommitCombat`, the slip branch in `RestoreFromCombat`, no influence deed and a sentiment loss for a forced realm guard |

All patches were exact single-match replacements. No save-graph change (`GuardShaken` already exists and is saved).

## 4. Acceptance (by play)

1. A guard whose report does not say "own soldiers": Retreat and Engage only, and a win pays and removes it as before.
2. A guard whose report says "own soldiers": three buttons and the note.
3. Slip past, win: back on the field with no reward screen, the guard still drawn on its tile, and the tiles around it walkable.
4. Slip past, lose or withdraw: the guard still holds its ground.
5. Force it, win: paid as usual, a toast names the standing lost, no "site cleared" influence toast, and the archmage's sentiment is 8 lower.
6. A forced fight never shows the reach banner.
7. A vault garrison shows no second button.
8. Fight an ordinary site right after a slip-past: it pays normally (the flag did not leak).

## 5. Known wrinkles

- The scout report rolls the composition each time it opens. Retreating and reopening can change whose soldiers hold the post, so a player can reroll away from, or toward, the choice. This is existing behaviour; pinning a guard's composition on first sight would fix it.
- The second approach appears on roughly four guards in ten, by the archmages' faction chances.
- Garrisons too strong to force, and missions dictated by what a guard stands on (bridge, pass), were discussed and left out of this build.

## 6. Starting values

Sentiment lost for forcing: 8 (a slain patrol is 10).
