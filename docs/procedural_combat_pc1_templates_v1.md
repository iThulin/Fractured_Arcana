# Procedural combat PC1: encounter templates and the director (spec v1, 2026-12-01)

Status: spec. No code written. Follows `docs/procedural_combat_integration_v1.md`, whose rulings PG1 to PG8 were taken at their defaults on 2026-12-01 (PG2 and PG3 are open for a second look; neither changes this stage). Working checkout: Mac, `combat/c3-posts`.

Read against live code: `CombatManager.ConfigureAndGenerateMap`, `CombatManager.Obstructions.cs`, `BattlefieldRoster.cs`, `EncounterContext.cs`, `ExpeditionManager.GuardApproaches.cs`, `PlayerSession.cs`.

## 1. What PC1 is

One decision replaces three. Today a fight rolls its objective, its ground and its pressure separately. PC1 adds a template that names all three together, and a director that picks one template and writes its choices into the fields the three rolls already write. Nothing downstream changes.

PC1 adds no new objective kind, map object, enemy behaviour or map.

## 2. The seam

`ConfigureAndGenerateMap` already has every input a template needs as a writable field:

| Template field | Written to | Today set by |
|---|---|---|
| Objective | `EncounterContextCarrier.Current.Objective` | `BattlefieldRoster.RollObjective` |
| Ground | `EncounterContextCarrier.Current.MapRecipe` (read as `forcedRecipe`) | `BattlefieldRoster.ResolveRecipe` |
| Deployment | `grid.ForcedDeploymentId` | The debug launcher only |
| Obstruction | `grid.ObstructionKind` | `ConfigureGridObstruction` (roll) |
| Pressure | `grid.InjectedMapEvents` | `BattlefieldRoster.RollPressure` |

`EncounterDirector.Resolve()` is called once at the top of `ConfigureAndGenerateMap`, before the objective roll. If it picks a template, the objective and recipe are already set when the existing code reaches them, so the existing "only roll when null" checks skip on their own. Two places need a line each to honour the template: the obstruction and the pressure.

## 3. When the director stands down

It returns without picking when any of these is true:

- A scripted fight, an exam, a siege compiled from a city, an interior, the castle deck.
- A debug fight, unless the launcher's new Template dropdown names one.
- The composition authored its own map recipe and no template lists that recipe.
- The roll against `TemplateChance` fails (start: 0.34, so about one field fight in three).
- No template is eligible.

Then the three rolls run exactly as they do today.

## 4. Eligibility

A template is eligible when all of these hold:

1. Its `tiers` include the fight's tier.
2. **Objective match.** If the fight already has an objective (a composition authored one, or a guard approach pinned one), the template's objective kind equals it. The template then supplies ground and pressure for that mission and leaves the objective as it is. If the fight has none, any template passes.
3. **Ground fits the terrain.** At least one of its recipes is in the terrain pool for this tier and terrain, or has a skin for this terrain. The pick is made among those recipes only, minus the recent-history window.
4. Its `requires` block passes: `min_enemies`, and `any_behavior` (at least one enemy in the roster has one of the listed behaviour keys).
5. It was not the template of either of the last 2 fights.

Pick by weight among the eligible.

## 5. Applying a template

1. Objective: built through `EncounterPoolLoader.BuildObjective`, the same validation a rolled or authored objective gets.
2. Recipe: written to `MapRecipe`.
3. Deployment: `grid.ForcedDeploymentId`, if the template names one and the picked recipe has it. Otherwise rolled as today.
4. Obstruction: `"barrier"`, `"none"` or `"roll"`. `ConfigureGridObstruction` reads it after the debug check and before its own rules. A template may not put a barrier on a reach, hold-zone or protect fight. The loader rejects that.
5. Pressure: `"none"`, `"roll"`, or one inline entry in the same shape as a `pressure_pools` entry. An inline entry is built by the code that builds a rolled one. This needs `RollPressure`'s build half lifted into `BattlefieldRoster.BuildPressure(entry, regionId, tierKey, difficultyMult, objectiveKind)`. Authored waves on the composition still win: the template's pressure is dropped.
6. Record: the template id goes on `CombatOutcome` and into `CombatTelemetry`, and is printed as `[Director] template 'x' on recipe 'y'`.

The template's name is not shown to the player in PC1. The gate is a blind identification.

## 6. Data

`Data/Encounters/encounter_templates.json`:

