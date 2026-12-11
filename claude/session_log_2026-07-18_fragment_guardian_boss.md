# Session log — 2026-07-18 — Fragment guardian boss combat

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8. **UNCOMMITTED.**

## Scope + the honest cut
User chose "fragment setpieces + boss" (convergence.docx Phase 4: dedicated sub-region + guardian). Two halves with very different risk:
- **Guardian boss combat** — tractable, reuses the existing combat launch. **BUILT.**
- **Dedicated sub-region** (small map, reduced-vision fog, tight step budget) — requires surgery on the mid-refactor expedition system (the live expedition is a sliding *window over one world*, not standalone small grids; the legacy region-grid path is dormant). High-risk to build blind (no compile/test). **DEFERRED** as a larger follow-up.

So this pass turns the fragment **trial** from a menu choice into a real boss fight.

## Design
Each fragment trial now branches:
- **School-aligned** ("Speak in its own tongue"): unchanged — bloodless bypass, sets `<key>_trial_passed` + teaches the school spell. The alignment payoff is now *"skip the boss fight."*
- **Everyone else** ("Face the guardian in battle"): launches a **Boss-tier combat** against a themed 3-unit guardian. **Winning** sets `<key>_trial_passed`; losing leaves the arc open to retry (the trial encounter isn't marked complete on the guardian path).

Reuses the real combat pipeline (`CommitCombat` → `Battlefield.tscn` → `EncounterRouter` return), so it's the same round-trip as any POI fight, plus a guardian tag.

## Files changed
- **`EncounterRouter.cs`** — `SavedCombatGuardianKey` (survives the scene swap; identifies the fragment on a win).
- **`NarrativeEncounterData.cs`** — `EncounterChoice.LaunchGuardian` (fragment key; when set, the choice launches guardian combat instead of resolving).
- **`ExpeditionManager.cs`** — `CommitCombat` gained a `guardianKey` param (sets/clears the router tag); `OnNarrativeCompleted` intercepts `LaunchGuardian` at the top and calls `LaunchGuardianCombat`; new `LaunchGuardianCombat` + `BuildGuardianEncounter` (themed archetypes per fragment via `UnitRegistry.TryResolveId`, `EncounterTier.Boss`, ×1.6 difficulty) + `GuardianDifficultyMult` const; the combat-win return handler sets `<key>_trial_passed` on the ledger and pushes a toast (+ quest notify) when a guardian was felled. Fallback: if combat can't be staged, grants the pass directly so the arc never dead-ends.
- **`generic_encounters.json` / `fragment_arcs.json`** — all six trials' *force* choice now `launchGuardian: <key>` (dropped the old `setMetaFlags`/`hpDelta`); school choices unchanged.

Guardian comps (archetypes → `generic_*` units, ×1.6): primal Brute+Wizard×2 · axiom Wizard×2+Defender · moment Ranger×2+Wizard · binding Wizard×2+Soldier · schema Defender+Brute+Soldier · deathless Brute+Wizard+Defender.

## Verify
Static (no .NET SDK): ExpeditionManager 481/481; router/choice fields added; archetypes confirmed in `UnitRegistry` legacy map (Soldier/Brute/Defender/Ranger/Wizard → generic_*); `EncounterTier.Boss` already has `bossContext` handling in combat; trial JSON traced (school → bypass, force → launchGuardian). Confidence: high on the wiring (reuses `CommitCombat`); the one unverifiable is the live combat round-trip returning and firing the win-hook — but it's the identical path POI combats use, plus one tag. In play: reach a fragment trial as a NON-matching school (or debug **N** to `<frag>_trial`), pick "Face the guardian" → a Boss fight; win → `trial_passed`, toast, quest advances; then recover the fragment.

## NOT done / caveats
- **Dedicated sub-region NOT built** (reduced-fog/steps small map) — the risky expedition-surgery half; the fight happens on the current expedition tile. Real follow-up if wanted.
- Guardians are **scaled generic archetypes**, not bespoke boss units (a `<frag>_guardian` unit like `debug_bulwark_guardian` per fragment would be richer). ×1.6 is an untuned guess.
- Losing the guardian fight uses the standard combat-loss path (downs the party for the rest of the expedition, per K2); the arc can be retried on a later run. No bespoke "fragment attempt failed" flavor.
- The fight launches from `OnNarrativeCompleted` at the party's current tile — the narrative POI was already consumed, so the win-handler's POI-consume/staging calls are harmless no-ops there.

## Parked
Dedicated fragment sub-regions (fog/steps) · bespoke guardian boss units + tuning · legendary-card reward on recover · Convergence event · companion arcs · discovery-loop polish (blight creep, reputation tooltip, beacon pulse, spell-drop guard, Companion PoiKind worldgen) · unify RefreshLoreSection onto QuestLogView.
