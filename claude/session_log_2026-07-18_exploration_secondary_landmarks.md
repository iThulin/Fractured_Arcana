# Session log — 2026-07-18 — Exploration: secondary-landmark fog reveal (+ beacon visual)

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8. Continues the same working tree as Tranche 1/2 + signal telegraph (all confirmed working by the user). **UNCOMMITTED.**

## Scope
Gap-report item 3 + `discovery_loop_spec_v1` Layer C — the **frontier**. Previously `FogOfWarManager` force-revealed only the single exit objective through fog (`RevealLandmarks` was a misnomer — plural name, one target). Now it also force-reveals **2–3 distant, kind-varied POIs** as horizon lures, so the step budget becomes a *choice of frontier* instead of a straight walk to the exit. After a playtest screenshot, added a **beacon visual** so landmarks read as lures, not ordinary explored hexes.

## Design (against the live fog path)
- `FogOfWarManager.UpdateVision` only ever *upgrades* fog (Hidden→Silhouette→Revealed) and **never re-hides a Revealed tile** — so anything force-revealed at deploy persists for the whole expedition. Deploy order (`OverworldPartyToken.Initialize`) is `RevealLandmarks()` then `UpdateVision(start)`, and UpdateVision skips already-Revealed distant tiles, so the landmarks survive the initial vision pass.
- Landmarks are revealed to **`FogState.Revealed`** (not Silhouette like the objective). Revealed is deliberate: it makes the POI marker render and lets each landmark **advertise its flavour** — a Negotiation pip reads as a court, a Combat pip as a cache, and a Narrative pip shows its **signal on hover** (stacks with the signal-telegraph feature from earlier today). The objective stays Silhouette (direction known, not detail).
- Selection is entirely inside `FogOfWarManager` (no caller change) using the grid it already owns: `EntryCoord`, `ObjectiveCoord`, `Hexes`, `Distance`.

## Selection algorithm (`RevealSecondaryLandmarks`)
Candidates = POI hexes in the opening window that are unconsumed, not the objective/entry, still Hidden (a genuine unseen horizon), and ≥ `LandmarkMinDistanceFromStart` (5) from entry. Then:
1. Sort farthest-first (favour the true horizon).
2. **Pass 1** — take one landmark per *distinct* POI kind (maximises frontier flavour: ideally a fight, a court, an anomaly all on offer).
3. **Pass 2** — fill remaining slots up to `MaxSecondaryLandmarks` (3), keeping picks ≥ `LandmarkSpread` (3) apart so the frontiers point in different directions.
Graceful: reveals fewer if the opening window is POI-sparse; logs `[Fog] Revealed N secondary landmark(s) (from M candidates…)`.

## Playtest observations (screenshot) + decisions
User launched a run (Dustreach, Swamp) and saw exactly 3 distant pips (cyan NW, orange/outpost NE, red/combat SE) — the feature working: 3 directions, 3 kinds. Two calls made:
- **Landmarks looked like ordinary explored hexes, not lures** → build a distinct **beacon** (chosen: "Distinct beacon look").
- **Fog always shows dimmed geography (terrain/rivers/roads)** → confirmed *pre-existing* (fog overlay is semi-transparent: `FogHidden` α=0.90, `FogSilhouette` α=0.48; terrain+edge lines draw under it). Decision: **keep it** ("chart fantasy") — roads are mechanically load-bearing (no leash/terrain drain), so route legibility is skill not spoiler; the real unknown (POI *contents*, patrols) is already hidden. **No fog change made.**

## Beacon visual (new)
A force-revealed landmark POI now draws a **glow + ring** tinted to its POI colour, so it pops against the dimmed land. Static (no animation) for robustness — a pulse is an easy follow-up if wanted.
- `OverworldHex.IsLandmark` (bool) flag; `FogOfWarManager.RevealSecondaryLandmarks` sets it on chosen hexes.
- Two nodes on the hex: `_landmarkHalo` (filled 24-gon circle, radius `HEX_SIZE*0.58`, POI colour α=0.22, ZIndex 2 = above fog) and `_landmarkRing` (circle outline, width 2.5, POI colour α=0.95, ZIndex 3). New `MakeCirclePoints(r,segments)` helper. Toggled in `RefreshVisuals` via `bool beacon = IsLandmark && showPOI`. Circle (not hex) shape so it doesn't read like a movement/selection highlight.

## Files changed (2)
- **`Scripts/Systems/Overworld/Expedition/FogOfWarManager.cs`** — `RevealLandmarks()` → `RevealSecondaryLandmarks(objCoord)`; three tuning consts (`MaxSecondaryLandmarks=3`, `LandmarkMinDistanceFromStart=5`, `LandmarkSpread=3`); sets `IsLandmark=true` on chosen hexes. No caller change.
- **`Scripts/Systems/Overworld/Grid/OverworldHex.cs`** — `IsLandmark` flag, `_landmarkHalo`/`_landmarkRing` beacon nodes, `MakeCirclePoints` helper, beacon toggle in `RefreshVisuals`.

## Verify
Launch an expedition **with fog on** (normal play — NOT No-Fog). At deploy: 2–3 POI pips beyond vision, each now wrapped in a coloured **glow + ring** beacon, in different directions; console prints `[Fog] Revealed N secondary landmark(s)…`. Hover a Narrative landmark → its signal; a Combat/Negotiation landmark → its kind. Walk toward one — surrounding fog fills in, beacon persists.

## NOT done / caveats
- **No compile run** (no .NET SDK on mac-lan; Godot toolchain needed). Static verification: brace balance (FogOfWarManager 19/19, OverworldHex 60/60), `Line2D.DefaultColor`/`Polygon2D.Color`/`Mathf.Tau` confirmed valid (used elsewhere in the same file), `EntryCoord` public, deploy call-order preserves the reveal. Confidence: high (additive nodes + one flag).
- Beacon is **static** (no pulse). A gentle looping pulse via a guarded Tween would sell "beacon" harder — deliberately deferred to avoid an untestable animation.
- Landmarks chosen from the **opening window** only, once at deploy. If the sliding window recenters far and re-streams tiles, a landmark that scrolls out could lose its Revealed/IsLandmark state unless `RegionMemory` persistence restores it (not verified). Acceptable as an *opening* frontier choice.
- Tuning (3 landmarks, min-dist 5, spread 3) is guesswork vs one seed's density; tune once it's felt in play.

## Next (build order)
Strategic reach overlay (make accumulated outposts/reputation visible run-over-run — also retires the Tranche 2 reputation "toast-only" caveat) → systemic content assembler → living-map minimum. Still parked: optional guard suppressing the 30% bonus spell-drop on already-rewarding encounters; wiring the `Companion` PoiKind through worldgen; and an optional beacon *pulse* + off-window edge-arrows.
