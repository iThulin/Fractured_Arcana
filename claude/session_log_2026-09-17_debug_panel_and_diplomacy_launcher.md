# Session log — 2026-09-17 — Guild-screen debug panel regrouped + Diplomacy Debug Launcher

Bound to **mac-lan**, working tree (still uncommitted, still unbuilt — no compiler reachable; static checks only). Follows the v3 negotiation build of 2026-09-16.

## Files
- **NEW `Scripts/Dev/NegotiationDebugLauncher.cs`** — the diplomacy twin of `CombatDebugLauncher` (same modal shell, same helpers, same `Toggle`/`Close`/`ReturnToCampus` contract). Form: encounter dropdown (every `Data/Negotiations/*.json`, labelled "NPC — Archetype (id)" with a live info line: title, faction, patience, counter style, clause counts, distrusted schools), player school, faction standing (from save / Hostile…Allied), opening goodwill and patience overrides (−1 = authored), force grievance, Beguile armed, extra leverage per token, Courier/Embassy/War Room tier overrides, allies (companions with their trait), study aids (reveal every valuation, table details on, portrait voice). "Sit at the Table" launches `NegotiationScene` with `OriginKingdomId = ""` (no court, no echo). Overrides live in the static `NegotiationDebug` class, read by the manager only while `PlayerSession.DebugNegotiation` is set, cleared on return.
- `Scripts/Systems/Negotiation/NegotiationManager.cs` (drop-in) — reads the overrides at table-open; a debug table records **nothing** (no Regard, no Hall of Records, no deeds; telemetry still gets its row via the new `BuildDealRecord`); `ReturnToOverworld` routes to `NegotiationDebugLauncher.ReturnToCampus` when debug.
- `Scripts/Systems/Negotiation/NegotiationState.cs` (drop-in) — `ForceGrievance(cause)` debug hook.
- `Scripts/Data/SaveState/PlayerSession.cs` (surgical) — `DebugNegotiation` flag beside `DebugCombat`.
- `Scripts/Systems/Campus/CampusGuildPanel.cs` (surgical: `BuildDebugPanel` replaced) — the panel is now sections, each a gold header + one-line note + a 3-column grid, via three local helpers (`Section`, `Check`, `Act`/`Grant`). Order: **COMBAT DEBUG** (launcher button, Assert Deck Split, Assert Units, Skip Deployment, God Mode HP) → **DIPLOMACY DEBUG** (launcher button, Verify Tables = load every JSON through the real loader) → EXPEDITION (No Fog, Unlimited Fuel, No Ambushes, Grant Staging, Start With Gold/Splinters, Force next POI) → STRATEGIC MAP & COURT (Reveal Strategic Map, Conjunction, Warfront, Owe lunations, Resolve Seats, Dump Echoes/Regard) → ESPIONAGE (all Concord buttons, in E2→E6 order) → PROGRESSION (the four permanent grants, with the scratch-slot warning) → VERIFICATION (Assert Round-Trips). Every existing cheat kept; none renamed except "Unlimited Steps" → "Unlimited Fuel".

## Verify (after the Godot build)
1. Campus → Debug Mode on → the panel shows seven headed sections in that order, launchers on top.
2. Open Diplomacy Launcher → pick `generic_idealist`, school Necromancer → the info line says "distrusts: Necromancer, Enchanter" → Sit at the Table → grievance line under the bark, squeeze at the handshake. Close → back at the hub; Hall of Records unchanged.
3. Same launcher, tick "Show every valuation" → every slip carries a ◉ pip from frame one. Set goodwill 9 → mood Warm at open, Warm-sealed tuition askable.
4. Extra leverage Insight 3 → rack shows Insight ×3 (+ the school's own).
5. "Verify Tables" → log line "24 loaded, 0 failed".

## Notes
- The launcher's local helper is named `Act`, not `Action`, on purpose (shadowing `System.Action` inside the method would not compile).
- `NegotiationDebug.Voice` is the quickest way to mute the portrait blips during long test runs.
