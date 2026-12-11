# Fractured Arcana — The Sliding Expedition Window

**Design + architecture spec v1 · 2026-07-15.**
**STATUS (2026-07-15 evening): IMPLEMENTED — W0–W3 plus the Charted-corridor write-back are on the working tree (see `claude/session_log_2026-07-15_sliding_window.md` and `docs/w_track_verification.md` on disk). Extraction (§2.3) is RULED. Awaiting user build + playtest + git commit. W4 visual polish remains.**
Amends `single_world_refactor_v2` §4.1, §6.2, and the §9 open decisions ("Charted state source", "Window shape at world edges"). The three-layer model, persistent Discovery keystone (§5), staging points (§6.1), and calendar gating (§6.3) are unchanged. This document replaces the **fixed** expedition window with a **sliding** one and rules the range question in favor of a **soft leash** (RULED 2026-07-15).

---

## 1. The Ruling

**The hard window perimeter is removed.** The rendered node set becomes a viewport that follows the party. Range is governed by the economy — step budget, HP-pool attrition, and a new supply-line drain — not by geometry.

### 1.1 Why the wall goes

The fixed window and the step budget were two range limiters bound at the same scale (radius 12 vs. ~10–15 effective hexes of budgeted reach). Redundant limiters mean the dumber one wins: the wall bound precisely when the player had invested in reach — Pathfinder items, traversal passives (Q3), Waystations — and nullified that investment. The step budget is the smarter governor: tunable, build-responsive, already interlocked with corruption drain and the party HP pool (K1/K2.5).

### 1.2 What must survive its removal

The v2 pacing guarantee — *a single cycle cannot illuminate the whole world* — was computed from the window/world ratio. It now rests on **reach-per-sortie**, which the soft leash and step budget must keep in the same ballpark (~12–18 hexes from staging). The §5 math survives as a retune, not a redesign. Staging choice stays strategic: it sets where reach is *cheap*.

---

## 2. The Soft Leash (RULED · implemented)

### 2.1 Supply anchors and supply range

- A **supply anchor** is: the expedition's staging tile (always) and any **Available staging point** — settlements, secured outposts/seats, including ones secured mid-run (pushing to an outpost extends the line). Tinker **Waystations** as anchors: N/A until the overworld spell system exists; revisit then.
- **Supply range = 12 hexes** from the *nearest* anchor (hex distance, world coords). Within it, nothing changes from today.

### 2.2 Beyond supply

Per party step ending on a tile beyond supply range, HP-pool drain **on top of** terrain/hazard/corruption drain:

| Distance past nearest anchor | Extra drain / step |
| --- | --- |
| 13–15 | +1 |
| 16–18 | +2 |
| 19+ | +3 (cap) |

- Leash drain is its **own category**: NOT reduced by HazardWard or CorruptionWard (otherwise Q3 wards trivialize the leash the same way the wall trivialized Pathfinder). The deferred §7b **Provisioner** item family is the natural future mitigation axis.
- UI (implemented): HUD supply readout (`Supply: in range (d/12)` / `N beyond the line (−X HP/step)` in warning color), band-crossing info messages, deploy readout prints the leash terms.
- Knobs are exports on ExpeditionManager: `SupplyRange` 12, `LeashBandWidth` 3, `LeashDrainPerBand` 1, `LeashBandCap` 3. Tune {step budget, bands, drain} as one set; target effective one-way reach ≈ 18 hexes at moderate attrition cost.

### 2.3 Extraction (RULED 2026-07-15 · implemented)

