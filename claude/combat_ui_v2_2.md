# Combat UI — v2.2 (+ build-status audit)

*Fractured Arcana · combat HUD redesign · consumes archmage_unique_units v1.2 §11 and combat_environments v1.1 §8*

> Markdown mirror of `combat_ui_v2_2.docx` (binary docx cannot be stored via project_write) **plus** the 2026-07-13 code audit. This is the project-visible source of truth for combat_ui status.

## ⚠ Doc-vs-code drift (read first)
The combat_ui V-phase tables in v2.1/v2.2 describe as "future" work that is **already committed**. An audit against HEAD `39e335f` on 2026-07-13 found **V1, most of V2, and the core of V3 already built**. Do not treat the §14 phase list as a backlog. Use the audit table below.

**Update 2026-07-17:** every actionable audit item is resolved. 1–2 in `adcc89c`; 3–4 + fixes in user commit **`b25ab90`**; 5, 6 (use-counts), 8 (damage preview + full-resolver sim + self-check), and 7 (player-construct aura extents) in the Windows working tree pending compile/commit. Item 6's EveryN/mimic/spent-dim and item 7's ENEMY-side aura extents **re-gated on U4–U6 rosters** (no engine substrate).

## Build-status audit — HEAD 39e335f (audited 2026-07-13; updated 2026-07-17)

| Feature (spec §) | Status | Evidence |
|---|---|---|
| **V1** resolution ruling / layout / channel-badge (§4–5) | BUILT | stretch=canvas_items; `BuildTopBanner/BottomLeft/BottomRight/LeftPanel` (`d1f8f40`) |
| **V2** roster v2 + nameplate + faction tint + active marker (§6) | BUILT | `RefreshEnemyRoster`, `FactionColorHex`, `▶`, `UIContent.RoleMarker` |
| **V2** inspect §7b | BUILT | `_inspectBlock`, `RefreshInspectBlock`, `UIContent.DescribeBehavior` |
| **V2** threat-range overlay (§7a) | BUILT — AP-aware (`adcc89c`) | `ShowEnemyThreatZone` + tiered `MovementZoneRenderer`, `GetReachableTilesWithBudget` |
| **V2** deployment intel rows (§11) | BUILT | `BuildEnemyIntelRows` |
| **V2** valence tags (kingdom/blight chip) | BUILT 2026-07-17 (pending playtest) | `ResolveValence`: FactionId + `Campaign.GetDisposition` → kingdom chip vs blight chip (■ `ValenceBlight` #1A3A5C); inspect line valence-aware |
| **V3** stack strip core (§7c) | BUILT | `EnsureStackPanel`/`ShowStackStrip`/`BuildStackSnapshot`; auto-pass |
| **V3** stack "stops" toggles + Respond affordance | BUILT, committed `b25ab90` | Panel CheckBoxes + `_stopsBar` (`SyncStopToggles`) → `PlayerSession.StopOn*`; `OnPriorityRespondPressed` |
| **V3** ability-state widgets (§8) | substrate-complete; **remainder GATED on U4–U6** | BUILT: charge dot; use-count state (roster "✦2", inspect "Fired ×N" via `Unit.AbilityUseCounts`). GATED: EveryN pips / mimic glyph / spent-dim (no engine substrate) |
| **V3** aura hover extents (§8) | **player-side BUILT 2026-07-17; enemy-side GATED (U4–U6)** | `CombatManager.ShowConstructAura/ClearConstructAura` — selecting a player construct rings its aura radius (`AuraArmorRange`/`AuraDamageRange`; Foundry board-wide) via `SetRangeHighlight(border)`. Wired into `SelectUnit`/`ClearMoveTiles`; cleared during card-drag targeting. Enemy auras don't exist yet → gated with the rosters |
| **V3** log grammar (§9) | BUILT, committed `b25ab90` | `FormatLogLine` + ability/item-proc/cast-fail/reaction lines |
| **V3** damage preview (real-resolver sim, R22) | BUILT 2026-07-17 (pending playtest) | Full-resolver `CombatSim` no-mutation mode (runs real effect `Resolve`, never a parallel formula); flashing HP-bar segment per victim (chain/AoE via `RetargetEffect`); attunement via `PreviewBonusDamageAfterCast`; `DebugPreviewSelfCheck` assert. Detail in session log |
| **V4** context strip (§5/§7) | **UNBUILT — GATED** on E1 | 0 refs |
| **V5** boss frame + phase pips (§10) | **UNBUILT — GATED** on U6 | 0 refs |
| **v2.2** speed vocab / stack clientele / withered HP / tag chips / reaction-window read | BUILT | `PlaySpeed`; `StrikeTile`; `SetHpBarWithered`; roster tag chips; `CardReactionLocked` + ghost-card fix (all `b25ab90` except withered `adcc89c`) |
| **v2.2** reserve / Time-Bank HUD readout | **UNBUILT** | HUD "reserve" refs are hand geometry, not mana reservation |

### Original unbuilt-list — final disposition (2026-07-17)
1. ~~Withered/expedition-HP render~~ DONE (`adcc89c`).
2. ~~Threat-overlay AP-aware~~ DONE (`adcc89c`).
3. ~~Tag chips; reaction log grammar~~ DONE (`b25ab90`).
4. ~~Stack stops + Respond~~ DONE (`b25ab90`).
5. ~~Valence tags~~ DONE (working tree).
6. ~~Ability-state widgets~~ substrate-complete (use-counts DONE; EveryN/mimic/spent-dim GATED → U4–U6).
7. ~~Aura hover extents~~ **player-construct side DONE (working tree)**; enemy-side GATED → U4–U6.
8. ~~Damage preview~~ DONE (working tree; full-resolver sim + self-check).
**Every ungated combat-UI item is now built.** Remaining is gated on systems that don't exist yet (U4–U6 rosters → EveryN/mimic/spent-dim widgets + enemy aura extents + boss frame; E1 → context strip) or optional polish: reserve/Time-Bank readout (needs mana-reservation surfacing), color-blind pass (threat ramp + tag chips + valence chips + aura ring share hues with targeting/faction colors).

---

## v2.2 design content (unchanged from the delivered docx)

**v2.2 — combat-substrate reconciliation, 2026-07-13.** Rebinds the HUD spec to the live substrate built across 07-09/07-10/07-12; verified at HEAD `39e335f`. Speed vocab → {Studied, Reflex}; priority/stack live (`Resolver.ResolveTop`, `StrikeTile`); stack clientele = triggers + strikes + item procs; log grammar += item-proc/cast-fail/reaction; threat math = AP model; HP bar = withered + ExpeditionHP; pack/charge/bulwark telegraph; reserve/Time-Bank read. Full prose in the delivered `combat_ui_v2_2.docx`; this audit table supersedes its §14 on status.

## Status
**Every ungated combat-UI item is built as of 2026-07-17** (1–2 `adcc89c`; 3–4 `b25ab90`; 5/6/7-player/8 working tree). Remaining: gated tracks (U4–U6, E1) and optional polish (reserve readout, color-blind pass). Also open as a larger roadmap item: extracting a pure `UnitState`/`BoardState` model (would let the damage preview run clone-and-run on one real pipeline; also unlocks AI lookahead/undo/replay). Session detail: `claude/session_log_2026-07-17_combat_verify_scene_node.md`.