```json
{
  "id": "encounter_templates",
  "template_chance": 0.34,
  "history_window": 2,
  "templates": [
    {
      "id": "mountain_pass",
      "display_name": "Mountain Pass",
      "tiers": ["battle", "siege"],
      "objective": { "kind": "hold_zone", "rounds": 6, "zoneAnchor": "midpoint", "zoneRadius": 2, "description": "Hold the pass" },
      "recipes": ["spine", "terraces", "causeway"],
      "obstruction": "none",
      "pressure": { "kind": "arrival", "id": "pass_wave", "round": 3, "repeatEvery": 2, "at": "enemy_anchor", "count": 2, "pool": "skirmish", "announce": "More of them come up the pass." },
      "requires": { "min_enemies": 3 },
      "weight": 3
    },
    {
      "id": "occupied_village",
      "display_name": "Occupied Village",
      "tiers": ["battle", "ambush"],
      "objective": { "kind": "reach" },
      "recipes": ["warren", "courtyard"],
      "obstruction": "none",
      "pressure": { "kind": "arrival", "id": "pursuit", "round": 4, "repeatEvery": 2, "at": "axis:-5", "count": 1, "pool": "skirmish", "announce": "They have come round behind you." },
      "requires": { "min_enemies": 3 },
      "weight": 3
    },
    {
      "id": "siege_battery",
      "display_name": "Siege Battery",
      "tiers": ["battle", "siege"],
      "objective": { "kind": "slay" },
      "recipes": ["spine", "kiln", "terraces"],
      "obstruction": "barrier",
      "pressure": { "kind": "none" },
      "requires": { "min_enemies": 4, "any_behavior": ["ranged_kite", "ranged_charge"] },
      "weight": 3
    }
  ]
}
```

Every number is a starting value.

## 7. Files

| File | Change |
|---|---|
| `Scripts/Systems/Combat/Encounters/EncounterTemplate.cs` | new: the data classes |
| `Scripts/Systems/Combat/Encounters/EncounterDirector.cs` | new: load, validate, eligibility, pick, apply, history. Static, on the pattern of `BattlefieldRoster` |
| `Data/Encounters/encounter_templates.json` | new |
| `BattlefieldRoster.cs` | patch: lift `BuildPressure` out of `RollPressure`; a `RecipeFitsTerrain` query |
| `CombatManager.cs` | patch: one call at the top of `ConfigureAndGenerateMap`; the pressure block reads the template first |
| `CombatManager.Obstructions.cs` | patch: the template's obstruction, after the debug check |
| `CombatOutcome.cs`, `CombatTelemetry.cs` | patch: `TemplateId` |
| `PlayerSession.cs`, `CombatDebugLauncher.cs` | patch: `DebugTemplateId` and a Template dropdown: (none), (roll), then each id |

New files arrive complete. Live files get find and replace patches that assert one match, after a fresh read of each.

## 8. To check in the live code before building

- **Is `EncounterContextCarrier.Current` a copy?** `RollObjective` already writes onto it, and the director will also write `MapRecipe`. If the router hands over the pooled definition itself, a template's recipe would stick to that composition for the rest of the session. If it is shared, the director clones before writing.
- Which recipes carry skins for which terrains (rule 3 of section 4).
- Whether `repeatEvery` on an arrival draws fresh units each time.
- What `zoneAnchor: "midpoint"` resolves to on `spine` and `terraces`, and that it is on the crest.
- That `slay` posts its leader behind the palisade when a barrier is forced.

## 9. Verification owed (Magos)

1. Debug launcher, Template set to Mountain Pass: a hold-zone fight on Spine, Terraces or Causeway, 6 rounds, arrivals from round 3 every 2 rounds, no palisade.
2. Occupied Village: a reach fight on Warren or Courtyard with the barricade and keeper, and one enemy arriving behind you from round 4.
3. Siege Battery: a slay fight with the palisade, the leader posted behind it, a Signal Fire on its side.
4. Template set to (none): fights roll as they did before.
5. A real field outing of about nine fights: roughly three use a template, the log names each, and no template repeats within two fights.
6. A guard forced on the field (objective pinned): if a template is used, its objective kind matches the pinned one.
7. Prologue, an exam and a city siege: no `[Director]` line appears.

## 10. Gate

Play each of the three twice without looking at the log. Each is named correctly from how it played, and the cards that mattered were different in each. If not, stop here and do not build PC2 to PC6.

## 11. Rulings needed

| # | Question | Default |
|---|---|---|
| PD1 | A template only uses ground that fits the tile's terrain | Yes |
| PD2 | A pinned objective (guard approach, authored) still gets a template's ground and pressure when the kinds match | Yes |
| PD3 | The template's name is hidden from the player for now | Yes |
| PD4 | Build order: C10 and C11 verification lists first, then PC1 | Yes |
