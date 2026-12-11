# Session Log — 2026-07-22: Steps 5 & 6 — Flag-gated Ripples + Echo Seeder

Continuation of the 9-step quest architecture build. Steps 3-4 shipped earlier this session; this segment ships Steps 5 and 6.

## Step 5: Flag-gated ripples — SHIPPED

Added encounter-level visibility gating so ripple encounters (triggered by quest events) only surface when their trigger flag is set. Previously, gating only existed at the choice level (RequiredFlag on EncounterChoice), which would cause ripple encounters to show as empty "Move on." encounters when trigger flags weren't set.

### Files modified (4)

1. **NarrativeEncounterData.cs** — Added `RequiredFlag` field (string) on `NarrativeEncounterData` class, after RegionTags. When non-empty, the encounter is only eligible for selection when the flag is set (checked via `GuildSaveData.HasFlag`, which reads BOTH timeline WorldFlags and permanent MetaNarrativeFlags). Used by ripple encounters to gate on `qe_*` trigger flags from the event shim, and by echo encounters to gate on `echo_*_eligible` seeder flags.

2. **NarrativeEncounterLoader.cs** — `PickRandom` gains a fourth parameter `GuildSaveData save = null` (optional, backwards-compatible). In the eligibility loop, encounters with a non-empty `RequiredFlag` are skipped when `save` is null or `save.HasFlag(enc.RequiredFlag)` returns false. `LoadForRegion` now also loads `ripples.json` alongside region-specific, generic_encounters, and fragment_arcs pools.

3. **EncounterAssembler.cs** — `ForDisplay` display-clone now copies `RequiredFlag` alongside other fields, preventing the field from being lost when encounter bodies are assembled for display.

4. **ExpeditionManager.cs** — Call site at `TriggerNarrativeEncounter` (line 1822) now passes `SaveManager.ActiveSave` as the fourth argument to `PickRandom`.

## Step 6: Echo seeder + text templating — SHIPPED

Two-part system: a worldgen pass that seeds echo-eligible flags from permanent records, and a text templating extension that resolves save-data tokens in encounter text.

### Files created (1)

1. **EchoSeeder.cs** — NEW. Static class with `Seed(GuildSaveData)` method called from `CampusScreen.EnsureCycleWorld` after world generation. Samples eight echo sources:

| Echo | Source | Eligible Flag | Seen Flag |
|------|--------|---------------|-----------|
| 5.1 The Standing Debt | DealRecords.Count > 0 | `echo_standing_debt_eligible` | `echo_standing_debt_seen` |
| 5.2 A Stranger's Shrine | HonoredDead with WasAlly | `echo_strangers_shrine_eligible` | `echo_strangers_shrine_seen` |
| 5.3 The Shape of the Scar | MetaNarrativeFlags `fragment_*_trial_passed` | `echo_shape_of_scar_eligible` | `echo_shape_of_scar_seen` |
| 5.4 The Song Nobody Wrote | LoopRecord Victory/ConvergenceDefeat | `echo_song_nobody_wrote_eligible` | `echo_song_nobody_wrote_seen` |
| 5.5 The Guestbook | MetaNarrativeFlags `campus_*_complete` | `echo_guestbook_eligible` | `echo_guestbook_seen` |
| 5.6 The Style | HonoredDead with CompanionId | `echo_the_style_eligible` | `echo_the_style_seen` |
| 5.7 Village That Always Burns | LoopHistory.Count >= 2 | `echo_village_burns_eligible` | `echo_village_burns_seen` |
| 5.8 Kept Notes | 2+ `dossier_astrologer_hint` MetaNarrativeFlags | `echo_kept_notes_eligible` | `echo_kept_notes_seen` |

Eligible flags go to `CycleState.WorldFlags` (timeline-scoped — re-seeded each cycle). Seen flags are checked against `MetaNarrativeFlags` (Eternal — once seen, not re-seeded). Also caches substitution values: `dead_companion_name`, `dead_companion_school`, `dead_companion_region`, `deal_npc_name`, `deal_faction`, `convergence_outcome`, `convergence_school`, `style_companion_name`, `style_companion_id`, `cycle_count`, `cycle_number`, `guild_name`.

### Files modified (2)

2. **EncounterAssembler.cs** — `Assemble` method now does two-pass token resolution: tries fragment library first (existing behavior), then falls back to `EchoSeeder.Substitutions` for save-data tokens. `ForDisplay` now also templates the Title (echo encounters may have titles like "A Shrine to {dead_companion_name}").

3. **CampusScreen.cs** — `EnsureCycleWorld` calls `EchoSeeder.Seed(SaveManager.ActiveSave)` after world generation and system resets, before `SaveManager.Save()`.

## Design decisions

- **Eligible flags are timeline-scoped** (WorldFlags, not MetaNarrativeFlags): they need to be re-evaluated each cycle because the save state may have changed. The `echo_*_seen` flags ARE Eternal because an experienced echo should not repeat verbatim.
- **TrySeed helper** checks both the seen flag (skip if present) and the eligible flag (skip if already set this cycle) for idempotency.
- **Substitution cache is static** — populated once at `Seed()`, consumed by `EncounterAssembler` during the cycle. Cleared at start of each `Seed()` call.
- **Title templating added** to ForDisplay — echo encounter titles can reference save data (e.g. "A Shrine to {dead_companion_name}").
- **PickRandom's new parameter is optional** (`save = null`) — backwards-compatible; existing calls without save data continue to work, they just skip encounter-level flag gating.

## Next

Steps 7 (companion arc framework) and 8 (archmage resolution pipeline) are flagged in the build order as "real systems deserving design confirmation before code." Stopping here for user review before proceeding.