- **Free extraction** only while standing ON a supply anchor tile. The button reads "Extract" there and "Emergency Extract" everywhere else.
- **Emergency extraction** anywhere, behind a confirm: **+1 lunation** (`CycleState.PendingStraggleLunations`, serialized; consumed with the full per-lunation world tick by `StrategicView.ProcessPendingStraggle` on return to the map — quit can't dodge it) and **one §5b roll per companion at territory tier 2** (15% death, Sworn −10; survivors injured 1–2 lunations). Spoils and discoveries ARE kept — the price is time and bodies, not loot. This deliberately AMENDS K2.5's "no death risk outside losing fights."
- This restores the return-leg tension the step budget was designed for: deep pushes are push-your-luck, and securing an outpost deep in the field is the way to make a deep position safe.

---

## 3. Streaming Architecture ("sharding")

**No full-map simulation is required.** The world array stays data; it ticks only at lunation boundaries. The slide is pure *viewport diffing* plus a simulation-LOD rule for entities.

### 3.1 The window streamer (implemented in WorldWindowBuilder)

- **Desired set:** hex disc of `R_load = 12` around the window center; **unload** beyond `R_unload = 15` (hysteresis kills seam-thrash). `StreamTo()` diffs and instantiates/frees only the delta — O(perimeter · drift).
- **Recenter trigger:** party drifts ≥ 3 hexes from window center (`RecenterThreshold`), fired at move START so tiles stream while the token animates. Loaded edge always ≥ 9 hexes from the party — far beyond vision range.
- **Pooling: deferred.** The spec's node pool was dropped in implementation — diff instantiation (~40–90 tiles per slide) costs less than the 469-tile deploy build the game already does in one frame, and the tile Node2Ds are cheap procedural polygons. Add a pool only if profiling shows slide hitches.
- **World-edge clipping** falls out of `Disc()` bounds checks — same "accept clipped windows" ruling as v2 §9, now mid-expedition too.

### 3.2 The world-coordinate invariant (W0 — verified on the live tree)

Phase 1c keyed the window in a local axial frame that is a **fixed translation of world axial space** (origin = staging point, set once per expedition). Local coords are stable across slides and combat round-trips; `LocalOf`/`WorldOf` are pure formulas (the builder's lookup dictionaries were deleted). The wall itself was implicit — tiles absent from `Hexes` were unreachable — so streaming tiles in IS the wall's removal. The one real trap: combat return rebuilds the window around staging while the party may be far outside it — `RestoreFromCombat` now recenters to the saved party coord before placing the token.

### 3.3 Simulation LOD — the three tiers

| Tier | What | When it ticks |
| --- | --- | --- |
| Active shard | Rendered window: patrols, fog reveal, POI interaction | Every party step (as today) |
| Frozen world | Everything outside the shard | Never during an expedition |
| Macro layer | Corruption spread, kingdom drift (Phase 2) | Lunation boundaries only |

- **Patrols freeze implicitly** — their passability/visibility checks fail closed on missing hexes, so a patrol whose tile unloads holds position invisibly and resumes when the shard returns. No new patrol-state machinery was needed; W2 collapsed into W1.
- Fixed in passing: patrol spawn candidates only covered the window's southeast quadrant (`BuildCandidateList` iterated `0..GridWidth` over a ±R local frame). Now iterates live hexes with a deterministic sort.
- **Open design watch:** patrols only spawn around staging at deploy — deep streamed territory is unpatrolled. Candidate ruling for later: spawn a patrol on first entry into a new kingdom's territory.

### 3.4 Fog, Charted, and the corridor (implemented)

Discovery stays the persistent world field (§5 keystone). **Silhouette ⇒ Charted**: any tile the fog system silhouettes writes `Charted` to the world array (full reveal still writes `Explored`). A moving window therefore leaves a **Charted corridor** with an Explored core along the expedition's whole route — the strategic map records journeys, not stamps. This resolves v2 §9's "Charted state source" open decision. Unloaded tiles that reload return with their illumination intact (it lives in data).

---

## 4. Content and UI Touch-Ups (W4 — remaining)

| Item | Status |
| --- | --- |
| HUD supply readout, extract-button truth, deploy readout | DONE |
| Strategic-view staging selection: "window footprint" → reach estimate (supply ring + budgeted-reach halo) | TODO |
| Overworld fringe ring (non-interactive vista sibling past the playable edge) | TODO |
| Attuned Recall / Clockwork Skimmer / Intelligence favor "window" wording | TODO (doc text only) |

---

## 5. Build Order (W-track) — status

| Step | Scope | Status |
| --- | --- | --- |
| W0 — Coord audit | World-axial keying verified; local frame = fixed translation | DONE 2026-07-15 |
| W1 — Streamer | StreamTo diff + hysteresis; `HardWindowMode` A/B export; restore-path recenter | DONE (unbuilt) |
| W2 — Patrol LOD | Implicit freeze; quadrant fix; router snapshot unchanged | FOLDED INTO W1 |
| W3 — Leash + extraction | Anchors, bands, supply UI, extraction ruling, straggle debt + lunation tick | DONE (unbuilt) |
| W4 — Corridor + polish | Silhouette⇒Charted DONE; reach-estimate UI, fringe ring, spell text TODO | PARTIAL |

Verification: `docs/w_track_verification.md` on disk — 9 build checks + 4 predictions. Do not playtest pacing with `HardWindowMode` on.

---

## 6. Rulings Ledger

| # | Question | Ruling |
| --- | --- | --- |
| 1 | Extraction rule | **RULED 2026-07-15**: free ON anchors; emergency anywhere = +1 lunation + tier-2 §5b rolls, spoils kept. |
| 2 | Waystation as supply anchor | Deferred — spell system not built. Lean yes when it lands. |
| 3 | Leash mitigation axis | None at launch; Provisioner family (§7b deferred) when it lands. Never HazardWard. |
| 4 | Patrols outside shard | Freeze (implicit). Revisit only if a design needs cross-world pursuit. |
| 5 | Does the fringe ring chart tiles it merely renders? | No — only fog-system silhouettes chart. The ring is presentation (unbuilt). |
| 6 | Patrol coverage of streamed territory | OPEN — see §3.3. |
