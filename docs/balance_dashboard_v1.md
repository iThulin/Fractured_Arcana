# Balance baseline and dashboard v1

22 December 2026. Extend the headless player described in
`docs/headless_combat_v1.md`. Preserve gameplay values, saves, decisions
and finale boundaries. Count committed player movements in headless field
battles using the debug launcher's existing counter. Do not emulate actions
or add outcomes to get a complete sample.
Use the fresh test guild's starter deck for fixed battles. The debug editor
can infer a different school from the companion's cards in an Adept deck.
Keep the requested school and require actual deployment to match it.

## Baseline

Use named, reproducible cohorts with saved manifests and case reports.
Cover every school and companion on the same fixtures, enemy lineups
at two strengths, the objective circuit, multistage attrition, normal
guilds and controlled field policies. Record a longer progression sample.
Separate repeated shuffles from world seeds. Preserve misses and stops.
Version the plan, targets and compact reference data so future runs can
use exactly the same inputs. Reject mixed builds within one snapshot.
Keep the game version, engine, fingerprint and raw case links visible.
Use the existing Python runner and isolated profiles. Allow resume, replay
and a local report rebuild without launching Godot. Allow selection of
one or more named suites for a new run or replay. Save the selected
reference alongside the inputs before starting so a resumed comparison
keeps the same pairs.

## Reading the dashboard

* Build a portable, offline report. Expose cohorts, filters, sample sizes,
  encounter results, school and companion heatmaps, duration, casualties,
  field outcomes, progression, equipment, recruitment, quests, buildings,
  resource history, and case inspection. Support data export.
* Score only recorded results. Count a stopped guild as observed and
  distinguish it from one finishing its plan. Exclude the whole case for
  limits, errors, timeouts and missing results. Surface them with replay
  details. Keep routed battles separate from fixtures. Never pool combat,
  attrition sequences and guilds into a common win rate.
* Compare saved batches on identical expanded inputs within each cohort.
  Pair duplicates in order. Report missing and incomplete pairs. Pair
  policy variants on all other settings. Preserve denominators when
  aggregating. Different paths may have different battle counts.
* Targets are editable working hypotheses for the bot. Show small samples,
  achieved counts, denominators and the cost of victories. Separate field
  gold from contract income and net balances. Distinguish construction
  from a tier upgrade, report unmet milestones, and show the number of
  guilds remaining on each trip. Compare decisions only where enabled.
  Never interpret bot win rates as human difficulty estimates.
