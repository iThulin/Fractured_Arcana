# Session log — 2026-07-29 — Enchanter glyph-grid softlock + companion card fixes

Same session as the RunEventLog work; folder `D:\Development\Fractured Arcana` via device bridge. **Written to disk uncommitted — user to compile, verify, commit.** Diagnosed from the user's pasted playtest console log (Seraphine Duskwell, Enchanter companion, Sunken Archive run).

## Symptom chain (from the log)
1. `GlyphManager.Rearm` NRE at GlyphManager.cs:255 — twice; the second inside `DrainTriggerStackAsync → StrikeTile → ExecuteMeleeIntent → RunEnemyTurn`, killing the enemy-turn async chain → combat softlocked (endless `Step → Main/End`, `Stack empty` loop with no turn progression).
2. `ERROR: Companion 'Seraphine Duskwell' references missing card 'enchanter_snare_glyph' / 'enchanter_hex_mark'` → wizard deck built with **0 companion cards** despite both card JSONs existing with those exact ids, status `ready`.

## Root causes
**A. GlyphManager never receives the grid.** `GameState` ctor runs `Glyphs = new GlyphManager(Grid)` while `Grid` is still null. `CombatManager` later sets `State.Grid = grid` and even REBUILDS `State.Memorials = new MemorialManager(grid)` — but never hands the grid to the already-constructed GlyphManager, and nothing anywhere called `SetGrid`. Consequences: every board-wide glyph op silently no-opped behind `_grid?.Tiles == null` guards — `Tick` (start-of-turn triggers + timed expiry; the `State.Glyphs?.Tick(State)` call WAS wired, just inert), `TriggerAll` (Glyph Network), `Link` (Sigil Link), `FireLinked`, `NearestFriendly` (why Compel logged "no reachable friendly glyph"), `CountFriendly`. Only enter-triggers worked (they fire from `Unit.PlaceOnTile` via `tile.Glyph`, no grid needed). `Rearm` was the single unguarded method → the NRE.

**B. Companion card lookup by display name.** `CombatManager.BuildCompanionCardList` resolves `contributedCardIds` (JSON ids like `enchanter_snare_glyph`) via `CardDatabase.GetByName`, which compared only `Prebuilt.CardName` ("Snare Glyph"). Ids never matched → all companion contributions dropped, for every companion, not just Seraphine.

## Fixes (3 files)
1. `CombatManager.cs` (~line 3722): `State.Glyphs?.SetGrid(grid);` immediately after `State.Grid = grid;`, beside the Memorials rebuild. Comment documents the ctor-ordering trap.
2. `GlyphManager.cs` `Rearm`: added the same `if (_grid?.Tiles == null) return 0;` guard its siblings have (defense in depth for direct-launched scenes).
3. `CardDatabase.GetByName`: now matches `bp.Id` (case-insensitive) first, then falls back to display-name matching. Companion decks should log `2 companion` for Seraphine.

## Expected after compile
Rearm works and can no longer softlock; Binding Rune (StartOfTurn) actually fires; Sigil Link/Glyph Network/Compel operate on real glyph sets; timed glyphs expire; Seraphine's Snare Glyph + Hex Mark join the player deck.

## Noted, not bugs / not fixed here
- "Recruited Seraphine Duskwell for 0 gold" — her JSON has `recruitmentCost: 0` (unlock via negotiated deal); intentional as authored.
- Known stub effects logged as such: Spell Anchor (cast-twice), Mirror Ward (reflection), mana_taxed cost-up, geas on-move punish — all await cast-pipeline/status hooks per their own log lines.
- "Playing X … Card → Graveyard: Y" name mismatches are dual-half cards (blueprint id vs half names), not a bug.
- The playtest log also confirms the gold economy telemetry motive: run income was 18g + 30g combat, −6g negotiation deal, +15g×2 rests, +25g outpost — RunEventLog (same-day session) now records all of it.
