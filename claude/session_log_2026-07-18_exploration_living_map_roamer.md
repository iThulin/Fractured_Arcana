# Session log — 2026-07-18 — Exploration: living-map minimum (roaming caravan)

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8. Continues the assembler batch. **UNCOMMITTED.** This is the **final discovery-loop layer** (Layer E) — the loop is now built end to end.

## Scope
`discovery_loop_spec_v1` Layer E + gap-report item 4 ("`PatrolToken` is the only dynamic agent; the map never changes/reacts"). Layer E lists two minimum-viable dynamics: threat/blight creep, and one roaming non-hostile agent. Built the **roamer** (the self-contained, evocative half); **creep deferred** — see below.

## Why roamer now, creep later
- `PatrolToken` is a clean, well-built pattern to mirror (Initialize / per-step Tick / fog-aware visibility / smooth anim / wander+stepToward). A non-hostile sibling is low-risk and self-contained.
- `CorruptionSpread` turns out to be a **strategic / between-run** system (`CorruptionSpread.Tick(world, campaign, kingdoms)` is called from `StrategicView`, per lunation), **not** a per-step in-expedition creep. Making corruption advance *during* a run is a new mechanic entangled with the corruption economy (drains, spell suppression, tiers) — higher risk, deferred to a focused follow-up.

## Built — the roaming caravan
A non-hostile agent that wanders the expedition map and offers a one-time opportunity when the party crosses its path. The player drives contact by choosing to chase it (it's fog-aware, so you glimpse it in explored/silhouette tiles) — a lure, not a forced event.

- **`Scripts/Systems/Overworld/Expedition/RoamerToken.cs`** (new) — mirrors `PatrolToken` minus all hostility (no hunt/commit/capture/stun/disengage). `Tick()` pure-wanders (passable = land, non-mountain; avoids immediate backtrack). Distinct **amber diamond** visual (party = circle, patrol = triangle, caravan = diamond). Fog-aware: full in Revealed, ghosted in Silhouette, hidden otherwise. `IsOnSameHex`, `TeleportTo`.
- **`ExpeditionManager.cs`**:
  - `_roamer` / `_roamerSpent` fields; `SpawnRoamer()` called once at deploy — picks a passable tile 6–12 hexes from the party (graceful if none), spawns + initializes the token, logs `[Roamer] Caravan spawned…`.
  - Per-step hook in the party-moved path (beside `_factionManager.Tick`): if the party stepped onto the caravan, trigger; else the caravan wanders, and if IT stepped onto the party, trigger. All guarded by `GodotObject.IsInstanceValid` so a scene swap can never crash it.
  - `TriggerRoamerEncounter()` — despawns the caravan (one-time) and shows `BuildCaravanEncounter()` through the real narrative panel + `OnNarrativeCompleted` (so it runs the full Tranche-1/2 resolve path — gating + reward verbs).
  - `BuildCaravanEncounter()` — inline bespoke encounter (kept OUT of the POI pool so it can't spawn as a static site). Choices tie the systems together: "Trade for supplies (20g → +20 HP)", "Buy a warding cloak (30g → **ItemReward** `warding_cloak`)", "Buy word of the road (5g → +4 steps)", "Wave them on". The gold options carry `RequiredGold`, so they show disabled with the reason when you can't afford them — the gating from Tranche 1 surfacing naturally in the wild.
  - Debug **`K`** key (DebugMode) force-triggers the caravan encounter for instant testing.

## Verify
Play with fog on. As you explore, an **amber diamond** wanders the map independent of you; chase it and step onto it (or let it wander into you) → "A Caravan on the Road" opportunity. Or press **K** (Debug) to force the encounter immediately. Buy the warding cloak → check Campus → Armory. Under-gold → the gold options show disabled "(needs N gold)". Console logs the spawn coord + distance.

## NOT done / caveats
- **No compile run** (no .NET SDK on mac-lan). Static verification: RoamerToken code braces 21/21, ExpeditionManager 456/456, em-dash written as C# `—` escape, `GodotObject.IsInstanceValid`/`AddChild`/grid helpers all existing API, `warding_cloak` item confirmed present. Confidence: high (mirrors PatrolToken; additive; defensive null/validity guards).
- **Blight/threat creep NOT built** — the other half of Layer E. `CorruptionSpread` is strategic/between-run; per-step in-run creep is a separate, more entangled follow-up.
- **Organic contact is player-driven, not guaranteed** — the caravan wanders randomly and starts 6–12 hexes off in fog, so you meet it by choosing to intercept (good — an opportunity you pursue), not by a forced crossing. Contact rate is a tuning knob (spawn distance, or a gentle bias toward roads/party). `K` covers testing.
- **Caravan does not persist across a mid-expedition combat** guaranteed — if the overworld scene is rebuilt (vs resumed) on combat return, the token may be lost; guards prevent crashes, and it simply won't re-offer (`_roamerSpent`/validity). Router persistence (like patrols) is a follow-up if wanted.
- One caravan per expedition. Fine for the minimum; scale the count later.

## Discovery loop — COMPLETE (engine-level)
All layers of `discovery_loop_spec_v1` are now built: A discovery/causality (Tranche 1 gate-wiring + chain), reward vocabulary (Tranche 2 verbs), signal telegraph, B reach overlay, C frontier landmarks (+beacon), the systemic content assembler, and E living map (roamer). What remains is **content volume** (author more no-Id skeletons + fragments) and **polish** (below), not new engine.

## Parked follow-ups
Blight creep (Layer E other half) · reach legend + FactionReputation tooltip · per-tile influence bloom · landmark beacon pulse · 30%-spell-drop guard on rewarding encounters · `Companion` PoiKind worldgen wiring · caravan contact tuning / combat persistence · token-ise choice text in the assembler.
