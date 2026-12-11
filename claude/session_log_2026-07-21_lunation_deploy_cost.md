# Session log — 2026-07-21 — Lunation cadence: deploy = one whole lunation + legibility

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8.
**UNCOMMITTED.** One file: `Scripts/Systems/Strategic/StrategicView.cs`.

## Reported symptom
"Something in the extraction system isn't working — either it's not communicated
well enough, or the lunation cycle isn't working properly." User was deploy/extract
cycling to churn game state; every extract read `Gold: 0, Splinters: 0, Encounters: 0`.

## Diagnosis (from the log, then confirmed against source)
**The lunation counter was NOT broken.** `CalendarState.AdvancePhase()` is correct;
`Deploy()` was calling it `PhasesPerDeploy = 3` times per deploy, so
`lunation = 1 + floor(totalPhases/8)` — reproduced the pasted log line-for-line
(P3/L1 … P27/L4). The rate (~32 deploys / 12-lunation cycle) matched the
single_world_refactor exploration-pacing intent.

The real defects were presentation + a model mismatch:
1. **Moon mislabeled.** `Deploy()` printed `New lunation: N (CurrentPhaseName)`. A
   3-phase step overshoots the new moon (phase 0, "The Veiled") by 1–2 phases, so
   lunation 2 got announced as "The Quickening", 3 as "The Forgelight", etc. — the
   moon borrowed whatever beat it landed on.
2. **Phase names out of order.** 8 names are a lunar cycle (New→Full→Waning) but
   `gcd(3,8)=1` → landed phases parade 3,6,1,4,7,2,5,0. All eight appear across 8
   deploys, but shuffled (Full Moon → then a First-Quarter beat). That backwards
   lurch is the "something's off" feel.
3. **Deploy never showed its time cost.** `ShowDeployConfirm` listed location/range/
   party but nothing about the 3 phases spent — the doomsday clock burned silently.

Notably `AdvanceLunation()` already existed with the docstring *"the cost of
deploying one expedition"* — the calendar author's original intent was 1 deploy =
1 lunation; `Deploy()` had diverged to the 3× phase loop.

## Ruling (user, 2026-07-21)
**1 lunation per deploy.** Every expedition turns the moon; always deploys on the
New Moon (The Veiled). ~`LunationsPerCycle` (12) deploys per cycle. User accepted the
tradeoff: fewer expeditions/cycle, maximum legibility.

## Changes — `StrategicView.cs` (1 file)
- Removed `[Export] int PhasesPerDeploy = 3` (not scene-serialized; no other refs).
- `Deploy()`: replaced the `for … AdvancePhase()` loop with a single
  `cycle.Calendar.AdvanceLunation()`; world tick still runs on the crossed boundary
  (now every deploy). New log: `A new moon rises — Lunation N of M begins.`
- Deploy log label: dropped the confusing cumulative `Phase {TotalPhasesElapsed}`;
  now `Lunation N / M · The Veiled (new moon)`.
- `ShowDeployConfirm`: added a **Time cost** row — `1 lunation → Lunation N / M (K left)`,
  or a red Conjunction warning when the deploy will end the cycle.

## Consequences / seams (flagged, not blocking)
- **`PhaseSchools` / per-phase school affinity is now frozen at index 0** (always
  Necromancer) if ever wired — whole-lunation deploys only ever rest on phase 0.
  Nothing reads it today (pure seam), but "phase→school mapping is locked design"
  per CalendarState. Revisit if that feature gets built.
- **Eclipse seam (Phase 4):** `EclipseOmen.LandsOnPhase` is only reachable at phase 0
  now. An eclipse-interception model must key off the lunation, or temporarily
  restore phase-stepping for a deploy that would cross a scheduled eclipse. Noted in
  a `SEAM` comment at the `AdvanceLunation` call.
- HUD calendar readout (`Lunation X / M · The Veiled`) now shows a constant phase
  name — accurate (always new moon at rest) but left unchanged to keep the diff tight.

## Verify (static only — no .NET SDK on the cloud box)
Braces 244/244, parens 891/891, brackets 32/32 balanced. No remaining
`PhasesPerDeploy` / `AdvancePhase` refs in StrategicView. **In-engine confirm owed:**
deploy → HUD lunation +1, "A new moon rises" log, corruption/council tick once per
deploy; deploy-confirm shows the Time cost row; deploying at Lunation 12 shows the
Conjunction warning and ends the cycle on return.
