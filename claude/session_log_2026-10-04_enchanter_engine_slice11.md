# Session log 2026-10-04: Enchanter engine (slice 11)

Base: 817732a (Magos committed and pushed slices 6 to 10b). Patch vs HEAD: `Claude outputs/slice11_2026-10-04.patch` (13 files). Device md5 matches. Not compiled here. Covers build-order steps 1 to 3 of `docs/class_identity_enchanter_v1.md`, plus the Compel / Charm Drift conversion and Geas.

## Engine (new `Scripts/Cards/Effects/EnchanterEngine.cs`, `CombatManager.Enchanter.cs`)
- **`compel_walk` {tiles, mode: toward_caster | direction}.** The victim walks step by step with `PlaceOnTile(..., MovementKind.Walked, ctx)`.
  - Walked entry rules apply, so glyphs trigger. There is no collision damage.
  - A step is legal when the tile is empty, `CanEnter` passes, and the climb is under 2.
  - A blocked step, `MovementInterrupted` or death ends the walk.
  - Toward-caster takes the strictly-closer neighbour each step and stops when adjacent. Victims are processed nearest first.
  - `chosen_path` (Puppet's Errand) is not built yet.
- **Compel preview.** Drag-hover over an enemy outlines the toward-you path and gives a hint. A directional Compel's second pick outlines all six directions' paths, and the prompt says it walks that way.
- **Names.**
  - `Unit.Names` holds a list of `NameCondition` (triggers Move / Attack / Cast, damage, turns, owner, source card).
  - `name_condition` {trigger: string or array, damage, duration}. The legacy `geas` key now builds a real Name (move, plus cast with `punish_cast`). Before this, Geas applied a status with no hook and did nothing.
  - Break hooks:
    - Move: any walked tile entry, via the `Unit.OnUnitEnteredTile` bus. This covers the enemy's own walk and Compel; forced or teleport moves do not count.
    - Attack: the top of `ResolveStrike`, which covers melee, ranged, release, deferred and advanced attacks. Shove intents also count.
    - Cast: Channel, Release and Imbue intents.
  - A Name punishes once per round (`Names.Round`), the blow still lands, and Names tick at player turn start.
  - `Names.NameBroken` gives the Namer +1 Weave and fires a Register line.
- **Nameplates.** Every Name is a Mark-tone chip: "IF MOVES: 6" compact, "If it moves: 6" detailed, with turns left and the source in the tooltip.
- **Weave.** `OnTurnEnd` now holds while friendly glyphs OR Names written by that team stand (§2c).
- **Register.** Barks `ench.first_name` (explain), `ench.name_broken` (comment, 30 s cooldown) and `ench.compel` (explain).

## Cards
- **Compel top:** walk up to 2 toward you.
  - T1: 3 tiles.
  - T2: +1 Weave.
  - T3: every enemy within 2 of a point.
  - T4: also Named "if it attacks: 4" for 1 turn.
  - The old pull-to-any-glyph teleport and collision damage are gone.
- **Charm Drift top:** walk 2 in a chosen direction.
  - T1: 3 tiles.
  - T2: +1 Weave.
  - T3: 4 tiles.
  - T4: then Named "if it moves: 5" for 2 turns.
- **Geas top ladder:** moves 8 → moves or casts 8 → 10 for 3 turns → every enemy within 2 for 3 turns, +2 Weave. The Root rungs were removed, because Root is the Druid's (§1 Never does).

## Check
Glyph cipher goldens: the base halves keep their names, targets and verbs (Move via Movement, Bind via Control), so the F10 self-test should still pass. This needs confirming on device.

## Next (Enchanter)
- §4 rewording: Binding Chains and Dominion become conditions, plus Snare Glyph, Binding Rune, Contingency, The Seventh Layer bottom, and the Architecture rename.
- 14 new cards.
- Benefactor Names on allies (a different type).
- Compel `chosen_path`.
- Forbidden Word / Speak It Wrongly need locked-tile edits.
