# Session log — 2026-07-17 — Negotiation v2 implemented in-repo

Implements the approved package from `claude/negotiation_redesign_v1.md` (Core + Modules A/B/D) directly in `D:\Development\Fractured Arcana`. Files written to disk, **not yet committed to git** — review and commit after Godot builds.

## Files changed (round 1 — core implementation)

- `Scripts/Systems/Negotiation/NpcArchetype.cs` — data model extended: `NpcStance` + `NpcResource` enums, `DealTerm.StartingPosition/Weight/Position/Locked` + `PlayerFraction()`, `NegotiationEncounterData.NpcResolve/Guile/Poise` (−1 = archetype default), `ArchetypeBehavior.DefaultNpcPool/ResolveDisplayName/RollStance/GiftTokenFor`. Existing tables preserved.
- `Scripts/Systems/Negotiation/NegotiationBarks.cs` — **NEW**: Module D content — spoken-move lines (token × stance, `{term}` substitution), stance tells, NPC-turn barks, squeeze lines, mechanical previews. One table serves the action UI and the log.
- `Scripts/Systems/Negotiation/NegotiationState.cs` — rebuilt turn engine: term board (positions −2..+2), two-sided pools (Offerings feed NPC Resolve), NPC turn AI (Poise → Resolve pull → Guile → cordial gift → hold), stances with honest pre-rolled next, Hostile term-locking, closing squeeze (`BeginShake`/`ResolveSqueeze*` with shown odds), position-scaled gold/rep, `GetDealScore`/`GetStars`. **Phase 0 bug fixes folded in**: single Patience ledger (PatienceUsed/MaxPatience deleted), no everyone-gets-2 floor, Patience freezes the clock + skips the NPC turn + rerolls stance, free `Pass()` added, Chronomancer gets Patience+Insight (was: default → 1 Persuade), Necromancer gets missing Persuade, Insight no longer has negative EV (revealed terms join the board and can be defanged).
- `Scripts/Systems/Negotiation/NegotiationManager.cs` — rebuilt scene UI: stance tell label (portrait hook for Phase 4), NPC pool line (public), term sliders (THEIRS ▢▢▢▢▢ YOURS), spoken-move rows with per-line target OptionButton + "Say it" (Module D) and a "Spoken lines" CheckButton debug toggle to raw chips, squeeze modal with displayed odds, star-rated result panel with per-term epilogue (unflipped hidden clauses called out). **All integrations preserved verbatim**: S3 Beguile TensionShift, S4 spell tuition injection + Cordial gate, S5 ResolvedCordial, C5 patron token, court-standing faction rep, EncounterRouter return path.
- `Data/Negotiations/generic_merchant.json`, `frontier_wilds_commander.json` — added `npcResolve/npcGuile/npcPoise` and per-term `startingPosition`/`weight`. Old JSONs without these fields still load (defaults in code).

**Status: user confirmed round 1 compiles and runs in Godot with zero edits.**

## Files changed (round 2 — encounters + barks, same day)

- **Six new encounter JSONs** in `Data/Negotiations/` — all six archetypes now instantiated:
  - `generic_scholar` — Lector Aldous Vey, Archive Wardens. Patience 10, pool (1,2,2). Hidden salvage-claim penalty.
  - `generic_opportunist` — Silt, gray market fixer. Patience 6, pool (2,3,0) — **no Poise**: she will let a hot table collapse. TWO hidden penalties (finder's cut + deniability clause) — the Insight showcase.
  - `generic_idealist` — Sister Maretta, Wayfarers' Circle waystation. Rep-rich/gold-poor; the Intimidate instant-walkaway rule is now reachable in real play.
  - `generic_survivor` — Old Marrow, last of a dead caravan. Patience 5, starting tension 6. Hidden term is a BONUS (caravan strongbox) — Insight upside showcase.
  - `jade_coast_merchant` — Corvo Saldini, Saldini Combine (canonized from the design prototype). 5 terms incl. hidden favor clause + hidden harbor charts.
  - `sunken_archive_scholar` — Lector Imbrell at the rising stacks. Hidden "sealed wing waiver" rep penalty.
  - New faction ids introduced: `archive_wardens`, `gray_market`, `wayfarers_circle`, `roadbound`, `saldini_combine`.
- `NegotiationEncounterLoader.cs` — **reachability fix**: `PickForTerrain` previously only ever tried `{regionId}_commander` → `generic_merchant`, so four archetypes were dead data. Now pools `{regionId}_{archetype}` for all six suffixes (weighted 2×) plus the five generic archetype encounters, with a quiet `TryLoad` probe (no error spam for absent region files).
- `NegotiationBarks.cs` — full archetype coverage: Scholar/Opportunist/Idealist/Survivor arms added to StanceTell, NpcPullBark, NpcGuileBark, NpcThreatBark, NpcPoiseBark, NpcGiftBark, NpcHoldBark, SqueezeOpen.

All JSONs validated against the C# model field-by-field (camelCase mapping, archetype enum values, position/weight ranges).

## Next steps

1. Rebuild in Godot (round 2 touches 2 C# files — low risk), playtest across archetypes; tune patience/pool/odds constants.
2. Hall of Records star ledger — `GetStars()` computes but nothing persists it yet.
3. Phase 4 (art): portrait states keyed to `NegotiationState.OnStanceChanged` (5 stances × 6 archetypes), table scene backdrops per encounter category, chip objects.
4. Fast follows: school unique moves vs stances, War Room / Courier Station hooks.
