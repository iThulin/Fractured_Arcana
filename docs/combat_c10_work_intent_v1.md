# Combat C10: the Work intent (spec v1, 2026-11-28)

Status: BUILT in the Mac checkout (`/Users/ianthulin/Development/Fractured_Arcana`, branch `combat/c3-posts`), uncommitted on top of `596a3f4`. Not compiled, not played.

Follows `docs/combat_c5_c9_as_built_v1.md`, whose section 7 listed this as the main gap: nothing an enemy does to the board was shown as an intent.

## 0. What was there

An enemy's plan is an `EnemyIntent` with a kind (attack, ranged attack, channel, release, guard, imbue, shove). The nameplate draws a glyph per kind with a number, and a tooltip. Threat tiles are painted when the intent is revealed. By default the glyph shows and the number and tiles need a reveal.

The four board actions from C9 had no kind of their own:

| Action | Was shown as |
|---|---|
| Hammering a gate or wall | The attack it could not make |
| Opening a gate at a winch | The attack it could not make |
| The gate keeper closing the gate | Guard |
| The runner heading for the Signal Fire | Guard |

## 1. What is built

A new kind, `IntentKind.Work`. It is added after `Unknown` so no existing value changes.

- **Glyph:** a hammer, green. Green is not used by any other intent. No number beside it.
- **Title:** "Works an object".
- **Tooltip:** the intent's own sentence (`WorkNote`), written by whichever planner made it.
- **Tiles:** the tile it concerns is marked as a threat tile.
- **Always shown in full.** A Work intent is revealed from the moment it is planned. What is about to happen to the board is never hidden behind a reveal.
- **Stagger cancels it.** A Guard intent is exempt from stagger. A Work intent is not, so staggering the gate keeper stops the gate, and staggering the runner costs it a turn.

The four cases:

| Who | Marked tile | Tooltip |
|---|---|---|
| Melee enemy with no route, a winch in reach | The winch | "It cannot reach its target. It walks to the Gate Winch and opens the gate. If the way is already open when it acts, it attacks instead." |
| Melee enemy with no route, no winch | The thing it will hit | "It cannot reach its target. It walks to the Barricade Gate and hammers it for 5. If the way is already open when it acts, it attacks instead." |
| Gate keeper, a party unit within 4 tiles of the gateway | Both gateway tiles | "It closes the gate this turn, unless every one of your units is more than 4 tiles from the gateway when it acts. A unit standing in the gateway takes 6 damage and is thrown out." |
| Gate keeper, nobody near | None | "It mans the Gate Winch. It closes the gate on its turn once one of your units is within 4 tiles of the gateway." |
| Signal Fire runner | The fire | "It runs to the Signal Fire and lights it once it stands beside it. 2 more enemies then arrive 2 rounds later. It does not attack until the fire is lit, put out or broken." |

## 2. How the breach is telegraphed

`PlanIntent` now passes every plan through `TelegraphBreach`. A melee attack whose owner cannot walk to its mark on a long-wall map is turned into a Work intent at planning time, using the same two searches the mover uses at execution (`FindWinchToOpen`, `FindBreachTarget`). The mark is kept. At execution the melee path runs as before: it breaches if there is still no route, and attacks if the party opened the way in the meantime. The tooltip says so.

Plans run more than once a round, and the check is redone each time, so the intent follows the board: close the gate and the attack glyph on the enemies behind it turns into a hammer.

## 3. Files

| File | Change |
|---|---|
| `Scripts/Systems/Combat/Core/CombatManager.WorkIntent.cs` | new: `TelegraphBreach`, `ExecuteWorkIntent` |
| `CombatManager.EnemyIntents.cs` | the enum value, `EnemyIntent.WorkNote`, the label glyph, `PlanIntent` wrap, the `ExecuteIntent` case, Work stays revealed in the two places a plan's reveal is reset |
| `CombatManager.SignalFire.cs`, `CombatManager.GateKeeper.cs` | their planners return Work with a note and tiles |
| `CombatManager.TimeSight.cs` | lookahead rows for `light_signal` and `man_winch` |
| `UI/UnitNameplate.Intent.cs` | colour, title, tooltip, the hammer glyph, no number |
| `UI/UnitNameplate.cs`, `UI/HealthBarRoot.cs` | `IntentNote` carried to the plate, the "WORK" word |
| `UI/UITheme.cs` | `IntentWork` |

## 4. Known gaps

- A route check runs for every melee enemy on every planning pass on long-wall maps. It is one flood fill over about 200 tiles each. Not measured.
- A breach intent that turns back into an attack at execution strikes a unit that was not marked. The tooltip warns of it. The tile is not marked.
- The 3D label above a unit uses a plain dot for Work, because the label font is only known to cover a few glyphs. The nameplate draws the hammer.
- Cards and effects that read an intent's kind (redirects, reveals, the Chronomancer's timing cards) have not been checked against Work. An effect that only acts on attacks will now ignore an enemy that is busy hammering.
- Ranged enemies behind a closed gate are still not handled.

## 5. Verification owed (Magos)

1. Barrier fight, gate open: melee enemies show the attack glyph as before.
2. Close the gate: on the next plan the melee enemies behind it show the green hammer, with no number, and the gate piece they will hit is marked. The tooltip names it and the damage.
3. End the turn: they hammer it. Open the gate again before they act: they attack instead.
4. Reach fight, party far from the barricade: the keeper shows the hammer and "mans the Gate Winch". No tiles marked.
5. Move a unit within 4 tiles of the gateway: both gateway tiles are marked and the tooltip says the gate closes this turn.
6. Stagger the keeper: the gate does not close that turn.
7. Barrier fight: the runner shows the hammer and the fire's tile is marked.
8. An ordinary fight with no wall: nothing shows a hammer and nothing else has changed.
