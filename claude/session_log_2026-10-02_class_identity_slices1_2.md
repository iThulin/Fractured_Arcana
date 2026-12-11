# Session log 2026-10-02: class identity build, slices 1–2

Follows the class identity design pass (`docs/class_identity_*_v1.md`, `docs/the_register_v1.md`, `docs/narrative_frame_addendum_r7_register.md`). Applied directly on the Mac checkout (`~/Development/Fractured_Arcana`, base `3c424c9`). Combined diff: `Claude outputs/class_identity_slices1-2_2026-10-02.patch` (md5 `5f43f1c0…`). **Not compiled.** No .NET SDK is reachable from the session, so `tools/build-check.sh` is the gate.

## Slice 0: Fundamentals ladders unlock
- `CardUpgradeScreen.cs`: removed the `isGeneric` 1/1 early return and the unused local. Adept-school cards now climb their authored ladders to the named perfected forms (`class_identity_adept_v1` §6).

## Slice 1: cleanup
- **Trap system retired** (`class_identity_tinker_v1` §2b): removed `TrapSystem` and `PlaceTrapEffect` (`TinkerPipelineEffects.cs`), the `place_trap` registration, `TrapSystem.Clear()` (`CombatManager.cs`), `TrapSystem.OnUnitEntered` (`Unit.cs`), and the schema enum entry. No card used it.
- **Renames (card ids unchanged, so saves are unaffected):**
  - Warding Glyph → **Warding Theorem** (tiers: Mirror Theorem, Aegis Theorem).
  - Enchanter The Grand Design → **The Architecture** (tiers: The Greater Architecture, The Master Architecture).
- **Glyph cipher golden re-pinned** for The Architecture's top half, using `tools/glyph_cipher` (row `0xBDEC9B96`, aggregate `0xEDA4B327`). Checks:
  - The aggregate method reproduced the old `0xEF7EE845` exactly before the change.
  - Exactly one of the 42 rows changed.
  - `verify.py`: ALL ASSERTIONS PASS.
- **Python mirror drift fixed:** `corpus.py` lacked `negate_action` (added with The Seventh Layer) and crashed. Added it (tag Control). The Seventh Layer still has no golden rows; that's deliberate scope, so add its goldens when the Enchanter rewording lands.
- **Rote Glyph → Rote Bolt** (`class_identity_adept_v1` §5; id `adept_rote_glyph` kept). The top half is now a Reflex bolt: 3 damage + Slowed (range 4). Ladder: 4 dmg; range 5 / 5 dmg; 6 dmg + Weakened (was Rooted, Druid's verb); perfected form "Rote Perfected", 8 dmg + Stunned. The Chalk Mark bottom half is unchanged.
- **Chainflex:** already fixed upstream (two-step `move_to_tile`). Nothing to do.

## Slice 2: determinism
**Elementalist** (`class_identity_elementalist_v1` §4):
- `ElementalAttunement`: `TieOrder` (Fire > Ice > Storm > Earth), `LastCastElement` (reset at combat start), `HighestElement()`.
- `ElementPick` helper in `ElementalistEffects.cs`.
- **Primordial Surge** and the unused `ElementalConvergenceEffect` imbue **concentric element rings** starting from the caster's highest element.
  - **Doc deviation (deliberate):** the doc said "highest element". A single element on every tile would break the card's "per unique adjacent element" damage, so rings keep the multi-element payoff and stay deterministic. Card text updated.
- **Avatar of Elements:** trail and aura imbue the **element last cast**. Side effect: a Fire trail now marks the tile hazardous, like every other Fire imbue.
- **Ragnarok:** new `ImbueAllTilesOpposedEffect` (`imbue_all_tiles_opposed`). Every tile flips to its opposed element; empty and non-opposable tiles take the caster's highest. `imbue_all_tiles_random` is kept as an alias. Card JSON and tier text updated; schema list updated.

**Druid** (`class_identity_druid_v1` §2a):
- `GrowthManager`: no RNG.
- **Spread:** each Thicket+ source seeds ONE adjacent tile per tick, chosen by spreadMult, then carcass ground, then nearest enemy, then neighbour order. A tile already claimed that tick is skipped.
- **Saplings spread too at Stirring** (`WildingAttunement.SaplingsSpread` replaces the flat `SpreadBonus`; `StirringSpreadBonus` removed). UI tier line: "Saplings spread too".
- **Riot wildlife** goes on the Old Growth nearest enemies (ties by axial). `auto` wildlife = the terrain's first-listed species.
- `growth_profiles.json` `baseSpreadChance` / `carcassSpreadBonus` are now unread. The fields are left in place for compatibility.
- **The next-tick preview UI is not in this slice.** The selection logic is now deterministic, so a preview can reuse it.

## Static checks done
- Brace and string balance on all 13 touched `.cs` files: OK.
- All touched JSON parses.
- No remaining references to removed symbols.

## Housekeeping
`git status` left `.git/index.lock` again (it happens whenever the session runs `git status`). Deletion permission was granted and the lock removed. **Avoid `git status` from the session;** use `git diff`.

## Build gate
Run `tools/build-check.sh` on the Mac; it writes `build.log` to the repo root for the session to read. Then the F10 cipher self-test (expects 42 goldens, aggregate `0xEDA4B327`).

## Build plan for the remaining class-identity work (proposed order)
Each slice ships as an applied diff plus a session log, gated by build-check.

1. **Shared foundations:** the Register bark system (data-driven, rate-limited, toggles); the Elementalist reactions engine plus the Steam line-of-sight hook (smoke reuses it); board-state defaults for non-owners; the growth next-tick preview.
2. **Per-class engines,** one slice each:
   - Chronomancer: Defer/Advance queue, Overdrawn bank, Matured schedules, lookahead, round snapshot
   - Enchanter: `compel_walk`, Name conditions, `NameBroken`, Weave
   - Arcanist: Register leaf / Pen / Babble, `RiderSuppressed`, Red Ink hook, Purloin
   - Necromancer: Grief from loss, discard reads, the Tally
   - Druid: woad, Deadwood, the Druid's strike, hunted mark; check the wildlife `OnDied` gap
   - Tinker: parts
   - Adept: pool flag, the reversed draft and filter, Breadth
3. **Rewordings per class,** with their upgrade ladders, as each engine lands. Enchanter rewordings require re-pinning the cipher goldens.
4. **New cards per class,** including ladders. About 115 cards in all.
