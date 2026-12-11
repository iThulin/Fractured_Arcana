# Session log — 2026-07-21 (part 2) — Moon/eclipse seams fixed + Kingdom drift & sieges

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8.
**UNCOMMITTED.** Follows `session_log_2026-07-21_lunation_deploy_cost.md` (1 deploy = 1 lunation).

## Part A — fixed the two seams the deploy-cost change exposed

**1. Moon name + school affinity were frozen at phase 0.** Whole-lunation deploys
always rest on `CurrentPhase == 0`, so `CurrentPhaseName`/`CurrentPhaseSchool` (indexed
by phase) were stuck on The Veiled / Necromancer. Fix (`CalendarState.cs`): the eight
named beats are now carried by the LUNATION —
`MoonIndex => (CurrentLunation - 1) % PhasesPerLunation`, with `CurrentMoonName` /
`CurrentMoonSchool`. Each lunation is the next moon in lunar order (L1 Veiled/New →
L5 Naming/Full → L8 Last Thread, wrap at L9). The old phase accessors remain for the
lower-gear `AdvancePhase` API. `StrategicView` HUD, deploy log, straggle log, and the
moon-turn announcement now read `CurrentMoonName`/`CurrentMoonSchool`
("The moon turns — Lunation N: The Naming (Adept ascendant).").

**2. Eclipse seam only reachable at phase 0.** `GetEclipseDueNow()` is now
LUNATION-keyed (fires when the calendar reaches the omen's lunation, phase-agnostic).
Added `CalendarState.ScheduleEclipseInLunations(n, reason)` — a general "plant a future
strategic beat" primitive that sieges / timed assaults / eclipses share.

## Part B — Kingdom drift & sieges (user pick for first lunation-driven mechanic)

Built the unbuilt Phase-2 `KingdomTickSimulation` on fields `KingdomState` already
shipped (`Stability`, `BorderPressure`, `PlayerInfluence`, `ControllingFactionId`).
Runs in `RunLunationTick` AFTER `CorruptionSpread` (corruption = environment, sieges =
politics that follow). Per lunation, per province:
1. **Stability drift** — own corruption (0–3) erodes it (−6/level); PlayerInfluence ≥ 40
   steadies (+4); clean provinces heal +2 toward baseline 50.
2. **Border pressure** — a hotter-corrupted neighbour exerts `gap × 18` (+14 if the
   defender is below the instability floor 30); bleeds off −12 when the gradient reverses.
3. **Siege flip** — at pressure ≥ 100 the province falls: `ControllingFactionId` flips
   to the aggressor (the map recolours on next render), stability → 20, influence → 0,
   its border tension resets. The convergence seat corrupts but never rules and never
   falls; only a neighbour with a real faction can annex.

**Visibility (honouring the "communicate the clock" ethos):** flips append a line to new
`CycleState.PendingSiegeReports` ("⚠ The Amber Downs has fallen to The Engineer — your
hold there is lost." when a held staging point / influence ≥ 40 is involved). The HUD
renders a red **"Word from the frontier"** panel on return to the map; `Deploy()` clears
the list at the top of the next sortie (news = since-last-sortie).

## Files (this part)
- **`Scripts/Systems/Strategic/KingdomTickSimulation.cs`** *(new)* — the tick; cached
  kingdom adjacency (same tile-border derivation as CorruptionSpread); tuning consts are
  the primary dials; `Tick(cycle, factionDisplay)`, `Reset()`.
- **`Scripts/Data/SaveState/CalendarState.cs`** — MoonIndex/CurrentMoonName/
  CurrentMoonSchool; lunation-keyed `GetEclipseDueNow`; `ScheduleEclipseInLunations`.
- **`Scripts/Systems/Strategic/StrategicView.cs`** — moon-name displays; RunLunationTick
  calls `KingdomTickSimulation.Tick(cycle, FactionDisplay)`; Deploy clears reports; HUD
  frontier-news panel.
- **`Scripts/Data/SaveState/CycleState.cs`** — `List<string> PendingSiegeReports`.
- **`Scripts/Systems/Campus/CampusScreen.cs`** — `KingdomTickSimulation.Reset()` beside
  `CorruptionSpread.Reset()` on new-world gen.

## Verify (static only — no .NET SDK on the cloud box)
Braces/parens/brackets balanced on all five. Adjacency/corruption-key derivation mirrors
the proven CorruptionSpread pattern (TemplateRegionId → campaign corruption). **In-engine
confirm owed:** run several lunations → `[Siege]` logs; a corrupted frontier province's
control flips and the Political lens recolours it; the frontier-news panel shows on
return and clears on next deploy; the convergence seat never flips.

## Tuning + next
- Steepness of `StabilityDecayPerCorruptionLevel` / `BorderPressurePerCorruptionGap` /
  `SiegeThreshold` are first guesses — sieges should bite in the back half of a cycle,
  not lunation 2. Watch a full 12-lunation cycle and tune.
- **Follow-ups seamed but not built:** player *intervention* in a siege (defend a
  threatened province via an expedition before it flips — the pressure is already
  readable per-neighbour); a siege omen scheduled via `ScheduleEclipseInLunations`;
  wiring `CurrentMoonSchool` into an affinity buff; and **travel-time** (still needs a
  design definition in the single-world/window model).
