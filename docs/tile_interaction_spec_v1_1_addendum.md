# Tile Interaction Spec — v1.1 Implementation Addendum

*2026-08-06. Records the §10 rulings as resolved by Magos this session, two
factual corrections to v1, three implementation findings, the phase-by-phase
build status, (§6) the imbuement-generation + enemy-rider work, (§7) hazard-cost
enemy pathing with a per-enemy avoidance trait, and (§8) the telegraphed imbue
intent. Companion to `docs/tile_interaction_spec_v1.md` (unchanged; read it for
design rationale). FOUR patches were APPLIED to the live working copy
`D:\Development\Fractured Arcana` this session (working-tree changes,
uncommitted): `fractured_arcana_tile_interaction_phase0-3.patch` (§1–§5),
`fractured_arcana_imbuement_mapgen_enemies.patch` (§6),
`fractured_arcana_hazard_pathing.patch` (§7), and
`fractured_arcana_imbue_intent.patch` (§8).*

---

## 1. Corrections to v1 (the spec's own citations were wrong)

1. **`PlaceOnTile` notifies FOUR systems, not two.** §1 of v1 claims the choke
   point "notifies exactly two systems: glyphs, and the `colossus_absorb`
   status." The live `Unit.PlaceOnTile` (Unit.cs) also calls
   `TrapSystem.OnUnitEntered(this)` and `ConduitLinkSystem.OnUnitEntered(this)`.
   The keystone folds all four into one ordered reaction block; the design is
   unchanged, but the count was understated.

2. **There is no `Shadow` element.** §3 lists `TileElementType` as nine values
   including `Shadow`. The live enum (TileData.cs) has eight — None, Fire,
   Water, Earth, Air, Arcane, Frost, Lightning — and no Shadow. Memorial
   "Stirs" deals plain damage (flavored shadow), not `Shadow`-element damage.
   Per Magos: Shadow is moved to the planned DLC build.

3. **Element verbs key on the imbued `ElementType` layer, not `TerrainType`.**
   "Stone" = `TileElementType.Earth` (imbued), "Storm" = `Lightning`, "Ice"/
   "Frost" = `Frost`. Natural `TerrainType.Stone`/`Ice`/`Lava` are a separate
   layer and do NOT trigger the verbs. This matches every other element-aware
   effect in the codebase (string map: fire→Fire, ice→Frost, storm→Lightning,
   stone→Earth). NOTE: `MapRecipe.ParseElement` parses by ENUM NAME
   (case-insensitive) — so `element`/`imbueOnHit` strings must be
   `fire`/`frost`/`lightning`/`earth`/`arcane`, NOT the card aliases
   `storm`/`ice`/`stone` (those parse to None).

---

## 2. §10 Open Rulings — RESOLVED

| # | Ruling | Decision | Notes |
|---|---|---|---|
| 10.1 | Unused elements | **Deprecate Water (superseded by real map water); Shadow → DLC; Air reserved. Arcane REPURPOSED as map-gen leylines (§6).** | No movement verb for any of them. Arcane leylines feed Arcanist element-synergy cards, not a shove verb. |
| 10.2 | Walked entry into Fire | **Walking sears too** — Fire Sears on ANY entry (Walked / Forced / Teleport) + standing. | *Override of the spec's recommendation.* Enemy exposure is now governed by §7 hazard pathing: cautious/normal enemies route around fire; reckless ones still walk in. |
| 10.3 | Slide on Walked entry | **Everyone slides** — Frost Slides on Walked and Forced entry. | Confirmed. Teleport does not slide. |
| 10.4 | Chain shove depth | **Depth-1 in v1.** | Implemented on collision-damage pushes only (`push`, `push_aimed`). |
| 10.5 | `ElementStrength` as tile intensity | **Parked.** | Field left as-is. |

---

## 3. Implementation findings (spec said "TODAY"; two cards needed a wire)

The four TODAY cards plus Conductor's Baton were *almost* data-only. Two
one-line loader gaps surfaced — the selectors already supported the feature, the
JSON loader never passed the flag:

- **`cone` ignored `include_tiles`.** `SelectConeTarget` has the field; the
  `RegisterTargeter("cone", …)` factory never read it. Cinder Cone's tile-imbue
  step (§8.4) silently found no tiles. Fixed in `JsonCardLoader.cs`.
- **`adjacent_to_target` had no team filter.** It emitted every adjacent
  occupant, friend included. Conductor's Baton (§8.5f) would have hit the
  player's own adjacent units. Added `enemies_only` to the factory and to
  `SelectAdjacentToTarget`.

Also: the spec wrote the targeter key as `adjacent_to`; the registered key is
**`adjacent_to_target`** (§5, §8.5f, §8.5h all should read `adjacent_to_target`).

---

