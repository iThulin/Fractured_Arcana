# Session log — 2026-07-18 — Fragment arc: the Primal Shard (Elementalist)

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8. Follows the Quests tab build. **UNCOMMITTED.**

## Scope
Author the first **real** fragment arc so the Quests-tab spine actually pays off (Primal Shard quest completes → Sixfold Seal 1/6). Built as a **staged, gated, persistent narrative chain** using existing systems — NOT the dedicated 10×10 sub-region + guardian-combat build from convergence.docx (Phase 4/5). This is a genuine multi-stage arc that completes and feeds the endgame; the bespoke fragment sub-regions remain future work.

## Key architectural addition — permanent story flags
Fragment milestones must survive a cycle reset (arc progress is persistent per convergence.docx) and the Sixfold Seal counts **permanent** `fragment_*_collected` flags. But encounter `SetFlags` wrote only to timeline-scoped `WorldFlags`. So:
- **`EncounterChoice.SetMetaFlags`** (new) → written to `EternalLedger.MetaNarrativeFlags` (permanent). Applied in `OnNarrativeCompleted` beside the existing SetFlags block.
- **`GuildSaveData.HasFlag` broadened** to check `MetaNarrativeFlags` as well as `WorldFlags` — so choice gating (`RequiredFlag`) sees permanent milestones transparently. (QuestTracker.FlagSet already spanned both.)

This gives a clean, general "permanent flag" verb for any long arc, not just this one.

## The arc (4 stages, each a gated narrative encounter)
1. **Discovery** — `vault_inscription` (existing exploration encounter): "Copy the inscription" now also sets meta `primal_rumor` (+ the lore `sunken_concord_fate` that unlocks the quest).
2. **`primal_seek` — "The Storm on the Horizon"** (terrain: Volcanic/Coast/ArcaneGround): "Chart a course into the tempest" (needs `primal_rumor`) → sets `primal_location_known`.
3. **`primal_trial` — "The Warden of Elements"** (Volcanic/ArcaneGround; needs `primal_location_known`): **alignment bonus** — Elementalist gets "Speak to the storm in its own tongue" (bloodless, teaches `ember_ward`); everyone else "Endure the warden's trial by force" (−20 HP). Both → `primal_trial_passed`.
4. **`primal_recover` — "The Heart of the Storm"** (needs `primal_trial_passed`): "Take the Primal Shard" → `fragment_primal_collected` + lore `the_primal_shard_recovered` + 50 gold + `fulminant_charge`.

`q_primal_shard` now has 4 objectives mirroring these milestones; completing them stamps the quest permanently and the umbrella `q_sixfold_seal` reads **1/6**.

## Files changed (5)
- **`NarrativeEncounterData.cs`** — `SetMetaFlags` field on `EncounterChoice`.
- **`GuildSaveData.cs`** — `HasFlag` also checks `MetaNarrativeFlags`.
- **`ExpeditionManager.cs`** — apply `SetMetaFlags` → ledger; added the 3 arc ids to the debug `_debugChainIds`; `DebugResetNarrativeChain` now also clears the 4 primal meta-flags, the recovered-lore, and the `q_primal_shard` completion stamp.
- **`Data/Encounters/generic_encounters.json`** — `vault_inscription` gains `setMetaFlags`; +3 arc encounters (pool now 14). Terrain-tagged to storm-lands (Volcanic/Coast/ArcaneGround) so the hunt has geographic direction.
- **`Data/Quests/quests.json`** — `q_primal_shard` expanded to the 4-stage objective list.

## Verify (debug **N**, then Quests tab)
Press **N** to cycle: `vault_inscription` (copy inscription) → Primal Shard rumour unlocks in Quests (obj1 ✓). `primal_seek` (chart course) → obj2 ✓. `primal_trial` (as Elementalist: speak; else endure) → obj3 ✓. `primal_recover` (take Shard) → obj4 ✓ → **q_primal_shard complete**, **Sixfold Seal 1/6**, +50 gold, learns Fulminant Charge, lore added. **Shift+N** resets the whole arc (meta-flags + stamp) to re-run. In normal play the arc surfaces at Narrative POIs in volcanic/coastal terrain, gated so each stage waits on the prior.

## NOT done / caveats
- **No compile run** (no .NET SDK on mac-lan). Static verification: ExpeditionManager braces 460/460; `SetMetaFlags`/broadened `HasFlag`/apply block confirmed; arc chain traced (each stage's `requiredFlag` matches the prior stage's `setMetaFlags`); JSON valid (encounters 14, quest 4-stage). Confidence: high (additive; reuses the gating + reward-verb paths already shipped).
- **Not the full convergence.docx arc**: no dedicated storm sub-region, no reduced-vision fog rules, no guardian *combat* boss (the Warden is a narrative trial, not a battle). This is the tractable narrative-chain version that actually completes and feeds the spine; the bespoke sub-region/boss is the larger follow-up.
- Arc stages are **individual Narrative-POI encounters** competing in the pool (terrain-gated to storm-lands), not a forced sequence — you may not meet them in order in one run, but the gating guarantees you can only *advance* in order, and progress is permanent across runs/cycles. That IS the "multi-run arc" feel, lightweight.
- The alignment reward is a **spell** (`ember_ward`), not the "unique legendary card" convergence.docx specifies — card rewards from encounters aren't wired. Follow-up.
- Only the **Primal** fragment is authored; the other five are still rumours-to-be. The pattern is now copy-paste: lore→rumour meta-flag, seek→locate, trial→pass, recover→`fragment_<school>_collected`, plus a `q_<school>` quest.

## Next / parked
Author the other five fragment arcs on this pattern · dedicated fragment sub-regions + guardian combat (Phase 4/5) · legendary-card encounter reward · quest-advance toasts · run-return SyncCompletions · discovery-loop polish (blight creep, reputation tooltip, beacon pulse, spell-drop guard, Companion PoiKind worldgen).
