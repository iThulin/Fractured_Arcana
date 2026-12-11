# Session log — 2026-07-18 — Exploration: Tranche 2 reward verbs (item / companion / reputation / lore)

Bound to **mac-lan**, folder `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8. Continues the same working tree as the Tranche 1 log (`session_log_2026-07-18_exploration_tranche1_vertical_chain.md`). **All edits UNCOMMITTED — user compiles in Godot + commits.** User confirmed Tranche 1 builds and the N-key rig works before this tranche began.

## Scope
Tranche 2 from `encounter_outcome_expansion_spec_v1`: give encounter choices reward verbs that create *attachment* — grant an item, recruit a companion, shift faction reputation, record lore. Each routes into a **real, already-built** system (verified from source), not a parallel stub.

## System mapping (verified from live source)
| Verb | Store (persisted) | Grant call | Visible in |
|---|---|---|---|
| `ItemReward` | `Cycle.Armory.OwnedItems` (`ArmoryData`) | `save.Armory.AddItem(ItemDatabase.Get(id))` | Armory tab (equippable) |
| `CompanionUnlock` | `Cycle.Companions` (timeline-scoped) | new `CompanionRoster.GrantFromEncounter(id)` → sets `IsAvailable`+`IsRecruited`, free | Companions tab |
| `ReputationFactionId`+`ReputationAmount` | `Cycle.FactionReputation` (`Dictionary<string,int>`) | `rep[id] = cur + delta` | toast only (see caveat) |
| `LoreId` | `Ledger.UnlockedLoreEntries` (permanent) | `UnlockedLoreEntries.Add(id)` | **new** Records → Discovered Lore |

Two faction concepts exist and must not be conflated: **archmage dispositions** (`CampaignState.Dispositions`, an enum: Unknown/Neutral/Allied/Coerced/Overthrown/Corrupted — big campaign resolutions) vs **`FactionReputation`** (numeric, timeline-scoped, keyed by faction id). A numeric `ReputationDelta` correctly targets `FactionReputation`, NOT dispositions. Real faction ids: `aegis_concordat`, `cinderbound_pact`, `free_charter`, `lantern_order`, `the_untamed`.

## The "dead reward" audit (why one extra UI change was needed)
Items → Armory tab (visible/equippable ✓). Companions → Companions tab (✓). But **`UnlockedLoreEntries` was defined and shimmed yet displayed nowhere** — a LoreId reward would have been invisible, exactly the vending-machine antipattern this tranche exists to kill. Added a **"Discovered Lore"** section to the existing Records tab (`CampusScreen`), refreshed independently of the deal-ledger early-return. `FactionReputation` is also not yet surfaced on any screen — left as a toast for now because the strategic **reach overlay** that visualizes reputation is a later build-order item (`discovery_loop_spec` Layer B); the persistent store changes correctly regardless.

## Files changed (7)
1. **`NarrativeEncounterData.cs`** — 5 new `EncounterChoice` fields: `ItemReward`, `CompanionUnlock`, `ReputationFactionId`, `ReputationAmount`, `LoreId` (all default-empty/0; loader auto-parses via `IncludeFields`, no loader change).
2. **`PoiKind.cs`** — appended `Companion` **last** (preserves existing int-serialized kind values). Both `PoiKind` switch expressions (`WorldWindowBuilder.MapPoiKind`, `StrategicView.PoiColor`) have `_ =>` defaults, so the new value is safe — no warning, no runtime throw. Worldgen placement + window routing for a dedicated companion POI is a deliberate follow-up; recruitment already works this tranche via the `CompanionUnlock` encounter reward.
3. **`CompanionRoster.cs`** — new `GrantFromEncounter(id)`: makes a companion `IsAvailable`+`IsRecruited` free of the gold cost (they were *found*, not bought), `MarkDirty`, returns the name; no-op if unknown/dead/already-recruited.
4. **`ExpeditionManager.cs`** — `OnNarrativeCompleted` now applies all four verbs after the spell-reward block and folds a human-readable payoff ("You gain the Iron Sword, are joined by Bram Thistlewade, …") into the resolve toast. Also **extended the debug rig**: `_debugChainIds` now cycles the 3 letter-chain encounters + the 4 reward proofs (7 total); `DebugResetNarrativeChain` (Shift+N) also un-recruits the demo companion and clears the demo reputation/lore so the verbs re-fire cleanly.
5. **`NarrativeEncounterPanel.cs`** — outcome summary now shows reward tokens ("a relic for the armory", "a companion joins", "±N reputation", "lore uncovered").
6. **`CampusScreen.cs`** — Records tab "Discovered Lore" section: `_loreContainer` field, build block, `RefreshLoreSection()` (called at the top of `RefreshRecordsTab`, before its deal early-return) + `PrettifyLoreId` (snake_case → Title Case).
7. **`Data/Encounters/generic_encounters.json`** — 4 reward-proof encounters (each with an ungated escape): `armory_cache` (→ `iron_sword`), `wilds_companion` (→ recruits `bram_thistlewade` — the marquee "companions can be found" fix), `free_charter_envoy` (→ +15 `free_charter`), `vault_inscription` (→ lore `sunken_concord_fate`). Pool now 10 encounters.

## Exit criterion — MET by construction
"A run can recruit a companion, gain an item, and shift a faction's disposition purely through exploration choices." All three now happen from encounter choices, persisting into the real armory / roster / reputation stores.

## How to verify (Debug on, in an expedition)
Press **N** to cycle through all 7 encounters (letter chain first, then the 4 proofs), then check:
- `armory_cache` → take the blade → **Campus → Armory** lists an Iron Sword, equippable.
- `wilds_companion` → welcome them → **Campus → Companions** shows Bram Thistlewade recruited.
- `free_charter_envoy` → pledge → resolve toast reads "…gain +15 standing with free charter" (store updated; no screen surfaces reputation yet — expected).
- `vault_inscription` → copy the inscription → **Campus → Records → Discovered Lore** shows "Sunken Concord Fate".
- **Shift+N** resets the demos (un-recruits Bram, clears the rep/lore) so you can re-run.

## NOT done / caveats
- **No compile run** (same as Tranche 1: no .NET SDK on mac-lan, Godot toolchain needed). Verified statically: exact-anchor patching w/ assertions, brace-balance on all 6 touched .cs (all balanced), companion-field existence check, switch-default check, JSON round-trip. Confidence: high (additive; grant calls match existing `Armory.AddItem` usage already in CampusScreen).
- `FactionReputation` has no on-screen readout yet — surfaced only in the toast. The strategic reach overlay (next-ish build-order item) is where it becomes visible.
- Companions are **timeline-scoped** (`Cycle.Companions`) by existing design — a companion found via exploration serves this cycle, consistent with how the deck/grimoire work.
- Dedicated `Companion` **POI** (auto-runs a recruit encounter on entry, placed by worldgen) is not built — only the enum value + the encounter-reward recruitment path.

## Next (build order)
Signal telegraph on POIs → secondary-landmark fog reveal → strategic reach overlay (makes reputation/outposts visible — also retires the ReputationDelta "toast-only" caveat) → systemic content assembler → living-map minimum. Optional: wire the `Companion` PoiKind through worldgen + window builder so companions are found as map POIs, not only via generic narrative draws.
