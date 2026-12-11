# Session Log — 2026-07-09 · Phase B close-out + Phase C (K-track)

*Working copy: D:\Development\Fractured Arcana on desktop-2e3anmt. GitHub is BLOCKED from cloud sessions (network policy 403) and the project's synced-repo KB lags the disk badly — work via the device folder connection; live files override everything here.*

## Shipped and verified this session (all in-engine, user-confirmed)

**Reaction-window rework (V3 checklist-4 defect closed):** gate scans ALL arcane units' hands with per-unit mana (`FindReactionResponder`/`UnitCanPlay` pins `ActiveCasterUnit`; Fate free-reaction mirrored); window auto-selects the responder; click-to-switch responders mid-window (enemy-phase selection-only); End Turn blocked while a window is open. Pooled response strip logged as V3 tranche-2. Misdirection successfully redirected a Deathburst → Reaction-vs-trigger semantics confirmed working.

**Caster-resolution fix:** `EffectBase.FindCasterUnit` preferred `s.PlayerUnit` — companion casts centered on the main character. Now prefers `ActiveCasterUnit`; `StackItem.CasterUnit` captured at cast and pinned in `Resolver.ResolveTop` (covers stack-deferred Reaction responses).

**Skip-deploy defect chain (root cause found):** `MovementZoneRenderer.Clear()` NRE'd pre-tree on round-1 `StartPlayerTurn` inside deferred `InitializeUnitDecks` — aborted the whole handoff in every prior version (unselected first turn, empty enemy panel, blank banner, `Unit: none` attunement). Fixed: resources field-initialized, label null-guarded. CombatUI got pending-replay for roster + phase/hint (BuildUI replays early calls); handoff has permanent try/catch tripwires printing to Output.

**K1 (done):** §4a pool formula `20 + Σ⌊BaseHP/2⌋ + Devoted +2/Sworn +4`, launch readout, LoyaltyTier helper on Companion. OPEN RULING: Devoted/Sworn thresholds assumed 75/90 (docs never pin them) — consts on Companion.

**K2 (done):** §5b injury/death rolls (tier 0/15/30, boss 40, Sworn −10) on lost combats + pool-zero wipes; `InjuredLunationsRemaining` serialized + round-trip asserted vs SaveManager.JsonOptions; three-demand exclusion (GetActiveParty, pool, envoy picker); infirmary recovery on lunation tick (StrategicView, R24 interim); injury visibility (campus roster `[INFIRMARY]` badge + deploy-dialog party manifest + casualty text on failure/extraction banners). RULED: defeat ends the expedition (dead party ≠ respawn; GodModeHP debug escape). CheckCombatEnd re-entry guard (was emitting 4×/loss).

**K2.5 (RULED + done — amends §4a/§5b):** expedition HP persistence — unit HP carries between fights within an expedition (unit HP = the fights, pool = the journey/traversal only). `Companion.ExpeditionHP` (−1 fresh, 0 stabilized). Downed-in-won-fight = stabilized, out for the expedition, 1–2 lunations home. Extraction gate: <25% BaseHP → 1 lunation. No death risk outside losing fights. §4a single-currency counterposition recorded and overruled (won fights previously fed attrition nothing).

## Open items / next
- **Q2 next (Phase C):** item passives → U3 trigger bus (retires ItemPassiveTag dispatch). Handler-map seam in CombatManager.Triggers.cs is ready.
- Rulings owed: Devoted/Sworn thresholds; "sacrifice" (downed-in-won-fight) as K4 loyalty-layer mechanic; companion_item_systems v2.2 pass to absorb K2.5; combat_ui v2.2 pass (§7a supersession, from before).
- Standing: ultrawide window-position debug; reaction content gap (4 schools at 0); Bram Thistlewade + Elara missing card refs (elementalist_chain_lightning, elementalist_frost_shard); stray res:// empty-path load; CanopyMeshes unassigned warning; concede/flee-combat design thought (losing slowly with no agency).
- Large uncommitted git surface on the working copy (~15 files + 3 new docs across U3-fix/K1/K2/K2.5) — user was advised to commit.

Verification docs on disk: u2/u3/v1/v2/v3/k1/k2_verification.md — v3 has the reaction-window + skip-deploy history; k2 has the K2.5 ruling text.
