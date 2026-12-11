# Session log — 2026-07-29 — Run event journal (RunEventLog) — UPDATED with verification

Cloud session; folder `D:\Development\Fractured Arcana` connected via device bridge.

## Why
Playtest 2026-07-29: user came out of a run with three battles + a negotiation and "basically 0 gold" and no way to reconstruct what happened. Existing telemetry (`CombatTelemetry` per-fight/per-cast, `NegotiationTelemetry` per-table) covers its own island only; nothing records the run-level chronology — narrative choices, POIs, drains, or the run-end banking math.

## What was built
**New: `Scripts/Systems/Overworld/Expedition/RunEventLog.cs`** — third telemetry sink, CombatTelemetry file-plumbing pattern. Per expedition it writes a paired
- `user://run_logs/run_<yyyyMMdd_HHmmss>.log` — human-readable chronology, one line per event with deltas + running totals (`G: S: HP: St: @(world coord)`), header/summary blocks;
- `user://run_logs/run_<id>.csv` — same events, columns `run_id,when_utc,seq,event,detail,gold_delta,splinter_delta,hp_delta,steps_delta,gold_total,splinter_total,hp,steps_remaining,coord`.

Windows location: `%APPDATA%\Godot\app_userdata\Fractured Arcana\run_logs\`. Gated `#if DEBUG` like CombatTelemetry. Every write is an immediate append (crash loses nothing). Static state survives combat/negotiation scene round-trips, so one run = one file pair; `Begin` fires ONLY on the fresh-deploy branch of `ExpeditionManager._Ready`.

**Modified: `ExpeditionManager.cs`** — private `LogRun(type, detail, deltas…, at)` bridge (stamps totals + world coord) and ~24 hooks:
run_start/campus_bonus/debug_grant · step (per move, terrain in detail) · exhaustion / terrain_drain / corruption_drain / leash_drain · cast_exposure (tier-3 ground) · rest_site / outpost / gold_find · narrative_start / narrative_choice (actual clamped deltas via before/after capture; learned spells + Tranche-2 rewards in detail) · archmage_resolution / guardian_bypassed · combat_start (encounter id, tier, foe count, guardian key) / combat_end (victory with rewards; DEFEAT with casualty note) · negotiation_start (patrol-parley tagged) / negotiation_end (deal + rep, or no deal; actual clamped gold delta) · shard_collected / staging_point · `End()` from all three run-end paths (extract / emergency_extract / failed) stating **BANKED vs FORFEITED**.

## VERIFIED WORKING (2026-07-29, two real runs)
`run_20260729_160516.csv` (cogwork_reach, extracted 156g/32sp banked) and `run_20260729_163028.csv` (1 fight, emergency extract) captured complete chronologies — combats with rewards, narrative choices, deal deltas, per-step terrain, rest/outpost, run_end banking verdicts. The CSV answers the original "where did my gold go" question by construction: hand it to Claude or a spreadsheet.

## Design notes for the gold mystery (all since confirmed in play)
1. **`BankResources(extracted:false)` forfeits ALL run gold** — confirmed twice: caravan_reavers wipe (25g lost), corruption wipe on the warfront run (90g lost + Ruslan Vane permadead).
2. **Negotiation `GoldDelta` can be negative** and is clamped at 0 — confirmed: "The Fixer at the Crossroads" deal at −6g, 1★.
3. Baseline faucets small: rest +15g, outpost +25g, finds 15–35g; combat 18–48g observed.

## Analysis loop
After a playtest: grab the run's `.log` to skim, or hand the `.csv` to Claude ("sum gold_delta by event type", "where did HP go"). Delete `run_logs/` anytime; files are append-only and per-run.
