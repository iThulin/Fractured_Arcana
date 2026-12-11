# Session log 2026-11-22: Shardfall H6d, the pact

Mac checkout, branch `ui/daylight-glass`, uncommitted over `81b4f8c` together with H6a to
H6c (`claude/session_log_2026-11-22_shardfall_h6abc.md`). No build run yet.

## Rulings (Magos, 2026-11-22)

| # | Ruling |
|---|---|
| R6 | **Restoration is the true ending.** It needs all six shards. The Convergence still opens on resolved seats in any timeline, and Harness and Synthesis can be won early, but they are lesser outcomes and the game keeps pointing back to the seal. This changes how those two paths are written in `docs/convergence_finale_spec_v1.md` and `docs/main_story_outline_v1.md` (not yet edited). The gate is built when the paths are (finale stage I2 and later). |
| R7 | Ascension is a **pact of weighted switches**: one world rule per shard held, any combination, and the weights must add up to at least a floor. Not a ladder. |
| R8 | The six draft world rules are accepted as a starting point. |

## Built (`Scripts/Data/FeatureBuilders/Ascension.cs`, `Claude outputs/shardfall_h6/apply_h6d.py`)

| Rule (key) | Weight | What it does | Hook |
|---|---|---|---|
| Rivals answer in kind (axiom) | 1 | For each overworld spell the guild casts, a realm carries out its plan once more at the next new moon, three at most | `Ascension.NoteCast` from `OverworldSpellManager` and `CastleManeuvers.Cast`; spent in `ChoosePlans` |
| Courts are bound together (binding) | 1 | An offence against a court is also heard, as a minor one, in every bordering court | `CouncilEcho.EmitDeed` |
| Nothing stays beaten (deathless) | 2 | A guard the guild breaks stands again two moons later (not a vault's garrison) | `WorldPoi.BrokenOnLunation`, `Ascension.NewMoon` |
| The realms move faster (moment) | 3 | Each realm's plan yields twice a moon | `ChoosePlans` |
| The world rebuilds (schema) | 2 | Each new moon every province with room posts another guard | `Ascension.NewMoon`, `ProvinceField.AddGuard` |
| The seeps spread (primal) | 2 | A live vault seeps into the provinces beside its own | `Shardfall.SeepOfProvince`, `ExpeditionManager.InSeep`, the atlas wash |

- A rule is open once its shard is held. `Ceiling` is the weight of every open rule.
  `Floor` is one for every two shards held.
- `CycleState.AscensionRules` holds the pact for the timeline, through every year of it.
- **No screen chooses the pact yet.** `SaveManager.BeginNewCycle` takes
  `Ascension.DefaultPact`: the lightest open rules that meet the floor. The pact is
  reported once at the start of the timeline.
- Debug tools, PROGRESSION: six "Pact:" check boxes switch a rule for the running timeline.

## Changes from the draft Magos saw

- axiom: "cast back at you" became "a realm presses its plan once more". Spells differ too
  much for a realm to cast the same one back.
- binding: "its allies" became "every court that borders it". Realms have no alliances
  between them in the data.
- deathless: guards only. A beaten garrison does not return by this rule.

## Open

- The pact screen at the start of a timeline (the school picker on the campus).
- The weights are guesses. They can only be set once all six rules have been played.
- Nothing on the strategic screen shows the pact after its first report.
- H6e: the seven capstones, the Adept in shares, the Druid from `druid_groves_complete`.
