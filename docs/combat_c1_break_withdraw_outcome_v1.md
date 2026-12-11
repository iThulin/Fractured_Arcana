# Combat C1: slay, withdraw and the outcome record (spec v2, 2026-11-23)

Status: BUILT, not compiled, not played. Applied to the Windows working copy `D:\Development\Fractured Arcana` on top of `a12b54e` (`ui/daylight-glass`) as uncommitted changes. First stage of `docs/combat_overhaul_v1.md`. The file keeps its v1 name; v1 specced break points, which were dropped.

## 0. Rulings (Magos, 2026-11-23)

- Overhaul rulings CO1 to CO10 and CO12 at their defaults. CO11: no list of planned features, only a feeling from play that combat is not very interactive. All four readings accepted (no back-and-forth, the enemy does not respond, the board is inert, the hand solves the turn).
- Scope: the card engine stays out. In: a starter rebuild for Arcanist and Adept, a few enemy-movement cards for Arcanist and Chronomancer, reactions that are not shields.
- **Break points are dropped.** Magos: it reads as a smaller Age of Wonders 4 morale system, nothing in the game is built into that kind of system, and it would feel tacked on. Replaced by the `slay` objective: a stated goal, not a hidden threshold. Nobody breaks, anywhere.
- Withdraw gate, the half-health penalty and a new branch: defaults.
- Yielding and captives (overhaul CO9) lose their source. They need their own answer in the stage where courts read the fight result, most likely a `capture` mission.

## 1. The diagnosis, checked against live code (`a12b54e`)

| # | Claim | Verdict | Evidence |
|---|---|---|---|
| D1 | Every objective is won by killing | Confirmed | `CheckCombatEnd` declares victory on an empty board for every kind. Four kinds, all "outlast". |
| D2 | The roll is mostly annihilate | Confirmed | `battlefield_rotation.json`: skirmish 8 of 10, battle 5 of 10, siege 4 of 9, ambush 3 of 6. Of 256 region compositions, 1 authors an objective, 2 author waves, 0 name a map. |
| D3 | The fight reports one bool | Confirmed | `CombatCompleted(bool)` to `EncounterRouter.OnCombatFinished(bool)`. Eleven sites read `router.CombatWon` and nothing else. |
| D4 | Enemies never flee or yield | Confirmed | No flee, rout or yield in the intent code. |
| D5 | Small boards | Confirmed | 30 recipes, none above about 100 tiles. |

Card census (247 cards, 494 halves, classified by effect type name): 21% of halves are damage or defence only, 21% resource only, 59% do something on the board. Cards where both halves are only damage, defence or resource: Arcanist 23 of 38, Adept 12 of 24, Chronomancer 13 of 40, Druid 0, Enchanter 0, Elementalist 2 of 36. The Arcanist starter is 10 of 10 damage cards, 7 of them nothing else. Arcanist and Chronomancer have no card that moves an enemy. 172 halves are Reflex speed; 50 of those are defensive.

## 2. What was built

### 2.1 `slay`: kill the leader

A fifth objective kind. The fight is won when the leader falls. The enemies still standing are recorded as left on the field.

- **Who the leader is.** If the opening roster has exactly one elite or boss, that unit, unchanged. Otherwise the enemy with the most health (first in spawn order on a tie), promoted: its health is raised by half (`SlayLeaderHealthMult = 1.5`).
- **Why promotion.** The first design used only a composition's own elite. The data ruled that out: of 256 compositions, 4 have exactly one elite with two others, all in siege. Promotion makes every fight of three or more enemies eligible.
- **Needs three or more enemies.** A slay rolled or authored on a smaller fight runs as annihilate, with a log line.
- **Where it comes from.** Added to the global objective roll: battle weight 3 (was 0 of 10, now 3 of 13), siege weight 2 (2 of 11). Not in skirmish or ambush. An authored objective still wins over the roll.
- **What the player sees.** The leader's name plate reads "Name (leader)". The banner reads "Kill the leader: Name (18 / 27 health). The others flee when it falls." and tracks its health. The log states it when the enemies spawn.
- **Ordering.** The leader's death latches the objective victory and is declared inside `CheckCombatEnd`, so its death triggers settle first, like every other win.
- No enemy behaviour changes. The leader acts as it always did.

### 2.2 Withdraw

A button above the stop toggles, bottom right.

