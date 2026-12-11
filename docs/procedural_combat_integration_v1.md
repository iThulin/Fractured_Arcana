# Procedural combat: integration with the combat overhaul (v1, 2026-12-01)

Status: proposal. No code is changed by it. Rulings needed are in section 8.

Source: `Fractured_Arcana_Procedural_Combat.pdf` (December 2026, 12 sections), read against `docs/combat_overhaul_v1.md`, `docs/combat_c5_c9_as_built_v1.md`, `docs/combat_c10_work_intent_v1.md`, `docs/combat_c11_destroy_seize_v1.md`, and the live Mac checkout (`combat/c3-posts` at `8bc1cea`, clean tree).

## 0. The case against, first

1. **The PDF describes a game that no longer exists.** Its "current" column says: eliminate enemies, open fields, predictable archetypes, static. Since 2026-11-23 the build has eight objective kinds, an exit and extraction rule, posted enemies, a palisade with a gate, work objects, a signal runner, a Work intent and biome kits. About half of the PDF is already in the repo under other names.
2. **Third redesign in ten weeks.** Battlefield variety (September), the combat overhaul (November), now this. C10 and C11 are debug launcher only and have not been judged in real fights. Laying a director over mechanics that have not been played repeats the pattern the 11-09 audit named.
3. **The PDF contradicts its own roadmap.** Its last page says to hand-build five encounters and refine them before extracting a generator. Its roadmap builds the generator's parts first.
4. **Two of its proposals would damage working systems** (section 3).

Answer: the PDF is right about one thing the overhaul left open, and it is the central thing. Recipe, objective and pressure are still three independent rolls (`BattlefieldRoster.ResolveRecipe`, `RollObjective`, `RollPressure`). Independent rolls produce instances, not problems. The fix is a selection layer, not new mechanics. So this is a wiring job over C1 to C11. Confidence: high.

## 1. What the PDF asks for and what exists

| PDF section | Exists in the live code | Gap |
|---|---|---|
| 2. Objectives (six to start) | `annihilate`, `slay`, `hold_zone`, `survive`, `protect`, `reach`, `destroy`, `seize` in `CombatObjectiveDef` | Capture (`take`) and Disruption (`destroy` with a clock) |
| 3. Topology apart from biome | 10 `bf_` archetypes, 14 biome recipes, skins, deployments | No topology tag. No slots: 0 of 30 recipes declare any. Mission fittings are placed by code heuristics |
| 3. Interactive terrain | Map objects, work objects, palisade and gate, biome kits, `ElementReactions.cs`, `TileEntryReactions.cs` | Beneficial objects (one: Field Supplies). Mutable crossings |
| 4. Roles and formations | `BehaviorKey` (11 keys), `BehaviorTags` (bulwark, skirmisher, pinner, charge, pack, scout), posts | `Role` means rank (line, elite, boss), not job. No formation data. Compositions are flat archetype lists |
| 5. Tactical intent | Per-archetype planners, telegraphed intents, runtime orders (`hold_post`, `light_signal`, `man_winch`, `hunt_ward`) | Orders: protect a unit, guard an object, escape, keep a ritual |
| 6. Evolving battlefield | Map events, rolled pressure, waves, biome clocks, mid-fight objective change | Nothing structural |
| 7. Doctrines | `FactionId` on 25 of 104 units (8 archmages) | 79 units have no faction. No doctrine data |
| 8. Director and templates | `EncounterRouter`, `EncounterContextCarrier`, `BattlefieldRoster` | The template itself |
| 9. Threat budget | `DifficultyMult`, `ThreatLabel` | No unit cost, no budget |

Estimated share already built, by PDF phase: 1 (objectives) 80%, 2 (topologies) 40%, 3 (formations) 15%, 4 (director, budgets) 10%, 5 (terrain, modifiers) 60%. Confidence: moderate. These are judgements from file reads, not a line audit.

## 2. Where it plugs in

One seam. Today `CombatManager.ConfigureAndGenerateMap` (near line 5228) rolls an objective if none was authored, resolves a recipe, and later rolls pressure (near line 5347). `ExpeditionManager.GuardApproaches` (line 88) rolls an objective for its own purposes.

New: `EncounterDirector.Resolve(context)` runs before all three and fills the same `EncounterContextCarrier.Current` fields they fill (`Objective`, `MapRecipe`, waves, a pressure event, the obstruction, the deployment). `CombatManager` does not learn that templates exist. The three rolls stay as the fallback when no template fits, which keeps scripted fights, exams, sieges and the debug launcher bit for bit as they are.

Order of authority, unchanged from the 09-15 and CO4 rulings: authored objective, then cause (guard, patrol, raid), then template, then the tier roll.

## 3. What not to adopt

**`ICombatObjective` (PDF section 8).** Do not build it now. Eight kinds work through string kinds and hooks in partial files (`InitObjectiveState`, `NoteObjectiveUnitDeath`, `EvaluateObjectiveRoundBoundary`, `NoteMissionObjectBroken`, `NoteSeizeExit`). Moving them behind an interface is a rewrite of played code with no change the player can see, and it breaks the "extend, do not build parallel" rule. The PDF says itself that the interface was not checked against the code. Revisit if the kind count passes about twelve. Confidence: high.

