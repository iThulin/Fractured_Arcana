# Battlefield Variety — Addendum v1.1: Rolled Pressure (§7)

**Status:** CANONICAL by delegation ("ok lets continue", 2026-09-15). Rulings taken
by Claude are marked ⚑; reverse any by saying so.
**Date:** 2026-09-15. Extends `docs/battlefield_variety_spec_v1.md`; rides
`docs/map_pressure_v1.md` §5 (v2 scheduling, levers, `reinforce_from`).

## 7.0 Finding

The §6 "then new content" list was written before checking the engine. Two of its
three items already exist as engine primitives and are authored on four archetypes:

- **Arrivals from a named edge**: `reinforce_from` (units, at, telegraph, `when`
  awaken conditions). Authored once: the Warren burrow.
- **Player-verb interactables**: levers (`hold` / `delay` / `pull`) worked through the
  `Interact` action, plus breakable cover hammered through the same action. Authored
  on Ford (sluice), Kiln (vent), Courtyard (winch).

So the §6 gap is the same shape as §0: reachability. Fourteen wilderness recipes and
six archetypes carry neither, `reinforce_from` units are hard-coded registry ids
(`generic_soldier`), and nothing outside a recipe can add pressure to a fight.
Mid-fight objective change is the only genuinely new engine item and stays deferred.

## 7.1 Rolled pressure add-ons

One add-on per real fight, rolled like the objective (§4): global
`pressure_pools.<tier>` in `battlefield_rotation.json`, supplemented by a region's
`battlefields.pressure.<tier>`. Entry kinds:

- `none` — a weighted blank; how authors set frequency.
- `arrival` — becomes a `reinforce_from` map event. Keys: `round`, `repeat_every`,
  `telegraph` (clamped ≥ 1), `when`, `at` (recipe coord token, resolved against the
  rolled deployment axis), `count`, `pool`, `announce`, `wake`, optional `lever`
  `{at, mode, amount}`.

⚑ **Units come from the region.** `pool` names a tier of the region's own
`encounterPools`; one composition is drawn and its first `count` resolved ids
(cycled) arrive. Defaults to the fight's tier; the shipped entries use `skirmish`
so arrivals are lighter than the roster. The Crags' burrow now spits out crag units.

⚑ **Never stacks with authored pressure.** Skipped when the composition has `waves`
or the recipe already carries a `reinforce_from` event (Warren). Skipped on debug
launches. At most one add-on per fight.

⚑ **Injected, not written.** `HexGridManager.InjectedMapEvents` is merged into
`ActiveMapEvents` after the recipe's own events; `CombatManager` fills it right
after `GenerateMap()`. Fresh `MapEventDef` objects each fight, so the shared-def
`ResetRuntime` path is unaffected. Levers on injected events spawn through the
existing first-evaluation path.

## 7.2 Shipped pools (global)

| Tier | none | arrivals |
|---|---|---|
| skirmish | 6 | `stragglers` (r3, flank:3, 1 unit) 2 |
| battle | 4 | `flank_arrival` (r3, flank:3, 2) 3 · `held_back` (when enemy_count_below:2, at enemy_anchor, 2) 2 · `cut_off` (r4, axis:-5 = behind the player, 1) 1 · `bar_the_gate` (r3, flank:-3, 2, **delay lever** at flank:-2) 2 |
| siege | 2 | `siege_flank` (r3, 2) 3 · `siege_tide` (r3 every 3, 2, **hold lever** at flank:-2) 2 · `siege_behind` (r4, axis:-5, 2) 1 |
| ambush | 2 | `closing_jaws` (r2, flank:-3, 2) 4 |

Region supplements: Hollow Mire (`mire_dead`, one unit every 2 rounds from round 2 —
"the dead keep rising", now literal), The Crags (`ridge_watchers`, battle from the
far flank, ambush from behind), Ashfeld (`across_the_ford`), Cogwork Reach
(`works_gate`, **pull lever** opens it early on siege), Verdant Deep (`from_the_canopy`,
behind).

Frequency at these weights: skirmish 25%, battle 69%, siege 75%, ambush 67% of
fights carry an add-on. ⚑ First guess; the `none` weight is the single knob.

