# Session log 2026-10-04: Enchanter completion, slice 12b

This is the second half of the Enchanter completion (after 12a). Applied on device; md5 dbda9532... over 31 files. Scripts: apply_s12b_engine/effects/data/cipher.py (cloud outputs s12b). Not compiled in the cloud.

## New targeting
- **SelectUnitThenUnitTarget** (`unit_then_unit`: range, dest_range, enemies_only).
  - Legal second picks are living units within dest_range of the caster (enemies only if set).
  - The TargetSet is [unit, second unit's tile].
- **SelectTileThenTileTarget** (`tile_then_tile`: range, dest_range, friendly_glyphs).
  - Its own cast branch: the drop is the first tile and must hold your glyph.
  - BeginTwoStepTiles highlights your other glyph tiles.
  - MarkUnits skips it.
  - The cipher reads it as Tile (GlyphCipherTags).
- New requirement `friendly_glyph_tile`.
- Schema: added the two targeters to the targeting enum, the requirement to the requires enum, and puppeteer, swap_locks and dispel_walk to the effect enum.

## Effects
- **Phase Shift (swap_units):** two-step; damage_enemies; name_enemy (status named 1). Both moves are teleports, so glyphs fire.
  - Rungs reworded: T2 chain becomes 4 damage to enemies moved; T4 becomes 6 damage, Named, draw 1.
- **Glyph Warp (swap_glyphs):** tile then tile. Supports trigger_after, bonus, trigger_all_after and on_trigger_weave.
  - Uses the new GlyphManager.TriggerTile helper.
  - T2 "rotate 3" becomes +2 damage; T4 becomes trigger every glyph +2, 1 Weave per glyph +1.
- **Rune Step (teleport_to_glyph):** targets a tile (range 12, requires friendly_glyph_tile), falls back to the nearest glyph, trigger_on_arrive. `refresh` keeps the glyph re-armed.
- **Dispel Walk (`dispel_walk`):** sets Unit.DispelWalkRound/Count/Steal/Touched. It strips enemies adjacent now and on each of the caster's tile entries this round (CombatManager.Enchanter), each enemy once. The DispelEffect.Strip and DispelAdjacent helpers handle it.
- **Maze of Mirrors (summon_illusion):**
  - Supports count, hp, duration (99 = permanent), copies_attack, reflect_on_hit and trigger_glyph_on_death.
  - Copies spawn on the nearest empty tiles within 2.
  - Unit.IllusionOwner and IllusionTurnsLeft are set; TickIllusions in TickNames fades copies.
  - FindNearestPlayerUnit runs through MirrorPick, which picks randomly between the owner and its copies.
  - reflect_on_hit hangs off OnAttacked; trigger_glyph_on_death hangs off OnDied plus TriggerTile.
- **Puppeteer (`puppeteer`, ruled auto-walk):**
  - PuppeteerAura ticks at the round start.
  - Each enemy walks (CompelWalk.Walk) up to N tiles toward the nearest friendly glyph. Plan takes a new `onto` flag so it walks ONTO the glyph; with no glyph it walks toward the caster.
  - name_controlled applies status named 1.
  - Card rewritten at all tiers.
- **The Architecture (grand_design_passive):**
  - GrandDesignPersistentEffect is now rest of fight (9999), with SpreadRadius, TriggerCount, GlyphCostReduction and WeavePerPrepare; recasting keeps the max of each.
  - GlyphManager.Prepare spreads copies within the radius (guarded by _spreading so copies don't spread) and banks Weave per prepare.
  - GlyphData.EffectiveDamage multiplies by TriggerCount.
  - Glyph-spell discount is in ManaCost.EffectiveAmount via GameState.CostContextHalf (pinned in TryCastWithTargets); the UI infers the half by matching printed cost.
  - Text: "trigger twice" becomes "deal double damage" (triple at T4).
- **Absolute Territory (ruled zone only):**
  - AbsoluteTerritoryZone: Radius, DamagePerTile, NameEnemies; rest of fight at duration 99.
  - Enemies inside deal half (EnchanterStrikeDamage) and take damage per walked tile (OnEnchanterUnitEntered).
  - Named each round at T3+.
  - BlocksTeleport is applied in the WarpChanneler rift.
- **First Layer (swap_locks, §4):** unit_then_unit with enemies. IntentTime.SwapLocksHook becomes CombatManager.SwapLockedTiles, which swaps TargetTile, ThreatTiles and TargetUnit, then refreshes the threat tiles.
- **Binding Chains (§4):** name_condition attack with `halve_attack`. NameCondition.HalveAttack halves the bearer's strikes in EnchanterStrikeDamage; the nameplate chip shows ", half". All tiers rewritten (T3 also Names the nearest other enemy; T4 lasts the rest of the fight).
- **Dominion (§4):** retarget aoe 2, then name_condition [move, attack] 4 for 1 turn, then 2 Weave. All tiers rewritten (T4 is global, 6 damage, 3 turns).
- **Read the Weave (§4):** draw 1 plus 1 Weave (no scry).

## Notes
- Cipher self-test goldens build from their own stored target and verbs, so card changes do not affect them. Live checks only need a verb, which all halves still have.
- Remaining Enchanter work from the doc: the 14 new cards (Geas-Binder, Puppeteer, Benefactor, Wardwright, The Seventh Name), Benefactor Names on allies, and compel `chosen_path` (needed for Puppet's Errand).
