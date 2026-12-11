# Placeholder intent markers — 2026-07-27 (TESTING SCAFFOLD, remove before ship)

Playtest report: *"I can't tell what the enemies are planning to do with the new system."* Correct —
the day's changes (behaviour tags, triggered abilities, per-school caster riders, the tier-2 AP and
movement economy) added a lot of hidden state and no way to read it. The floating intent label showed
`▲ 5` and nothing else.

**This is scaffolding, not art.** Tracked here so it gets removed rather than shipped.

## What it does
`UpdateIntentDisplay` now renders a second line under the intent glyph:

```
▲ 4
MOV9 AP4 PACK
```

Kill switch: `[Export] public bool ShowDebugIntentMarkers` on `CombatManager` (defaults true). Off
restores the exact previous one-line display. A one-time legend is dumped to the console and action
log the first time intents are planned.

**ASCII on purpose.** `IntentGlyph`'s existing comment warns the Label3D font is only known to cover
`✦ ✧ ● ◆ ▲ ►`. A tofu box is worse than no marker, so every new token is plain ASCII. The marker line
renders at 24pt while the glyph line stays 40pt — `Unit.SetIntentDisplay` gained an optional
`fontSize` parameter (default 40, so every other caller is unchanged).

## Token key
| token | meaning |
|---|---|
| `MOVn` | tiles it can cover on its next activation |
| `IMM` / `PLANT` | immobile chassis / held this turn (planted bulwark, rooted, frozen) |
| `APn` | action points |
| `CHG+1` | charge rider — +1 damage if it moves and arrives |
| `PACK` / `PACK+1` | pack rider; `+1` means the bonus is **live right now** |
| `FLANK` | scout — breaks off when 2+ player units crowd within 2 |
| `BLWK` | bulwark — plants while an adjacent ally is under half HP |
| `HUNTS-WEAK` | `melee_hunt_wounded` — targets lowest *current* HP, ignores nearest |
| `SPELL:x` | which school rider the channel releases |
| `ONDEATH:SPAWNn` | deathburst |
| `REQ+n(xN)` | requiem, with **live** stack count |
| `*ELITE*` | role marker, sorted to the front |

## The one non-obvious implementation detail
`PredictedMoveTiles` reads **`MaxActionPoints`, not `CurrentActionPoints`**. Intents are planned at
the *tail* of the enemy phase, when the budget is already spent — reading the current value would show
`MOV0` on everything for the whole player turn. It also returns 0 when `MayMove` is false, so a
planted bulwark reads `PLANT` rather than a movement figure it will not use.

## Sample rendering (simulated from the unit JSONs)
```
Soldier                  ▲ 5   MOV6 AP3
Defender                 ▲ 4   MOV3 AP2
Dire Wolf                ▲ 4   MOV9 AP4 PACK
Crag Ambusher            ▲ 4   MOV9 AP4 FLANK
Mire Lurker              ▲ 5   MOV9 AP4 HUNTS-WEAK
Bolt Sentry              ► 5   IMM AP2
Ember Adept              ✦ 8   MOV3 AP3 SPELL:ember
Wake-Keeper              ► 3   MOV6 AP4 REQ+2
The Final Service        ▲ 9   *ELITE* MOV3 AP2 ONDEATH:SPAWN2
The Seventh Layer        ▲ 8   *ELITE* MOV3 AP2 BLWK REQ+2
The Grand Turret         ► 7   *ELITE* IMM AP2 ONDEATH:SPAWN2
The Foregone Conclusion  ✦ 8   *ELITE* MOV3 AP3 SPELL:chrono ONDEATH:SPAWN1
The Storm's Argument     ► 6   *ELITE* MOV9 AP5
```

## Removal checklist (before ship)
- `ShowDebugIntentMarkers`, `_markerLegendLogged`, `BuildIntentMarkers`, `LogMarkerLegend` in
  `CombatManager.EnemyIntents.cs`
- the two-line branch in `UpdateIntentDisplay`
- **Keep** `PredictedMoveTiles` — real iconography will want it, and so will the scout report.
- **Keep** the `fontSize` parameter on `Unit.SetIntentDisplay` (additive, defaulted).

`archmage_unique_units_v1_2.docx` §11 already specifies the real UI contract this stands in for:
ability telegraph lines, charge/cycle indicators, aura extents, spent markers, and named nameplates
for Elite/Boss. This scaffold covers roughly the first two in the ugliest possible way.

## Not covered
- Aura extents on hover (no aura abilities are authored yet).
- The threat-zone overlay's tiered heat map still over-reports attack counts — the AP economy permits
  multi-attack but `RunEnemyTurn` executes one intent per enemy. Unchanged, still known.