## 4. Build status by phase (0→3 authorized; Phase 4 partial)

### 4.1 Phase 0 — five cards + two wiring fixes — COMPLETE
`Data/Cards/`: `elementalist_backdraft`, `arcanist_repulsor_ring`,
`druid_nettle_bed`, `elementalist_cinder_cone`, `tinker_conductors_baton`
(all `status: wip`). Every `type` string validated against the 269 registered
keys; all tags in the CardVerifier whitelist.

### 4.2 Phase 1 — tile entry event + element verbs — COMPLETE
New `Scripts/Systems/Combat/Core/TileEntryReactions.cs`: `MovementKind`,
`MoveContext` (§2.2 guards: 10-tile cap, once-per-(unit,tile) guard,
`HaltForced`, `SuppressFalling`), and `ApplyElementVerbs` (Fire Sears any entry;
Storm Conducts / Stone Anchors / Growth Grasps / Memorial Stirs Forced-only;
Colossus exempt). `Unit.cs`: static `OnUnitEnteredTile` bus; `PlaceOnTile(tile,
kind = Teleport, ctx = null)` with ordered reactions and a dead-unit guard;
existing glyph/colossus/trap blocks preserved. ~11 unconverted placement callers
stay `Teleport` (Fire still sears them).

### 4.3 Phase 2 — Frost slide — COMPLETE
`TileEntryReactions.TrySlide` (walked + forced, recursing on Frost, Forced
downstream, cap-bounded). Walk executor now STEPS the path via new
`HexGridManager.GetPathTo` (BFS + came-from), placing each tile `Walked`; falls
back to a single placement if reconstruction returns null (movement never
breaks). AP/charge unchanged.

### 4.4 Phase 3 — collision physics — COMPLETE
`PushEffect`/`PushAimedEffect`: mutual collision, chain shove depth-1,
uphill-illegal, Stone-catch/cap halt. Falling resolved centrally in
`ApplyElementVerbs` (Forced, drop ≥2 → 3/step; pull suppresses). Push / Pull /
PushAimed / PushDamage / PullDamage all pass `Forced` + `MoveContext`;
PushDamage/PullDamage get verbs+slide+falling but not mutual/chain.

### 4.5 Phase 4 — enemies — PARTIAL
- **Hazard-aware pathing: DONE (§7).** Enemies route around open hazards with a
  per-enemy avoidance trait; the 10.2 caveat is resolved for cautious/normal
  enemies and deliberately preserved for reckless ones.
- **Telegraphed imbue intent: DONE (§8).** Casters can spend a turn writing
  their element onto telegraphed ground.
- **Still deferred:** one shover elite per tier, and formation/pack encounter
  recipes seeded on element maps (the "adjust maps and enemy packs" pass).

---

## 5. Verification status — READ BEFORE MERGE

**Built with no .NET/Godot toolchain reachable (package mirrors blocked). NOT
compiled, NOT playtested — for ALL FOUR patches (§1–§5, §6, §7, §8).** Verified
statically: all card `type` keys resolve; tags valid; brace/paren balance across
every changed C# file; no type-name collisions; all referenced engine members
exist with the used signatures (incl. `IsValidActor`/`FindNearestPlayerUnit`
confirmed present in the on-disk, locally-modified `CombatManager.cs`);
`imbueOnHit`/`intentCycle`/`cycleLoops` bind via the CamelCase +
case-insensitive JSON options; all modified JSON parses.

Before shipping, in order:
1. `dotnet build` / open in Godot 4.6.1 — confirm compile.
2. `godot --headless -- --verify-cards` (F9) — five cards pass wip→ready; the
   IntentCycle validator (`UnitRegistry`) must accept the new `imbue` beat on the
   two fire casters without error.
3. Playtest: shove enemy through Fire (Sears); onto Storm (Conducts); onto
   Earth (Anchors, no crush); A into B (mutual + chain); off a height-2 ledge
   (falling); walk across ice (slides) and fire (sears). §6: fight an
   ember/frost/bolt/basalt enemy and confirm its landed hits leave the element;
   generate rolling_hills / arcane_meadow / volcanic_scar and confirm patches +
   leylines appear under the guarantee-pass hazard cap. §7: drop a fire patch
   between a `cautious` caster and its mark → it detours; between a `reckless`
   charger → it walks through and burns; confirm Enchanter glyphs are still
   walked onto by every enemy type; confirm PLAYER move-range highlights unchanged
   over hazard tiles. §8: face an Ember Adept / Forge Warden and confirm it shows
   the ◈ imbue telegraph (painted tiles) one round ahead, then imbues those tiles
   on its turn, alternating with its ranged_charge blast.
4. Flip card `status` wip→ready once the verifier passes.

---

## 6. Imbuement generation + enemy rider (added after filesystem connect)

