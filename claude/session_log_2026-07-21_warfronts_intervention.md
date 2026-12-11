# Session log — 2026-07-21 (part 3) — Warfronts + three-sided siege intervention

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8.
**UNCOMMITTED.** Follows `session_log_2026-07-21_kingdom_sieges_and_seams.md`.

## Ruling (user, 2026-07-21)
Sieges become **warfronts** — the visible, intervenable form of a siege. Player role:
**full three-sided** (Defend / Seize for the guild / Aid the aggressor). Resolution:
**war of attrition** — a warfront is a persistent 0–100 Advance bar; one expedition
swings it; repelled at 0, province falls at 100.

Provenance note: no written warfronts spec existed — only the `run_structure_v2`
**Warfront region archetype** (heavy combat, always-Stronghold, martial-favored) and a
reserved "warfronts" slot in `OverworldFactionManager`. Design reconstructed with the user.

## Model
A silent `BorderPressure ≥ 100` flip is replaced by: pressure ≥ **WarfrontOpenThreshold
(60)** opens a `Warfront` (aggressor→defender, Advance bar starting 15, front tile = a
defender tile bordering the aggressor). Each lunation the aggressor pushes the bar
(base 6 + gap×10, +8 if defender unstable, −8 if player-influenced, −10 if the corruption
edge is lost). Advance ≥100 → the province **falls** (control flips to aggressor; the old
FallToAggressor logic); ≤0 → **repelled** (or **seized by the guild** if the player landed
a Seize push first — `ControllingFactionId = "guild"`, influence 100).

**Intervention:** a warfront renders a red ⚔ marker at its front tile. Clicking opens a
three-button dialog (Defend / Seize / Aid attacker). A side sets
`CycleState.PendingWarfrontId/Side` and deploys to the front by synthesising a StagingPoint
there and calling the existing `Deploy()` (so it costs a lunation and ticks the world like
any sortie). On return, `StrategicView._Ready → ResolveReturnedWarfrontIntervention` reads
`RunResultData.ReachedObjective` (extracted alive = success) and calls
`KingdomTickSimulation.ApplyIntervention`, swinging the bar ±45 (win) / ∓20 (loss) in the
side's favour and resolving the front immediately so the outcome shows on return.

## Files
- **`Scripts/Data/SaveState/Warfront.cs`** *(new)* — `Warfront` + `WarfrontSide` enum.
- **`Scripts/Data/SaveState/CycleState.cs`** — `List<Warfront> Warfronts`,
  `PendingWarfrontId`, `PendingWarfrontSide`.
- **`Scripts/Systems/Strategic/KingdomTickSimulation.cs`** — warfront open/advance/resolve
  (replaces the instant flip); `ApplyIntervention`; `FallToAggressor`/`SeizeForGuild`/
  `FindBorderTile`; `GuildFactionId = "guild"`. Warfront dials at top are the primary knobs.
- **`Scripts/Systems/Strategic/StrategicView.cs`** — `BuildWarfrontMarkers`,
  `ShowWarfrontIntervene` (3-sided dialog), `CommitWarfrontIntervention`,
  `ResolveReturnedWarfrontIntervention` (in `_Ready`); `FactionDisplay` handles "guild".

## Verify (static only — no .NET SDK on cloud box)
Braces/parens/brackets balanced on all four. `SiegeThreshold` fully removed (bar replaces
it). **In-engine confirm owed:** run lunations → "War breaks out" report + a ⚔ marker
appears at a corrupted border; the Advance % climbs each lunation; deploy into it, pick a
side, extract → the bar swings and the front resolves (Defend repels / Seize flips it to
the guild / Aid speeds the fall); a fallen or seized province recolours on the Political
lens; front never opens on the convergence seat.

## Known limitations / follow-ups (flagged, not built)
- **The intervention expedition is a normal window at the front**, not yet the region
  `siege` encounter pool / heavy-combat Warfront-archetype profile. Wiring the siege pool
  + Stronghold objective into the front deploy is the next polish (ExpeditionManager /
  encounter selection).
- **Aid/Defend faction-standing consequences are report-only** — no reputation/court
  standing change yet (that's the council/reputation system).
- **Guild-held provinces have no dedicated map colour** — they read via the Reach lens
  (PlayerInfluence 100) and "the Guild" label; a Political-lens guild tint is a follow-up.
- **Quit mid-intervention-expedition** leaves `PendingWarfrontId` set; the next expedition
  return would apply to it. Low-harm edge; add a "was-warfront-deploy" guard if it bites.
- Success metric is currently "extracted alive"; tighten to "won a fight at the front"
  (EncountersWon ≥ 1) once the siege-pool deploy lands.
