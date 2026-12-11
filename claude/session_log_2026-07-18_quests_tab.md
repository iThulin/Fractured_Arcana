# Session log — 2026-07-18 — Quests tab (quest log + lore codex)

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8. Follows the discovery-loop batch. **UNCOMMITTED.**

## Scope
User asked for a Quests tab to drive the story, hold the small lore threads, and facilitate the expansion principles. Chosen (via question): **both** a mechanical quest log AND a lore codex in one tab, seeding **both** the Convergence fragment spine AND the existing chains. This is the connective tissue over everything built today (WorldFlags chains, LoreId, reach ratchet) and the endgame spine from `convergence.docx`.

## Architecture decision — quests as a live projection
Quests are **not** a new persisted state machine. A quest's status is **computed on demand** from state the game already saves (WorldFlags, MetaNarrativeFlags, CompletedEvents, UnlockedLoreEntries, and counters derived from staging points / lore count / recruited companions / fragment metaflags). No quest-state to persist or keep in sync — the only new persisted field is a permanent **completion stamp** for cross-cycle arcs. This is the robust, low-surface design.

## Built
- **`Scripts/Data/FeatureBuilders/QuestData.cs`** (new) — `QuestObjective` (Text + one condition: `Flag` / `Lore` / `Counter`+`CounterTarget`) and `QuestDefinition` (Id/Title/Summary/Category/`Permanent`, visibility gate `RequiredLore`/`RequiredFlag`/`RequiredQuest`, Objectives, one-time `RewardLore`/`RewardFlag`).
- **`Scripts/Data/FeatureBuilders/QuestLoader.cs`** (new) — loads `Data/Quests/*.json` (mirrors ItemDatabase/NarrativeEncounterLoader; camelCase + IncludeFields).
- **`Scripts/Data/FeatureBuilders/QuestTracker.cs`** (new) — `StatusOf` (Locked/Active/Complete), `ObjectiveDone`, `CounterProgress`, and `SyncCompletions`. Flag check spans WorldFlags∪MetaNarrativeFlags∪CompletedEvents; counters: `outposts_secured` (StagingPoints Source=="Secured"), `fragments_collected` (MetaNarrativeFlags `fragment_*_collected`), `lore_count`, `companions_recruited`. **Permanent** quests get a durable stamp in `Ledger.CompletedQuestIds` (+ fire RewardLore/RewardFlag once); **cycle** quests derive completion live and reset with the timeline.
- **`EternalLedger.cs`** + **`GuildSaveData.cs`** — `List<string> CompletedQuestIds` (permanent) + shim.
- **`Data/Quests/quests.json`** (new) — 5 seed quests (below).
- **`CampusScreen.cs`** — new **"Quests"** tab (index 7): quest log grouped Story → Expansion → Fragments, each quest a card with a status glyph (✓ complete / ◆ active), summary, and per-objective checklist (✓/○, counters show have/need); locked/rumoured quests render as "❖ a fragment rumour you have not yet uncovered." The **Lore Codex** ("Hall of Lore") was **moved here from the Records tab** (consolidated per request) — `RefreshLoreSection`/`PrettifyLoreId` reused, the Records build+call removed. `SyncCompletions` runs on tab refresh.

## Seed quests
- **A Debt in Transit** (Story, cycle) — take the sealed letter → deliver it. Tracks the Tranche-1 letter chain (`carrying_sealed_letter` → `letter_delivered`).
- **Extend the Guild's Reach** (Expansion, cycle) — secure 1, then 3 staging points. Ties to the reach ratchet.
- **Chronicle the Unknown** (Expansion, cycle) — uncover 3 lore entries.
- **Restore the Sixfold Seal** (Fragments, **permanent**) — the endgame umbrella: recover the six Seal Fragments (0/6), counting `fragment_*_collected` metaflags. Visible from run 1 — the spine casting its shadow backward.
- **The Primal Shard** (Fragments, **permanent**, **locked**) — `RequiredLore: sunken_concord_fate` (the lore from the `vault_inscription` exploration encounter). Discovering that lore in the wild **unlocks the rumour**, which then reads 1/3 (arc stages `primal_location_known` / `fragment_primal_collected` await future content). Exploration → lore → a fragment quest reveals itself: the loop closing on the endgame.

## Verify
Campus → **Quests** tab. See the three groups; the Primal Shard shows as an undiscovered rumour. Run the letter chain (debug **N**) → "A Debt in Transit" ticks to ✓. Grab lore (debug **N** to `vault_inscription`) → "Chronicle the Unknown" progresses AND the Primal Shard rumour unlocks (now 1/3). Secure an outpost → "Extend the Guild's Reach" progresses. Discovered lore lists at the bottom under Hall of Lore.

## NOT done / caveats
- **No compile run** (no .NET SDK on mac-lan). Static verification: QuestData/Loader/Tracker code-brace balanced (2/2, 7/7, 14/14); the added CampusScreen quest block balanced in isolation (17/17), and the committed HEAD file shows the same +1 stripper artifact (pre-existing nested-quote interpolation elsewhere), so my additions are balanced (delta +10/+10). Types verified: `Cycle.World`/`Companions`, `StagingPoint.Source`, `Companion.IsRecruited`, ledger field + shim. Confidence: high (loaders mirror existing patterns; tab mirrors the Records tab; tracker is pure reads).
- **Fragment ARC mechanics not built** — the six-fragment multi-run recovery (convergence.docx Phase 4/5) is framework only. Fragments complete when a `fragment_<school>_collected` metaflag is set; nothing sets those yet. The umbrella + one rumour prove the spine; the arcs are future content.
- `SyncCompletions` runs on **tab open**, not on run-return — permanent rewards fire when the player views Quests. Fine for now; a run-return hook is a small follow-up.
- No quest **notifications** (toast when a quest advances/completes) and no in-expedition quest peek — the tab is the surface. Follow-ups.
- Expansion quests are **cycle-scoped** (staging/reach reset per timeline, by the game's design). A permanent cross-cycle expansion arc (counting ledger accumulation) could be added later.

## Next / parked
Author fragment arcs (set `fragment_*_collected` via the fragment sub-regions) · quest completion toasts · run-return SyncCompletions · more seed quests (companion arcs, per-region threads) · the discovery-loop polish still parked (blight creep, reputation tooltip, beacon pulse, spell-drop guard, Companion PoiKind worldgen).