- **Offered** in fights on an expedition (the field). Not in debug or scripted fights, exams, the tutorial, the Sundering, the castle defence, a shard guardian fight or the Convergence. Fights launched from the strategic map or campus are left out in C1 because a withdrawal has no reader there yet.
- **Enabled** when it is your turn, the round is 2 or later, nothing is resolving, your wizard (or the first standing companion when the wizard is not fielded) stands on a deployment tile, and no enemy is adjacent to that unit. Otherwise the reason shows in text above the button.
- **Two presses.** The first shows the cost and turns the button into "Confirm withdraw". The second leaves.
- **Result.** No Anchor is spent. No rewards, no Marginalia kills. Living units carry their health out, halved (rounded up, never below 1) for units outside the deployment zone. Downed companions stay downed as in a won fight. On the field nobody is wiped, the place still stands and the expedition continues.
- The pause menu's forfeit is unchanged: still a loss.

### 2.3 The outcome record

`CombatOutcome` (transient, on `EncounterRouter.LastOutcome`, never saved): result (Victory, Withdrawn, Defeat), end kind (Annihilated, Objective, Withdrew, PartyDown, ObjectiveLost), objective kind, rounds, enemies fielded, killed and left, elite killed, party downed.

- Written just before `CombatCompleted` in all three endings. `CombatWon` and its eleven readers are unchanged.
- One log line per fight: `[Outcome] battle slay Victory Objective rounds=4 fielded=3 killed=1 left=2 partyDowned=0`. This replaces the hand tally of stage C0.
- Two readers so far: the router (no Anchor on a withdrawal) and the field (no wipe on a withdrawal).

## 3. Files

| File | Change |
|---|---|
| `Scripts/Systems/Combat/Encounters/CombatOutcome.cs` | new |
| `Scripts/Systems/Combat/Core/CombatManager.Outcome.cs` | new partial: slay, outcome, withdraw |
| `CombatObjectiveDef.cs` | `KindSlay`, known and implemented |
| `CombatManager.Objectives.cs` | death hook call, banner label, default label |
| `CombatManager.cs` | 6 insertions: withdraw signal, ticker start, record reset, slay size check, leader bind, publish in both declare tails |
| `EncounterRouter.cs` | `LastOutcome`; withdrawal skips the Anchor and has its own line and title |
| `ExpeditionManager.cs` | withdrawal branch before the defeat branch in `RestoreFromCombat` |
| `UI/CombatUI.cs` | `WithdrawPressed`, `BuildWithdrawBar`, `SetWithdrawState` |
| `Dev/CombatDebugLauncher.cs` | checkbox "Objective: kill the leader" |
| `Data/Encounters/battlefield_rotation.json` | slay in the battle and siege pools |

All patches were exact single-match replacements. Zero lines were deleted from live files. No save-graph change.

## 4. Deviations from v1 of this spec

- Break points, the `resolve` unit field and `EncounterDefinition.NoBreak`: not built (ruled out).
- `CombatTelemetry.EndFight` is unchanged. Its CSV has a fixed header, so the end kind goes to the `[Outcome]` log line only.
- The health carry-out on a withdrawal is a copy of the block in `DeclareVictory`, not a shared helper, to avoid restructuring a live tail. It is marked in a comment.
- Withdraw is limited to expedition fights.

## 5. Verification done and owed

Done, static only: every patch matched exactly once; brace and paren balance clean on all ten files; no em dash; the rotation JSON parses; every new symbol has a definition and a caller; no name collision for `CombatResult`, `CombatOutcome`, `CombatEndKind`.

Owed (Magos): `dotnet build` in Godot, which also writes the two `.uid` files. Then by play:

1. Debug launcher, three enemies, tick "kill the leader": one enemy shows "(leader)" with raised health, the banner names it and tracks its health, and killing it ends the fight as a victory with two enemies standing.
2. The same with two enemies: the log says it runs as annihilate.
3. A leader with a death trigger (a deathburst elite): the trigger resolves before the victory.
4. A field fight, round 1: the Withdraw button shows, disabled, with "You can withdraw from round 2."
5. Round 2, wizard away from the deployment tiles: "Move [name] back to where you deployed."
6. Wizard on a deployment tile with no enemy adjacent: press twice. Back on the field with the Anchor count unchanged, no rewards, the party not wiped, the site still there, companions who were outside the zone at half health.
7. Pause menu forfeit in a field fight still spends an Anchor.
8. Exam, castle defence and shard guardian fights show no Withdraw button.
9. The Withdraw stack does not overlap the stop toggles, the stack panel or the log on your monitor.
10. The log shows one `[Outcome]` line per fight. After 15 battle-tier fights, count how many ended `Objective`.

## 6. Open after play

- Leader health multiplier (1.5) and the roll weights are starting values.
- A promoted leader walks at the party like any other enemy. If slay fights feel like "focus the big one", the fix belongs to stage C4 (enemy goals: a leader that holds back), not to a number here.
- Whether Withdraw should cost a day.
