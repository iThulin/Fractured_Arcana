# Combat C2: reach and the larger board (spec v1, 2026-11-23)

Status: part A BUILT, not compiled, not played. Part B is a proposal. Applied to the Windows working copy on branch `combat/c1-slay-withdraw` (on top of `9e1cc07`) as uncommitted changes. Second stage of `docs/combat_overhaul_v1.md`.

C1 (`docs/combat_c1_break_withdraw_outcome_v1.md`) was confirmed by Magos on 2026-11-23: "everything works, and plays well". He committed it as `9e1cc07`.

## 0. The case against, first

1. **Reach with no defender is a footrace.** The enemies start in the middle and walk at the party, as they always do. Nothing stays behind to hold the marked ground. If the party can simply walk around them, the fight is solved by movement cards and nothing else. The fix is an enemy that holds ground, which is stage C4 (enemy goals). C2 will show whether it is needed sooner.
2. **The recipes were authored for the small board.** Feature lengths are absolute (a ridge of 7, a wall band of 6). On a board two steps larger they no longer span it, so an archetype's thesis can leak: the Kiln's corridor gains a way round, the Spine's ridge can be walked past. This is the main thing to look at in play.
3. **Bigger boards make longer fights.** Reach is meant to be 5 to 7 rounds. If it runs longer, shrink the growth before touching anything else.

Confidence that reach is worth having: moderate-high. Confidence that it plays well on the first build: moderate.

## A. Built: the reach objective and the larger board

### A1. The rule

A sixth objective kind, `reach`. At each round boundary (after the enemy phase, where every objective is judged), the fight is won if:

- the party's leader stands on the marked ground (the wizard, or the first standing companion when the wizard is not fielded), and
- at least half the living party, rounded up, stands on it (the leader counts toward the half).

"Party" is the wizard and companions. Summons, spirits, constructs, wildlife, a ward and doors do not count. Nobody leaves the board: a unit that arrives early has to survive there until the rest arrive. Killing every enemy still wins.

### A2. The board for a reach fight

Set by `CombatManager.ConfigureGridForReach` before the map generates:

| Knob | Value | Effect |
|---|---|---|
| `BoardGrow` | 2 | Hexagon radius 5 becomes 7 (91 to 169 tiles). Rectangles and blobs gain 4 width and 3 height. Siege recipes and the halls keep their size. |
| `ForcedDeploymentId` | `line` | The plain deployment, so the party starts at its own anchor. |
| `EnemySpawnOverride` | `midpoint` | The enemy starts in the middle of the board, on whatever the recipe built there. |
| Marked ground | `enemy_anchor`, radius 2 | The far side, where the enemy would normally start. Drawn with the existing gold zone overlay. |
| `MustReachToken` | the marked ground | If the party cannot walk there, a path is carved, the same way spawn connectivity is. |

If the enemy cannot be seated in the middle, the existing deployment guarantee puts it back on its own anchor, which is then the marked ground.

### A3. Where it appears

- The roll: battle weight 2 (2 of 15), ambush weight 2 (2 of 8). An authored objective still wins over the roll.
- Debug launcher: "Objective: reach the far side (larger board)".
- Only reach fights get the larger board in this stage.

### A4. What the player sees

Banner: "Get [leader] and half your party to the marked ground: 1 / 2 there, [leader] is not there yet. Checked at the end of each round." It updates as units move.

### A5. Files

| File | Change |
|---|---|
| `Scripts/Systems/Combat/Core/CombatManager.Reach.cs` | new partial |
| `Scripts/Systems/Combat/Terrain/HexGridManager.Reach.cs` | new partial: the three knobs |
| `CombatObjectiveDef.cs` | `KindReach` |
| `CombatManager.Objectives.cs` | zone overlay for reach, banner label, boundary call, default label |
| `CombatManager.cs` | one call in `ConfigureAndGenerateMap` |
| `CombatManager.Outcome.cs` | the tick also refreshes the reach banner |
| `HexGridManager.Recipes.cs`, `.Spawns.cs`, `.cs` | one call each; the spawn fallback also covers an overridden enemy seat |
| `Dev/CombatDebugLauncher.cs` | the checkbox |
| `Data/Encounters/battlefield_rotation.json` | reach in the battle and ambush pools |

All patches were exact single-match replacements. No save-graph change. With the knobs at their defaults a map generates exactly as before.

### A6. Acceptance (by play)

1. Debug launcher, tick reach, a hexagon recipe (for example `arcane_meadow`): the log shows `[Board] ... grown by 2`, the enemy starts mid-board, and gold ground is marked on the far side.
2. The camera, the water plane and the far terrain still frame the larger board.
3. Walk the wizard and half the party onto the gold ground and end the turn: after the enemy phase the fight is won with enemies alive.
4. The wizard alone on the gold ground, in a party of three or more, does not win.
5. Kill everything instead: still a victory.
6. Try `kiln`, `spine`, `courtyard`, `ford` and `causeway` with reach: note where the larger board lets the party walk round the feature the map is about.
7. A wilderness recipe with a lake or river: the marked ground can be walked to.
8. A slay fight and an ordinary fight still play on the small board.
9. Count the rounds a reach fight takes. Target 5 to 7.

### A7. Starting values

Board growth 2. Zone radius 2. Half the party, rounded up. Roll weights 2 and 2.

## B. Proposed, not built: approaches at a guard

This is where "the cause picks the mission" starts. A guard is the one place in the field with a ready-made second outcome.

### B1. What exists (read from live code)

- A guard is fought from the tile beside it through the scout report (`OpenScoutReport`).
- A guard holds its own tile and the ground around it. `GuardShaken` already exists: a shaken guard holds only its own tile, so the party can walk round it. An overworld spell sets it today.
- The site card for a guard reads "Guard: holds the ground around it. Beat it to pass, or go around".

### B2. Proposal

The scout report for a guard offers two buttons:

| Approach | Fight | On a win | Pays |
|---|---|---|---|
| **Force it** | as today (the roll, minus reach) | the guard is removed | gold, splinters, materials, a card |
| **Slip past** | reach | the guard is shaken: it still stands on its tile, but no longer holds the ground around it | nothing |

A shaken guard can still be forced later for its spoils. Losing either fight is a loss as today. Withdrawing leaves the guard as it was.

Needs: a flag on the router for a slip-past fight (no reward screen, the guard is shaken and not consumed), one branch in `ExpeditionManager.RestoreFromCombat`, the second button in `ScoutReportPanel`, and the site card line. None of these files has been read closely yet.

### B3. Also in this part

A patrol that catches the party gets "get clear" (reach) as its mission instead of a roll. Until then the ambush roll carries reach at weight 2.

## Rulings needed

| # | Question | Default |
|---|---|---|
| R1 | Reach needs the leader plus half the living party | Yes |
| R2 | Judged at the round boundary, after the enemy phase | Yes |
| R3 | Only reach fights get the larger board for now | Yes |
| R4 | Slip past shakes the guard and pays nothing | Yes |
| R5 | A shaken guard can still be forced later for spoils | Yes |
| R6 | Build part B after part A is played | Yes |