**Utility AI (PDF section 5).** Do not replace the planners. Enemy plans are deterministic, tile-locked and shown before they happen. The Chronomancer's Defer, the Arcanist's intent cards, TimeSight and the Work intent all read a stable plan. A weighted sum that re-scores every action is harder to telegraph and harder to tune, and "general object-savvy AI" was ruled out on 2026-11-22. The half of section 5 worth taking is its last sentence: layer encounter orders over profiles. That is the `hold_post` pattern, and it already has four members. Confidence: high.

**The 36,000 combinations figure.** Not a target. The PDF's own design principle says so.

**Twelve missions, fifteen biomes.** Six missions and the ten existing archetypes are enough to prove the layer.

## 4. The template

`Data/Encounters/encounter_templates.json`. Every field names something that exists today except the three marked new.

```json
{
  "id": "siege_battery",
  "display_name": "Siege Battery",
  "tiers": ["battle", "siege"],
  "causes": ["guard", "stronghold", "roll"],
  "objective": { "kind": "slay" },
  "recipes": ["bf_spine", "bf_terraces", "bf_kiln"],
  "deployment": "line",
  "obstruction": "barrier",
  "pressure": { "kind": "none" },
  "formation": "command_retinue",
  "doctrines": ["conventional", "tinker"],
  "weight": 3
}
```

New: `causes`, `formation` (stage PC3), `doctrines` (stage PC5). Until those stages land, the loader reads and ignores `formation` and `doctrines`.

## 5. The five prototypes, mapped

| PDF prototype | Objective | Ground | Built from | New work |
|---|---|---|---|---|
| Mountain Pass | `hold_zone`, 6 rounds | `bf_spine`, `bf_terraces` | Zone, waves | None. Data only |
| Occupied Village | `reach` | `bf_warren`, `bf_courtyard` | Far exit, barricade, keeper, edge arrivals | None. Data only |
| Siege Battery | `slay` | `bf_spine`, `bf_kiln` | Posted leader, palisade, signal fire | None. Data only |
| Broken Sanctum | Disruption | `bf_amphitheater`, `overgrown_ruins` | `destroy` (3 placed) | A round limit that loses the fight, a Ritual Anchor object, need 3 of 3 |
| Living Grove | Capture | `bf_grove` | `hold_zone` logic | `take` kind (zone held by the party, no enemy in it, 2 round-ends running), a Mana Well object |

Three of the five need no code beyond the loader.

## 6. Stages

| Stage | Work | Gate (by play) |
|---|---|---|
| PC1 | `EncounterDirector`, template loader, the seam in section 2. Mountain Pass, Occupied Village, Siege Battery as data. A "Template" dropdown in the debug launcher. Templates enter real fights behind a weight | Each of the three is identified blind from how it played |
| PC2 | `take` and the disruption clock. Broken Sanctum and Living Grove. `destroy` and `seize` enter real pools through templates (closes a C11 gap) | A fight is lost to the clock with the party alive |
| PC3 | Slots on the ten `bf_` recipes (`crossing`, `high_ground`, `cache`, `exit`, `back_door`) plus a `topology` tag. Fittings bind to slots and fall back to today's heuristics. Load-time check: slots reachable, deployment space, gateway width | The objective is somewhere other than the straight line between the two sides |
| PC4 | `tactical_role` on units (derived from key and tags, with an override). Formations as data. Orders: `guard_object`, `protect_unit`. Guards on stores, caches and anchors (closes the C11 "too easy" gap) | A rush on round 2 no longer wins destroy or seize |
| PC5 | Unit cost (derived from health, damage and range, with an override) and a budget. Formations fill to budget. Synergy and terrain surcharges come only after play shows the flat sum is wrong | Two fights at one budget feel equally hard |
| PC6 | Doctrines: faction to formation pool and preferred topology, fed by the province's ruler. Faction ids for the 79 unassigned units | The ruler is named blind from the fight |

PC1 is the cheapest stage and the one that tests the PDF's thesis. If three hand-built templates do not make fights feel like different problems, the rest of the PDF is not worth building.

## 7. Limits

Files were read by signature and grep, not line by line. `CombatManager.cs` is 346 KB and its seam needs a live read before PC1 is specced. Whether the C10 and C11 verification lists were run is unknown: the docs say "not compiled, not played" and the commit says otherwise. The repo is on `combat/c3-posts`, not `main`.

## 8. Rulings needed

| # | Question | Default |
|---|---|---|
| PG1 | Treat the PDF as a selection layer over C1 to C11, not a new build | Yes |
| PG2 | Skip `ICombatObjective` | Yes |
| PG3 | Skip utility AI. Orders over the existing planners | Yes |
| PG4 | Templates fill the existing context fields. The three rolls stay as fallback | Yes |
| PG5 | Hand-author five templates before any budget or formation generator | Yes |
| PG6 | Run the C10 and C11 verification lists before PC1, since PC1 puts them in real fights | Yes |
| PG7 | Start templates in real fights at a low weight beside the old rolls | Yes, about one fight in three |
| PG8 | Working checkout for PC1 | Mac, `combat/c3-posts` |
