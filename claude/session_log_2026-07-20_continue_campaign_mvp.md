# Session log — 2026-07-20 — Continue-campaign transition (MVP + escalation + legibility)

Bound to **desktop-2e3anmt**, `D:\Development\Fractured Arcana`. Model claude-opus-4-8.
**UNCOMMITTED.** Implements the mechanic in `claude/progression_persistence_model_v1.md` §4–6.

## What was built
The **Continue** (press-your-luck) transition: at the Grand Conjunction the player may
hold the current timeline into a harder next year instead of letting it unmake. Plus the
escalation it triggers — now felt in travel (corruption tide), combat (threat-scaled
enemies, region AND capstones), and surfaced on the HUD.

## Files changed (5)
- **`Scripts/Data/SaveState/CycleState.cs`** — new `public int CampaignYear = 1;`
  (fresh timelines default to 1; `BeginNewCycle`'s `new CycleState{}` inherits that).
- **`Scripts/Systems/Campaign/CampaignEscalation.cs`** *(new)* — the escalation module.
  `Apply(CycleState)`: per-year "world hardens" pass — corruption tide
  (+`CorruptionTidePerYear`=8 to every land tile, byte-clamped 100) + `SeasonalThreatLevel
  += ThreatLevelPerYear`(=1). `CombatDifficultyMult(cycle)` = `1 + SeasonalThreatLevel ×
  ThreatDifficultyStep`(=0.10): the per-year enemy-difficulty scalar. Constants are the
  PRIMARY dial (progression doc §9). WorldTile is a struct → r/m/write-back.
- **`Scripts/Data/SaveState/SaveManager.cs`** — new `ContinueCampaign()`: keeps
  `ActiveSave.Cycle`, `CampaignYear += 1`, `Calendar = new CalendarState()` (L1/phase0/no
  eclipses), clears `PendingStraggleLunations`, calls `CampaignEscalation.Apply`, `Save()`.
  No `LoopRecord` archive, no deck reseed. Contrast `BeginNewCycle` (unmakes → fresh gen-1).
- **`Scripts/Systems/Strategic/StrategicView.cs`** — (a) `ShowConjunction` offers two
  buttons: **"Perfect the Timeline (Year N)"** → `ContinueCampaign()` + reload
  `StrategicScene.tscn` (its `_Ready` re-reads the preserved+escalated `Cycle.World`);
  **"Let It Unmake (Return to Campus)"** → existing reset (`CycleEndedByConjunction=true` →
  campus → `BeginNewCycle`). (b) `BuildHud` legibility line atop the calendar panel: Year 1
  reads "a pristine timeline" (subtle); Year >1 reads danger-colored "⚠ Year N · the world
  hardens (+X% foes)" where X = `SeasonalThreatLevel × ThreatDifficultyStep × 100` — so the
  player can read the escalation and time the bank.
- **`Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs`** — threat now scales
  combat everywhere (user ruling 2026-07-20: **scale both, shared knob**):
  - REGION: `DifficultyMultAt` return `× CombatDifficultyMult(cycle)`.
  - ARCHMAGE groups: 3 `PickFromArchmage(...)` sites, flat `1.0f` → `CombatDifficultyMult(cycle)`
    (authored base × timeline threat).
  - SHARD GUARDIAN: `BuildGuardianEncounter` — `mult = GuardianDifficultyMult(1.6) ×
    CombatDifficultyMult(cycle)`, applied to the def + every EnemySlot.
  All ×1.0 at Year 1 (threat 0), so year-1 balance is untouched. HP on √mult, damage linear.

## Also amended earlier this session
- `EternalLedger.cs` tier-rule comment: "no raw combat power" → the loom MAY grant
  permanent power (campus = intentional engine), pointing at the progression doc.

## Verify (static only — no .NET SDK on box, per practice)
Braces balanced on all edited + new files; SaveManager's −3 paren delta is pre-existing
string/comment parens (confirmed vs backup). Symbol wiring 1:1: `ContinueCampaign`,
`CampaignEscalation.Apply`/`CombatDifficultyMult` (5 calls in ExpeditionManager = 1 region +
3 archmage + 1 guardian), `CampaignYear`, HUD year labels, `_Ready` reads `Cycle.World`.
Assertion-guarded patches (each anchor matched its expected count). Backups in `_to_delete/`.

**In-engine confirm owed:** reach a Grand Conjunction → "Perfect the Timeline" → year
increments, calendar resets to L1, HUD shows "Year N · +X% foes", corruption deepens,
region + guardian + archmage fights get tougher, SAME world/deck/staging retained;
"Let It Unmake" still yields a fresh gen-1 world.

## NOT done / caveats (all consistent with progression doc §9 "downstream")
- **Continue is offered at EVERY Conjunction**, not gated on a Convergence victory —
  victory/defeat isn't wired to the transition yet (the Conjunction is a pure deadline;
  `CampusScreen` hardcodes `"ConvergenceDefeat"`). The press-your-luck DOWNSIDE (defeat →
  gen-1) already exists as today's reset. Gate Continue on victory when the Convergence
  battle lands. **This is the last big downstream piece.**
- Escalation steepness (`CorruptionTidePerYear`=8, `ThreatDifficultyStep`=0.10) are untuned
  first guesses — the primary dial. Capstones share the region step; if spiky bosses
  compound too fast, split off a separate gentler `CapstoneThreatStep`.
- Uncommitted; `_to_delete/` holds the `.contbak`/`.thbak`/`.legbak`/`.capbak` backups
  awaiting manual delete.
