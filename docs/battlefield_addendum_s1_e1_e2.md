# Battlefield Spec — §1 Implementation (E1 + E2, "Foundation First")

*2026-08-07. First chunk of the battlefield (E-track) spec. Applied to
`D:\Development\Fractured Arcana` (patch `_battlefield_e1_e2.patch` + a one-line
gate). NOT compiled — braces/JSON verified statically; rebuild in Godot.*

## What the codebase already had (spec was out of date)
- LoS **geometry** (`HasLineOfSight`/`FirstLosBlocker`) existed and was already
  enforced for **basic attacks** (player attack + enemy ranged execution).
- Player **unit-target spells** already enforced LoS at the cast validation — but
  UNCONDITIONALLY, ignoring the card's `los` flag (the "melee/psychic card wrongly
  needs LoS" bug the spec's E1.3 audit predicted).
- All E2 **builders** already existed (`PaintObstacleBand`, `PaintHeightRidge`,
  `PaintRingFeature`, `PaintFilledRadius`); only dispatch + tokens were missing.
- The E4 round-boundary hook (`EvaluateObjectiveRoundBoundary`) exists (from the
  O-track objective work).

## E1 — line-of-sight enforcement (done)
- **Gated** the player unit-cast LoS check on `ut.los` (CombatManager ~5730) — so
  melee (range-1) and psychic/Named cards with `los:false` no longer require LoS.
  This IS the E1.3 card audit, solved in code rather than per-card data.
- **`SelectUnitTarget`** — honours its `los` flag now (auto/nearest/retarget/AI unit
  picks skip no-LoS candidates).
- **`SelectLineTarget`** — the beam stops at the first `BlocksLineOfSight` tile
  (hits the wall, nothing beyond).
- **`SelectConeTarget`** — tiles/units shadowed from the apex drop out of the cone.
- Enemy ranged already aborts on no-LoS at execution, so cover is two-way.
- **Deferred:** enemy ranged planner *repositioning* to regain LoS (today it just
  doesn't shoot — acceptable); aim-preview visual **dimming** (the CastFail message
  already names the blocker, so feedback exists).

## E2 — recipe vocab + 5 archetypes (done)
- **Dispatch cases** added: `obstacle_band`, `height_ridge`, `ring`,
  `filled_radius` (builders already existed). `ring`/`filled_radius` take a new
  `RecipeTileApplier(op)` that writes element / obstacle_kind (a LoS-blocking wall)
  / terrain / height from the op payload.
- **Coord tokens** added to `ResolveCoord`: `midpoint` (anchor midpoint),
  `axis:N` (N tiles along the player→enemy axis, negative = toward player),
  `flank:N` (N perpendicular). Backed by `AxisShift` using `HexDirection.Pick`.
- **5 archetypes authored** (`Data/Maps/bf_*.json`): Causeway, Cauldron, Terraces,
  Warren, Courtyard — per spec §5.1-5.5, MINUS the `map_object` (E3) and
  `map_events` (E4) lines, which are later chunks. Geometry + terrain + elements
  only. Terraces/Warren carry an earth patch so their remapped biomes keep the
  earth theme.
- **Rotation:** data-only terrain remaps in `terrain_map.json` so all 5 are
  immediately playable on thematic terrain: Ruins→Courtyard, Water→Causeway,
  Volcanic→Cauldron, Mountain→Terraces, Hills→Warren. This is FLAT (all tiers).
  Tier-aware rotation (biome at skirmish, archetype at battle/siege, per spec
  §5.11) needs **E5 per-encounter `map_recipe`** — threading a field through the
  (locally-modified) EncounterPoolLoader → EncounterContextCarrier → the resolve
  at CombatManager ~4265. Deferred to keep this chunk data-safe.

## Deferred / recommended before shipping
- **Guarantee pass (E2.1 #4): NOT built.** After generating a complex map (Warren's
  obstacle bands, Courtyard's wall ring), there's no post-gen assert that the
  player→enemy path exists, spawns are reachable, and hazard < 35%, with seed
  regen on failure. The `carve_lane` crossings in each recipe *should* preserve
  connectivity, but a bad seed could still wall off a spawn. This is the top
  follow-up before these maps go wide.
- Enemy ranged repositioning-for-LoS; aim-preview dimming; E5 tier-aware rotation.

## Playtest checks (after rebuild)
- Cast a ranged spell across a wall/thicket → blocked, blocker named; cast a
  melee (`los:false`) card the same way → allowed.
- A `line` beam stops at a wall; a `cone` doesn't wrap behind a rock.
- Fights on Ruins/Water/Volcanic/Mountain/Hills terrain load the new archetypes;
  confirm each generates a connected map with its lanes open (watch for a walled-
  off spawn — the missing guarantee pass).
