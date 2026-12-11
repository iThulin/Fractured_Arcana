# Session log — 2026-07-18 — Exploration: Tranche 1 gate-wiring + first vertical chain

Bound to **mac-lan**, folder `/Users/ianthulin/Development/Fractured_Arcana` connected. Model claude-opus-4-8. Working tree at HEAD `7448a74` ("[feat] Added self testing for the combat damage overlay"). **All edits below are UNCOMMITTED — user to compile in Godot, verify, and commit.**

## Scope
Chosen slice: **Tranche 1 (encounter gate-wiring) + the first complete vertical chain** — build-order steps 1–2 from `discovery_loop_spec_v1`. Made encounter outcomes *causal*: a choice now sets a timeline flag that a later encounter reads to change its available options. This is the "the map remembers" unlock; nothing in the discovery loop matters without it.

## Ground-truth correction to the specs
`encounter_outcome_expansion_spec_v1` and the RAG both referenced `OverworldRunManager.OnNarrativeCompleted`. **That class no longer exists** — it was refactored into `ExpeditionManager`. The synced GitHub knowledge base is stale (pre-refactor paths, e.g. `Scripts/Systems/Overworld/NarrativeEncounterPanel.cs` is now under `.../Expedition/`). The live tree is authoritative; the spec's *intent* was correct, only the class name drifted. Verified apply site: `ExpeditionManager.OnNarrativeCompleted(encounter, choice, terrain)` at line ~1309.

Also corrected: save state is now the three-tier `GuildSaveData` (`Ledger` permanent + `Cycle` per-cycle). `CompletedEvents` shims to `Cycle.CompletedEvents`; school is `Cycle.SelectedSchool`; grimoire is `Cycle.Grimoire`; in-run gold is `ExpeditionManager.GoldEarned` (not `Cycle.Gold`).

## The core bug fixed
`SetFlags` were being dumped into `Cycle.CompletedEvents` — the *same* list `NarrativeEncounterLoader.PickRandom` scans to drop completed encounters. A flag string colliding with an encounter id would silently filter that encounter out of the pool. Flags now live in a dedicated namespaced set. And the read side (`RequiredFlag`/`RequiredSchool`/`RequiredGold`) was **never enforced** — now it is.

## Files changed (6)
1. **`Scripts/Data/SaveState/CycleState.cs`** — added `HashSet<string> WorldFlags` (timeline-scoped, beside `CompletedEvents`) + `HasFlag(string)` / `SetFlag(string)` helpers. Serializes as `worldFlags` via the existing `IncludeFields` options; old saves backfill to empty, no migration.
2. **`Scripts/Data/SaveState/GuildSaveData.cs`** — `[JsonIgnore]` `WorldFlags` shim + delegating `HasFlag`/`SetFlag`, mirroring the `CompletedEvents` shim.
3. **`Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs`** — (a) `SetFlags` write now routes to `ActiveSave.SetFlag(flag)` + `MarkDirty()` on change, off the `CompletedEvents` list; (b) `ShowEncounter(...)` call now passes gating context: `hasFlag` (method group → `Func<string,bool>`), `Cycle.SelectedSchool`, and `GoldEarned`; (c) **debug chain rig** — see below.
4. **`Scripts/Systems/Overworld/Expedition/NarrativeEncounterPanel.cs`** — `ShowEncounter` gained three optional params (back-compatible). Choice loop now: hides `RequiredFlag` options until the flag is set, hides `RequiredSchool` mismatches, and shows `RequiredGold` options **disabled with a "(needs N gold)" label** when unaffordable. Soft-lock guard: if zero *pressable* options remain, a synthetic "Move on." button is injected (static `_fallbackChoice`).
5. **`Data/Encounters/generic_encounters.json`** — the chain (generic pool = always loaded, so reachable in every region):
   - `lost_traveler` (existing) → now a **setter**: taking the letter sets `carrying_sealed_letter` (+ `helped_traveler` on the kind option).
   - `sealed_letter_delivery` (**new**) → the payoff. Exercises **all three gate types at once**: "Deliver the sealed letter" (`requiredFlag: carrying_sealed_letter` → +70 gold, `spellReward: attuned_recall`, sets `letter_delivered`); "Read the sigils" (`requiredSchool: Arcanist`); "Buy a blessing" (`requiredGold: 40`); "Leave an offering" (ungated escape).
   - `grateful_courier` (**new**) → second-order world memory, reads `letter_delivered` / `helped_traveler`.

## Debug chain rig (added because POIs are too scarce to reach on foot)
Playtest blocker: patrols + POI scarcity make it impractical to walk to Narrative POIs to test the chain. Added a keyboard rig in `ExpeditionManager._UnhandledInput` (already the debug-key dispatcher, gated behind `PlayerSession.DebugMode`), matching the existing F/E/R/C/G pattern and inserted **above** the `DebugGrantStagingArmed` early-return:
- **`N`** → `DebugSummonNextChainEncounter()`: summons the next chain encounter directly (cycles `lost_traveler` → `sealed_letter_delivery` → `grateful_courier`), ignoring terrain/completed filters, but showing it with the **real** gating context and resolving through the **real** `OnNarrativeCompleted` so flags actually set and gates react live. No map/POI/patrol needed.
- **`Shift+N`** → `DebugResetNarrativeChain()`: clears `carrying_sealed_letter` / `helped_traveler` / `letter_delivered` from `WorldFlags` and removes the three ids from `CompletedEvents`, so the ungated "before" state can be re-tested.

Enable via the **Campus screen → Debug checkbox** (`CampusScreen.cs:307`, `PlayerSession.DebugMode`). The same panel has **No Fog in Expedition** and **Unlimited Steps** if you'd rather roam the map freely instead.

## How to verify in ~30 seconds
1. Campus screen → tick **Debug**. Launch an expedition.
2. Press **N** → Lost Traveler appears → "Take the letter and the time to help them." (sets `carrying_sealed_letter` + `helped_traveler`).
3. Press **N** → The Addressee appears → confirm **"Deliver the sealed letter"** is present. Pick it (+70 gold, learns `attuned_recall`, sets `letter_delivered`).
4. Press **N** → A Familiar Face → confirm the `letter_delivered` line ("Ask what the letter contained") is present.
5. Press **Shift+N** (reset), then **N** twice → at The Addressee, confirm **"Deliver the sealed letter" is now ABSENT**. That absence vs. presence *is* the exit criterion: an earlier choice changed a later encounter's options.
6. Gate spot-checks: non-Arcanist school → "Read the sigils" hidden; <40 gold → "Buy a blessing" shows disabled "(needs 40 gold)".

## Exit criterion — MET by construction; confirm via step 5 above.

## NOT done / caveats
- **No compile run.** mac-lan has no .NET SDK, and a Godot C# project needs the Godot toolchain to build (GodotSharp bindings) — can't build in the cloud container either. Verification was static: exact-anchor patching with assertions, `using`-directive check, brace-balance check (all files balanced), JSON round-trip validation. **User must build in Godot to confirm.** Confidence it compiles: high (fully-qualified `System.Func`/`System.StringComparison`; `HashSet`/`JsonIgnore` usings present; only additive changes).
- Flags are **cycle-scoped** (die with the timeline). True cross-loop arcs (fragments/Convergence) should target `EternalLedger.MetaNarrativeFlags` — deliberately out of scope here.

## Next (unchanged build order)
Tranche 2 reward verbs (`ItemReward`, `CompanionUnlock` + `Companion` `PoiKind`, `ReputationDelta`, `LoreId`) → signal telegraph on POIs → secondary-landmark fog reveal → systemic content assembler → living-map minimum.