## 7.3 Acceptance

1. Ten battle fights in Amber Downs: `[Roster] pressure ...` lines show a mix of none
   and arrivals; every arrival's units are Amber Downs skirmish units.
2. A `bar_the_gate` roll spawns a lever at flank:-2 at the first boundary; working it
   pushes the arrival back a round (log line from the lever path).
3. Warren fights and the one Ashfeld composition with waves never log a rolled arrival.
4. `cut_off` arrives on tiles behind the player's deployment, not beside the midpoint.

## 7.4 Still deferred

Mid-fight objective change. Enemy AI seeking levers (map_pressure §5e.2). Persisting
the pressure roll in the save graph (a reload re-rolls; same standing as the history
window).

---

# Addendum v1.2 (same session): the field turns, region skins, and the last deferral

## 8. Mid-fight objective change — `objective_change` (NEW engine, ⚑ ruled by delegation)

A map event kind, so it rides the existing rail (round, `when` awaken conditions,
telegraph, levers, `announce`). Fires from `EvaluateMapEvents`, which runs BEFORE
`EvaluateObjectiveRoundBoundary`, so the new objective is judged from the same boundary.

Keys: `to` (annihilate | survive | hold_zone; **protect refused** — no ward can be
spawned mid-fight), `rounds` (RELATIVE: N more rounds from this one; stored absolute
as `roundNumber + N - 1`), `zoneAnchor` (default `midpoint`), `zoneRadius`,
`breachLimit`, `description`. Validated through `EncounterPoolLoader.BuildObjective`.
On change: zone rebuilt, breach tally reset, banner re-set, pending waves untouched.
Killing every enemy still wins regardless (CheckCombatEnd is unchanged).

Roster: pressure kind `turn` with the keys above plus `from` (the objective the fight
must currently have; default `annihilate`, `any` = always). A rolled V4 hold_zone is
therefore never silently overwritten. Shipped: battle and siege each get
`the_sky_closes` (round 4 → survive 3/4 more) and `hold_what_you_took` (wakes when a
player enters the midpoint → hold_zone there for 4/5), weight 1 each against the
pools' existing weights.

## 9. Region skins (the E6 leftover)

`skins` on a recipe, keyed by overworld terrain name; a skin overrides only what it
names — `obstacles`, `atmosphere`, `palette` (replaces the base-terrain rules),
`water`, `sand`. `CombatManager` sets `grid.SkinKey = terrain`; `ResolveRecipe`
swaps the active recipe for `recipe.WithSkin(skin)`, a shallow copy that shares the
skeleton lists with the registry def. Eight skin families authored (ice, desert,
volcanic, arcane, forest, ruins, swamp, coast) and stamped onto the ten archetypes
for every terrain they can be routed under; the three built archetypes (Courtyard,
Kiln, Amphitheater) keep their masonry and take only ground and light. ⚑ Ice skins
put ice in the low ground only (max_elevation 0.35), not underfoot everywhere, since
ice is a slide mechanic, not a colour.

## 10. Ruled deferred: enemy AI seeking levers

⚑ Stays out (map_pressure §5e.2). Same reasoning as the E-track's "no generic
object-savvy AI": a lever-seeking planner competes with every other intent for
the plan-then-execute budget and would be authored per elite if wanted. Enemies
adjacent to a hold/delay lever already count as holding it, which is enough
counterplay for v1.

## 11. Acceptance (v1.2)

1. Force any battle map, inject nothing; over ~10 real battles at least one
   `[Roster] pressure ... turn` line appears; on that fight the banner switches
   ("The objective changes: ...") one round after the ⚠ telegraph, and the survive
   counter reads `round R / R+N-1`.
2. `hold_what_you_took`: step a unit onto the midpoint; next boundary logs the wake,
   the boundary after that shows the gold zone at the midpoint with breaches 0/2.
3. A Snow-terrain fight that routes to bf_spine logs `dressed in skin 'Snow'`, shows
   ice ridges / ice spires and frozen low ground, ridge geometry unchanged.
4. A Desert fight on bf_courtyard: walls still masonry, ground sand, warm light.