**Problem Magos raised:** the only way an imbued tile reached a map was a
player-controlled Elementalist. Ordinary maps and enemy play never wrote the
element layer, so the whole tile-interaction system had nothing to act on.

**B1 — Enemy imbue-on-hit rider (attack-rider approach chosen; telegraphed
imbue intent now also built — §8).**
- `Unit.ImbueOnHit` (`TileElementType`, default None) + `UnitDefinition.ImbueOnHit`
  (enum-name string, default ""). Bound at spawn in `CombatManager.EnemyIntents`
  via `MapRecipe.ParseElement` ("" → None).
- Hook in `ResolveStrike` — the one site both strike paths meet — imbues the
  struck victim's tile after a landed hit (guarded by `LastStrikeVictim`, so
  whiffs/self-swings are skipped for free). Uses new
  `TileEntryReactions.ImbueTile` (data + visual; sets IsHazardous for Fire).
- Tagged 9 thematic enemies: `caster_ember_adept` / `caster_forge_warden` /
  `cinder_charger` → fire; `bolt_sentry` / `caster_arclance_savant` → lightning;
  `basalt_sentinel` / `basalt_spitter` → earth; `frost_stalker` / `frost_tusk`
  → frost.

**B2 — Map-generation element patches + Arcane leylines.**
- New `PaintLeyline` (Generation.cs) built on the existing `PaintLinearFeature`
  — a branching Arcane vein; writes data only (visual pass follows). New
  `leyline` recipe op (Recipes.cs): `{ "feature": "leyline", "at", "dir"?,
  "length", "branch" }`. Arcane leylines carry no movement verb — they feed
  `mana_per_nearby_element` / `has_elements_near_caster` / `consume_element_tile`
  (the Arcanist's existing element-synergy reads), realizing the intended-but-
  unbuilt leyline idea.
- Seeded 10 recipes (accent phase, small radius, `at: random` to avoid
  spawns): Fire → volcanic_scar, sunbaked_barrens; Frost → frost_steppe,
  frozen_basin; Earth (+ a Lightning patch) → highland_crags; Earth →
  rolling_hills; Arcane leyline → arcane_meadow, verdant_woods, heathland,
  overgrown_ruins.
- **Balance watch:** the battlefield-tactics spec's guarantee pass caps hazard
  tiles at <35% of walkable. Patches were kept small (radius 1–2, one or two per
  map), but confirm the cap holds on the densest map (highland_crags carries two
  patches) once it compiles.

---

## 7. Hazard-cost enemy pathing + avoidance trait (Phase 4, first piece)

**Design intent (Magos):** enemies should mostly route around hazards, but NOT
perfectly — some are generically aggressive or dumb and charge onto them. This
is a hard requirement for the Enchanter (a lay-traps-and-wait class): if every
enemy dodged hazards, a trap deck would have no targets.

**Enemy AI was fully hazard-blind before this** — it read no `Glyph`,
`IsHazardous`, or `ElementType` anywhere. So this is net-new behavior.

**The Enchanter is protected structurally, not by tuning.** Hazard avoidance
keys ONLY on open, visible hazards (`TileData.IsHazardous` — fire/lava/scorched)
and **deliberately never on glyphs**. Enchanter traps are hidden magic (often
`GlyphData.Invisible`); no enemy of any temperament paths around them, so a trap
deck always finds targets. `IsPathHazard(tile) => tile.IsHazardous` is the whole
hazard set; widening it to glyphs is the one change that would break the class.

**The trait (`Unit.HazardCaution`, no schema change — reuses `behaviorTags`):**
- Player-controlled → **0** (paths freely; the move-range highlight must never
  lie by routing the player around a hazard they chose to enter).
- `reckless` tag → **0** — the dumb/aggressive bodies. Tagged 8: `beast_direboar`,
  `cinder_charger`, `carrion_hound`, `dire_wolf`, `frost_tusk`, `generic_brute`,
  `conductor_honored_dead`, `engineer_half_finished`. (`cinder_charger` is
  reckless AND fire-imbuing — it charges through its own fire, by design.)
- `cautious` tag → **2** — cerebral casters that strongly avoid. Tagged 3:
  `caster_veil_witch`, `caster_mind_render`, `caster_hourglass_magus`.
- Untagged enemy → **1** (default) — most of the roster: avoids when it can.

**Mechanism.**
- `HexGridManager.HazardPenalty(unit, tile) = round(HazardStepCost(=4) ×
  HazardCaution)` added to the per-step cost in all five weighted BFS loops
  (`GetReachableTiles`, `…WithCost`, `…WithBudget`, `GetMoveCostTo`,
  `GetPathTo`). Returns 0 for players/reckless/non-hazard, so those paths are
  byte-for-byte unchanged. A Normal enemy detours around a single fire tile when
  the detour costs ≤4 extra; a Cautious one when ≤8.
- `StepPreferenceScore` (EnemyIntents) subtracts `round(50 × HazardCaution)` for
  a hazard tile, so both the single-step fallback chooser and `ScoreTowardGoal`
  (destination scoring) avoid ending on fire. It is dominated by the ×100
  distance term — **avoidance never trades PROGRESS toward the mark**, so a
  boxed-in enemy still advances through fire rather than freezing (imperfect by
  construction, which is the point).
- `ChooseStepTowardTile` now considers same-distance alternatives whenever
  `HazardCaution > 0` (previously only pack/scout), so a plain melee enemy steps
  around a hazard when an equal-distance clean tile exists.

**Tuning knobs:** `HexGridManager.HazardStepCost` (4), the `50×` destination
weight in `StepPreferenceScore`, and the reckless/cautious tag assignments. All
cheap to move after the first playtest.

**Deliberately excluded / follow-ups:** telegraphed map-event tiles (battlefield
E4, unbuilt) — `IsPathHazard` is the one place to add them; Frost/Storm element
tiles are NOT treated as path hazards (they don't damage on a walked entry —
only Fire does, via 10.2 — so enemies don't avoid ice/storm ground); enemies
exploiting map objects / shooting casks (battlefield §6, explicitly a rabbit
hole). Optional future counterplay: let `cautious` enemies avoid VISIBLE
(non-`Invisible`) glyphs while `reckless`/`normal` still trigger them — a small
change to `IsPathHazard`, intentionally NOT taken in v1 to keep the Enchanter
unconditionally functional.

---

## 8. Telegraphed imbue intent (the "rider now, intent later" follow-up)

The dedicated `IntentKind.Imbue`: a caster spends its turn writing its element
onto the ground, telegraphed a full round ahead through the normal intent
pipeline. Contained ENTIRELY in `CombatManager.EnemyIntents.cs` +
`UnitRegistry.cs` — `IntentKind` had zero consumers outside EnemyIntents, so no
UI file (incl. the locally-modified `CombatUI.cs`) was touched.

**Why ground-imbue is the ideal telegraphed intent:** every intent is already
shown a round ahead (planned at the tail of the enemy phase, executed next enemy
turn). An *attack* telegraph can lie — the victim walks away. An *imbue*
telegraph cannot: tiles don't move, so the ◈ glyph + painted `ThreatTiles` show
exactly where the terrain will change. The player vacates it (area denial) or
accepts it.

**Wiring.**
- `IntentKind.Imbue` + `IntentGlyph` → `◈`. `EnemyIntent.ImbueElement` carries
  the element.
- `PlanImbue` (registered in the behaviour-planner map under `imbue`): reads the
  caster's own element (`Unit.ImbueOnHit`), aims at the nearest player, and sets
  `ThreatTiles` = that tile + its walkable non-water neighbours (radius 1). No
  element, no target, or nowhere writable → falls back to `PlanRanger` so the
  beat still acts. The existing `RefreshThreatTiles` paints the telegraph for
  free.
- `ExecuteImbueIntent`: writes the element to each still-valid telegraphed tile
  via `TileEntryReactions.ImbueTile`. Imbuing sets terrain only — a unit already
  STANDING on a written tile is not seared on the spot (verbs fire on ENTRY;
  standing fire is the end-of-turn tick), exactly as a player's `imbue_tile`.
- `imbue` registered as a **cycle-only** beat in `UnitRegistry`'s validator
  (like `hold_ground`): it cannot be a standalone `BehaviorKey` (imbue-every-turn
  is degenerate spam) and must be composed into a rotation with a real advancing
  beat. At runtime its Kind ≠ Channel, so it advances the cycle index normally.

**Demo enablement (tune in the pack pass):** `caster_ember_adept` and
`caster_forge_warden` (both fire, both `ranged_charge`) got
`intentCycle: ["ranged_charge","imbue"], cycleLoops: true`. The channel/cycle
interaction is explicitly supported (a Channel beat doesn't advance the index),
so the rotation reads Channel → Release (blast) → Imbue (lay fire) → repeat,
preserving their two-turn-blast identity while adding the fire-laying telegraph.

**Balance knobs / follow-ups:** the imbue **footprint** (aim tile + radius-1
neighbours) is the primary knob — shrink to the centre tile for a precise curse,
or promote to a per-unit radius (needs a `UnitDefinition` field + spawn wiring).
The telegraph reuses the generic threat highlight (danger colour); an
element-tinted preview would read better but needs `HexTile.SetThreatHighlight`
to carry a colour/element — deliberately deferred. Which enemies get the intent,
and in what rotation, is the "adjust enemy packs" pass.
