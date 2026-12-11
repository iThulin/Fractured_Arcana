# Session log 2026-10-03: slice 7b (anchors, aim arcs, Hasten on foreseen strikes)

Uncommitted on the Mac checkout on top of 9d6d1ef, stacked on slices 6 and 7. Cumulative patch: `Claude outputs/slice6_7b_cumulative_2026-10-03.patch`. Device and cloud mirror identical by md5 over 39 changed files. Not compiled here (no dotnet in either sandbox); gate is `tools/build-check.sh`.

## Playtest report (Magos)
1. Temporal Anchor: no way to return, no marker on the anchored tile.
2. Glimpse works, but it is hard to tell where ranger and wizard attacks will land.
3. Scheduled spells tick down, but Hasten did not fire them.

## Causes
1. `SetAnchorEffect` stored `Unit.AnchorCoord`; `teleport_to_anchor` existed, but no card, button or click ever reached it. Same for Phase Anchor (Temporal Inversion bottom): `teleport_to_phase_tile` unreachable, and with tile targeting it only ever registered one tile.
2. Threat tiles show where a blow lands but not who throws it. Melee reads because the tile is adjacent; ranged tiles sit far away with nothing linking them to the attacker.
3. Likely cause (moderate confidence: the specific card was not confirmed): Foregone Conclusion and Time Walk create `DelayedDamageEffect` in `GameState.ActiveEffects`, not Almanac entries. The Almanac view lists both, but `FastForwardEffect` (Hasten) and `AdvanceEffect` (Sands of Time) only searched the Almanac.

## Fixes
- **New `CombatManager.Anchors.cs`.** Action-bar buttons:
  - **Snap Back (free)**: once per turn while the unit has an anchor. Pays the anchor's heal, shield and Foresight bonuses.
  - **Phase Step (free)**: for the unit that made the Phase tiles, once per turn. Arms a click on a Phase tile.
  - Tooltips say why a button is disabled.
- **Fixed-anchor lethal save.** `Unit.AnchorLethalSave` keeps the unit at 1 HP inside `ApplyDamage`, then fires the static `Unit.AnchorLethalSaved`, and CombatManager teleports the unit home.
- **`set_anchor` params:** `heal`, `shield`, `foresight`, `lethal_save`.
- **`create_phase_tiles`:**
  - New param `step_foresight`.
  - A new network replaces the old one.
  - Fill order: the target tile, then the caster's tile, then empty tiles within 2 of the target (farthest first).
  - `GameState.PhaseTileOwner` and `PhaseStepForesight`.
- **Markers.** The Almanac view now marks "ANCHOR: NAME (N TURNS)" and "PHASE TILE (N TURNS)" on tiles, using the existing persistent schedule label.
- **New `CombatManager.AimLines.cs`.**
  - Draws an arc with an arrowhead from each enemy to its locked tile when that tile is more than 1 away.
  - Dim when the value is hidden, hot when revealed, temporal colour when deferred.
  - Uses one persistent MeshInstance3D/ImmediateMesh, rebuilt on a signature change (lifetime rule).
- **`ScheduledStrikes` helper in ChronomancerEffects.** Hasten fires the soonest of Almanac entries and foreseen strikes; a strike lands one hit now. Advance also lands a strike when the Almanac is empty. FastForward now skips hidden Almanac entries (the decoy expiry timer).

## Card text
- **Temporal Anchor top:**
  - Base: mark for 2 turns, Snap Back free once per turn.
  - T1: 3 turns.
  - T2: +heal 3, +1 Foresight.
  - T3: +3 shield.
  - T4: whole fight plus the lethal save.
  - The old T3 phase-tile rung was replaced.
- **Phase Anchor (Temporal Inversion bottom):**
  - Base: target tile + own tile, 3 turns.
  - T1: 3 tiles.
  - T2: 4 turns (the "enemies on them are Slowed" text was dropped because nothing implemented it).
  - T3: 4 tiles ("allies too" was dropped).
  - T4: whole fight, +1 Foresight per step.

## Deviations and gaps
- Snap Back is a free action on your own turn, not a Reflex usable during enemy priority windows as the old text said.
- Paradox Bolt (Temporal Anchor bottom) still counts spells cast this turn, which the doc forbids. It is in the §4 rewording queue.
- Temporal Inversion top redirect rungs are unchanged and still text-only.
