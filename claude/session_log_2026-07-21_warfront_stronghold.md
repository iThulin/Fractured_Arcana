# Session log — 2026-07-21 (part 5) — The Stronghold: a real objective set-piece

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8.
**UNCOMMITTED.** Follows `session_log_2026-07-21_warfront_siege_pool.md`. Completes the
Warfront-region archetype's "+1 Stronghold landmark (always)".

## What changed — the objective is now a place, not a threshold
Previously "break the siege" = win any fight in the warfront window. Now it's a specific
**besieging Stronghold** the party marches to and storms.

**Siting (KingdomTickSimulation).** `FindBorderTile` → `FindFrontAndStronghold`: returns
the front (defender tile bordering the aggressor — the deploy target) AND a stronghold (an
aggressor tile 2–3 hexes deeper, via `HexCoord.OffsetDistance`, preferring no existing POI;
falls back to the nearest aggressor tile). Stored on `Warfront.StrongholdCol/Row` at open.

**Placement (ExpeditionManager).** For a warfront run, `_strongholdCol/Row` is read from the
active warfront. `StampStronghold()` sets that window hex's POI = Combat, `IsLandmark = true`,
and reveals it via `_fog.RevealHex` — so it renders as a beacon and the player can navigate
to it. Called after setup in `_Ready` (both fresh + combat-return paths) and after every
`RecenterWindow` stream (streaming rebuilds hexes from world data, which has no stronghold).
No-op once the siege is broken so it never respawns. **Touches only the in-window hex — never
the serialized world POI table** (avoids struct-tile PoiIndex mutation + list-index leaks).
`ConsumeWorldPoi` is null-safe on the POI-less tile.

**Clearing.** The stronghold hex triggers the normal Combat path → siege-tier encounter
(`_isWarfront`). Only a win ON the stronghold tile sets `WarfrontStrongholdCleared` (matched by
world coord); if no stronghold could be sited, falls back to any win so the objective is never
impossible. Success on return is unchanged: cleared AND extracted.

## Files (3)
- **`Scripts/Data/SaveState/Warfront.cs`** — `StrongholdCol/Row` + `HasStronghold`.
- **`Scripts/Systems/Strategic/KingdomTickSimulation.cs`** — `FindFrontAndStronghold`
  (replaces `FindBorderTile`); OpenWarfront stores the stronghold.
- **`Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs`** — `_strongholdCol/Row`;
  `StampStronghold()` (+ calls in `_Ready` and `RecenterWindow`); coord-gated clear; banner
  "storm the besieging stronghold (marked)".

## Verify (static only — no .NET SDK on cloud box)
Braces/parens/brackets balanced on all three. **In-engine confirm owed:** deploy into a ⚔
warfront → a landmark-beacon Combat site appears a few hexes into enemy ground and is revealed;
banner points to it; marching there triggers a siege-tier fight; winning it fires "the
stronghold falls" + sets cleared; extract → intervention succeeds; the stronghold does not
reappear after being stormed; a normal (non-warfront) expedition places no stronghold.

## Remaining follow-ups
- Stronghold uses a generic Combat marker; a bespoke stronghold icon/theme is polish.
- Aid/Defend faction-standing consequences (council system) still stubbed as reports;
  guild-held provinces still lack a Political-lens tint. Siege-tier reward tuning unchecked.
- Edge: quitting mid-warfront-expedition leaves `PendingWarfrontId` set (handled as "too late"
  on the next return); the in-window stronghold isn't persisted (re-stamped fresh each entry).
